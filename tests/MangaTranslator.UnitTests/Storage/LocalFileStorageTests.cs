using MangaTranslator.Infrastructure.Storage;
using Microsoft.Extensions.Options;

namespace MangaTranslator.UnitTests.Storage;

[Trait("Requirement", "FR-002-15")]
public sealed class LocalFileStorageTests : IDisposable
{
    private readonly DirectoryInfo _parent = Directory.CreateTempSubdirectory("manga-translator-tests-");
    private readonly LocalFileStorage _storage;

    public LocalFileStorageTests() => _storage = new LocalFileStorage(Options.Create(
        new FileStorageOptions { RootPath = Path.Combine(_parent.FullName, "files") }));

    public void Dispose() => _parent.Delete(recursive: true);

    [Fact]
    public async Task Saves_reads_and_deletes()
    {
        await _storage.SaveAsync("projects/1/a", new MemoryStream([1, 2, 3]), CancellationToken.None);

        await using (var content = await _storage.OpenReadAsync("projects/1/a", CancellationToken.None))
        {
            Assert.Equal(3, content.Length);
        }

        await _storage.DeleteFolderAsync("projects/1", CancellationToken.None);
        await _storage.DeleteFolderAsync("projects/1", CancellationToken.None);
        await Assert.ThrowsAnyAsync<IOException>(
            () => _storage.OpenReadAsync("projects/1/a", CancellationToken.None));
    }

    [Theory]
    [InlineData("../evil.png")]
    [InlineData("projects/../../evil.png")]
    [InlineData("../files-other/evil.png")]
    [InlineData("/evil.png")]
    [InlineData("")]
    public async Task Refuses_keys_outside_the_root(string key)
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _storage.SaveAsync(key, new MemoryStream([1]), CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(
            () => _storage.DeleteFolderAsync(key, CancellationToken.None));
    }
}
