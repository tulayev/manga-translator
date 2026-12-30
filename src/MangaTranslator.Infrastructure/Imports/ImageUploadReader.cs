using System.Runtime.CompilerServices;
using MangaTranslator.Application.Imports;
using MangaTranslator.Application.Projects;
using MangaTranslator.Domain.Projects;

namespace MangaTranslator.Infrastructure.Imports;

public sealed class ImageUploadReader : IUploadReader
{
    public bool OrdersPagesByName => false;

    public bool CanRead(FileKind kind) => FileKinds.IsImage(kind);

    public async IAsyncEnumerable<CandidatePage> ReadAsync(
        UploadedFile file, Stream content, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
        yield return new CandidatePage(file.OriginalName, content);
    }
}
