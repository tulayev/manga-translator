using MangaTranslator.Infrastructure.Configuration;
using MangaTranslator.Infrastructure.Health;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace MangaTranslator.UnitTests.Health;

public sealed class ModelFilesHealthCheckTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("manga-translator-tests-");

    public void Dispose() => _root.Delete(recursive: true);

    [Fact]
    public async Task Reports_healthy_when_every_file_has_the_expected_size()
    {
        await WriteAsync(ModelManifest.FileName, """{"files":[{"path":"ocr/a.onnx","size":3}]}""");
        await WriteAsync("ocr/a.onnx", "abc");

        Assert.Equal(HealthStatus.Healthy, (await CheckAsync()).Status);
    }

    [Fact]
    public async Task Names_missing_and_partially_downloaded_files()
    {
        await WriteAsync(
            ModelManifest.FileName,
            """{"files":[{"path":"missing.onnx","size":3},{"path":"partial.onnx","size":3}]}""");
        await WriteAsync("partial.onnx", "a");

        var result = await CheckAsync();

        Assert.Equal(HealthStatus.Degraded, result.Status);
        Assert.Contains("missing.onnx", result.Description);
        Assert.Contains("partial.onnx", result.Description);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not json")]
    public async Task Does_not_throw_or_reveal_the_path_when_the_manifest_is_unusable(string? manifest)
    {
        if (manifest is not null)
        {
            await WriteAsync(ModelManifest.FileName, manifest);
        }

        var result = await CheckAsync();

        Assert.Equal(HealthStatus.Degraded, result.Status);
        Assert.DoesNotContain(_root.FullName, result.Description);
    }

    private async Task WriteAsync(string relativePath, string content)
    {
        var path = Path.Combine(_root.FullName, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, content);
    }

    private Task<HealthCheckResult> CheckAsync()
    {
        var check = new ModelFilesHealthCheck(Options.Create(new ModelFileOptions { RootPath = _root.FullName }));
        return check.CheckHealthAsync(HealthCheckContexts.For(check));
    }
}
