using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Kodama.SourceGenerator
{
    [Generator(LanguageNames.CSharp)]
    public sealed class KodamaGenerator : IIncrementalGenerator
    {
        const string PortAttribute = "Kodama.PortAttribute";
        const string InjectAttribute = "Kodama.InjectAttribute";

        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            var ports = GetContainingTypes(context, PortAttribute);
            var injects = GetContainingTypes(context, InjectAttribute);

            context.RegisterSourceOutput(ports.Combine(injects), (output, types) =>
            {
                var distinct = types.Left.Concat(types.Right).Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default);
                foreach (var type in distinct)
                {
                    output.AddSource(GetHintName(type), NodeSource.Generate(type));
                }
            });
        }

        static IncrementalValueProvider<ImmutableArray<INamedTypeSymbol>> GetContainingTypes(
            IncrementalGeneratorInitializationContext context, string attribute) =>
            context.SyntaxProvider
                .ForAttributeWithMetadataName(attribute, (node, _) => node is VariableDeclaratorSyntax, (ctx, _) => ctx.TargetSymbol.ContainingType)
                .Collect();

        static string GetHintName(INamedTypeSymbol type) =>
            type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace("global::", "").Replace('<', '[').Replace('>', ']') + ".g.cs";
    }
}
