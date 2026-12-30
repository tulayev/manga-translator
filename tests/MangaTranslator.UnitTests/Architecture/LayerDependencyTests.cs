using System.Reflection;

namespace MangaTranslator.UnitTests.Architecture;

public sealed class LayerDependencyTests
{
    [Theory]
    [InlineData("MangaTranslator.Domain", new string[0])]
    [InlineData("MangaTranslator.Application", new[] { "MangaTranslator.Domain" })]
    public void Inner_layers_reference_only_the_runtime_and_allowed_layers(string assemblyName, string[] allowedLayers)
    {
        var unexpectedReferences = Assembly.Load(assemblyName)
            .GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => !name.StartsWith("System", StringComparison.Ordinal)
                && name != "Microsoft.Extensions.Logging.Abstractions")
            .Except(allowedLayers);

        Assert.Empty(unexpectedReferences);
    }
}
