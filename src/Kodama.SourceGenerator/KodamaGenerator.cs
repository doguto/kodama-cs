using Microsoft.CodeAnalysis;

namespace Kodama.SourceGenerator
{
    [Generator(LanguageNames.CSharp)]
    public sealed class KodamaGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
        }
    }
}
