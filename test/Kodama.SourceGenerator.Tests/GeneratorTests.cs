using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace Kodama.SourceGenerator.Tests
{
    public sealed class GeneratorTests
    {
        // ジェネレーターを読み込んで走らせられること
        [Test]
        public void RunsWithoutDiagnostics()
        {
            var compilation = CSharpCompilation.Create(
                "Sample",
                new[] { CSharpSyntaxTree.ParseText("class Sample {}") },
                new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) },
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var driver = CSharpGeneratorDriver.Create(new KodamaGenerator()).RunGenerators(compilation);
            var result = driver.GetRunResult();
            Assert.That(result.Diagnostics, Is.Empty);
            Assert.That(result.Results[0].Exception, Is.Null);
        }
    }
}
