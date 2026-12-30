using System.Runtime.CompilerServices;
using MangaTranslator.Application.Imports;
using MangaTranslator.Application.Projects;
using MangaTranslator.Domain.Projects;
using SharpCompress.Archives;
using SharpCompress.Common;
using SharpCompress.Readers;

namespace MangaTranslator.Infrastructure.Imports;

/// <summary>Reads ZIP and RAR archives without writing entries to disk under their own names.</summary>
public sealed class ArchiveUploadReader(UploadLimits limits) : IUploadReader
{
    private static readonly string[] SystemFileNames = ["Thumbs.db", "desktop.ini"];

    public bool OrdersPagesByName => true;

    public bool CanRead(FileKind kind) => FileKinds.IsArchive(kind);

    public async IAsyncEnumerable<CandidatePage> ReadAsync(
        UploadedFile file, Stream content, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var archive = Guard(() => ArchiveFactory.Open(content, new ReaderOptions { LeaveStreamOpen = true }));
        var entries = Guard(() => ListEntries(archive));
        var budget = new UnpackingBudget(
            Math.Min(limits.MaxUnpackedBytes, content.Length * limits.MaxCompressionRatio));

        // Entries of a solid archive depend on earlier ones, so they must be read from start to end.
        var pages = archive.IsSolid
            ? ReadInSequenceAsync(archive, budget, cancellationToken)
            : ReadDirectlyAsync(entries, budget, cancellationToken);
        await foreach (var page in pages)
        {
            yield return page;
        }
    }

    private List<IArchiveEntry> ListEntries(IArchive archive)
    {
        var entries = archive.Entries.Take(limits.MaxArchiveEntries + 1).ToList();
        if (entries.Count > limits.MaxArchiveEntries)
        {
            throw new ImportFailedException(ImportFailureReason.TooManyArchiveEntries);
        }

        return entries.Any(entry => entry.IsEncrypted)
            ? throw new ImportFailedException(ImportFailureReason.PasswordProtected)
            : entries;
    }

    private static async IAsyncEnumerable<CandidatePage> ReadDirectlyAsync(
        List<IArchiveEntry> entries,
        UnpackingBudget budget,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        foreach (var entry in entries.Where(entry => !IsIgnored(entry)))
        {
            if (GetSkipReason(entry) is { } reason)
            {
                yield return CandidatePage.Skipped(NameOf(entry), reason);
                continue;
            }

            await using var content = await TryOpenAsync(() => entry.OpenEntryStreamAsync(cancellationToken));
            yield return content is null
                ? CandidatePage.Skipped(NameOf(entry), SkipReason.DamagedImage)
                : new CandidatePage(NameOf(entry), new BudgetedStream(content, budget));
        }
    }

    private static async IAsyncEnumerable<CandidatePage> ReadInSequenceAsync(
        IArchive archive,
        UnpackingBudget budget,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var reader = Guard(archive.ExtractAllEntries);
        while (await GuardAsync(() => reader.MoveToNextEntryAsync(cancellationToken)))
        {
            var entry = reader.Entry;
            if (IsIgnored(entry))
            {
                continue;
            }

            if (GetSkipReason(entry) is { } reason)
            {
                yield return CandidatePage.Skipped(NameOf(entry), reason);
                continue;
            }

            await using var content = await TryOpenAsync(
                async () => (Stream)await reader.OpenEntryStreamAsync(cancellationToken));
            yield return content is null
                ? CandidatePage.Skipped(NameOf(entry), SkipReason.DamagedImage)
                : new CandidatePage(NameOf(entry), new BudgetedStream(content, budget));
        }
    }

    // The library returns RAR paths with the separator of the operating system.
    private static string NameOf(IEntry entry) => entry.Key!.Replace('\\', '/');

    private static bool IsIgnored(IEntry entry)
    {
        if (entry.IsDirectory || string.IsNullOrEmpty(entry.Key))
        {
            return true;
        }

        var segments = entry.Key.Split('/', '\\');
        return segments.Any(segment => segment is "__MACOSX" || (segment.StartsWith('.') && segment.Trim('.').Length > 0))
            || SystemFileNames.Contains(segments[^1], StringComparer.OrdinalIgnoreCase);
    }

    private static SkipReason? GetSkipReason(IEntry entry)
    {
        if (!FileKinds.TryFromName(entry.Key!, out var kind))
        {
            return SkipReason.NotAnImage;
        }

        if (FileKinds.IsArchive(kind.Value))
        {
            return SkipReason.NestedArchive;
        }

        return FileKinds.IsImage(kind.Value) ? null : SkipReason.NotAnImage;
    }

    private static async Task<Stream?> TryOpenAsync(Func<Task<Stream>> open)
    {
        try
        {
            return await open();
        }
        catch (Exception exception) when (IsDamage(exception))
        {
            return null;
        }
    }

    private static T Guard<T>(Func<T> read)
    {
        try
        {
            return read();
        }
        catch (Exception exception) when (IsDamage(exception))
        {
            throw ToFailure(exception);
        }
    }

    private static async Task<T> GuardAsync<T>(Func<Task<T>> read)
    {
        try
        {
            return await read();
        }
        catch (Exception exception) when (IsDamage(exception))
        {
            throw ToFailure(exception);
        }
    }

    private static ImportFailedException ToFailure(Exception exception) =>
        new(exception is CryptographicException
            ? ImportFailureReason.PasswordProtected
            : ImportFailureReason.DamagedFile, exception);

    // The parser reports damaged data through many exception types, including ordinary runtime ones.
    private static bool IsDamage(Exception exception) =>
        exception is not (OperationCanceledException or OutOfMemoryException
            or ImportFailedException or UnreadableEntryException);

    /// <summary>Counts bytes really unpacked, because sizes in archive headers can be forged.</summary>
    private sealed class UnpackingBudget(long maxBytes)
    {
        private long _unpackedBytes;

        public void Spend(int bytes)
        {
            _unpackedBytes += bytes;
            if (_unpackedBytes > maxBytes)
            {
                throw new ImportFailedException(ImportFailureReason.UnpackedSizeTooLarge);
            }
        }
    }

    private sealed class BudgetedStream(Stream inner, UnpackingBudget budget) : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            int count;
            try
            {
                count = await inner.ReadAsync(buffer, cancellationToken);
            }
            catch (Exception exception) when (IsDamage(exception))
            {
                throw new UnreadableEntryException(exception);
            }

            budget.Spend(count);
            return count;
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
