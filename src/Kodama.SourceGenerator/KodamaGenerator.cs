using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Kodama.SourceGenerator
{
    [Generator(LanguageNames.CSharp)]
    public sealed class KodamaGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            var ports = GetFieldContainingTypes(context, "Kodama.PortAttribute");
            var injects = GetFieldContainingTypes(context, "Kodama.KodamaInjectAttribute");
            var nodes = GetClasses(context, "Kodama.KodamaNodeAttribute");
            var literalParsers = GetClasses(context, "Kodama.KodamaLiteralParserAttribute");

            context.RegisterSourceOutput(ports.Combine(injects).Combine(nodes), (output, types) =>
            {
                var distinct = types.Left.Left.Concat(types.Left.Right).Concat(types.Right).Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default);
                foreach (var type in distinct)
                {
                    var diagnostics = Validator.ValidateComponent(type);
                    foreach (var diagnostic in diagnostics)
                    {
                        output.ReportDiagnostic(diagnostic);
                    }

                    if (diagnostics.Count == 0) output.AddSource(GetHintName(type), NodeSource.Generate(type));
                }
            });

            context.RegisterSourceOutput(nodes.Combine(literalParsers).Combine(context.CompilationProvider), (output, input) =>
            {
                var (types, compilation) = input;
                var nodes = types.Left.Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default).ToList();
                var literalParsers = types.Right.Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default).ToList();

                var names = new Dictionary<string, INamedTypeSymbol>();
                var validNodes = new List<INamedTypeSymbol>();
                foreach (var node in nodes)
                {
                    var diagnostics = Validator.ValidateNode(node);
                    diagnostics.AddRange(Validator.ValidateNodeName(node, names));
                    foreach (var diagnostic in diagnostics)
                    {
                        output.ReportDiagnostic(diagnostic);
                    }

                    // ValidateComponent のエラーは上で出している. KodamaPorts が生成されないので登録もしない
                    if (diagnostics.Count == 0 && Validator.ValidateComponent(node).Count == 0) validNodes.Add(node);
                }
                var validLiteralParsers = new List<INamedTypeSymbol>();
                foreach (var literalParser in literalParsers)
                {
                    var diagnostics = Validator.ValidateLiteralParser(literalParser);
                    foreach (var diagnostic in diagnostics)
                    {
                        output.ReportDiagnostic(diagnostic);
                    }

                    if (diagnostics.Count == 0) validLiteralParsers.Add(literalParser);
                }

                if (validNodes.Count == 0 && validLiteralParsers.Count == 0) return;
                output.AddSource("KodamaRegistration.g.cs", RegistrationSource.Generate(validNodes, validLiteralParsers, compilation));
            });
        }

        static IncrementalValueProvider<ImmutableArray<INamedTypeSymbol>> GetFieldContainingTypes(
            IncrementalGeneratorInitializationContext context, string attribute) =>
            context.SyntaxProvider
                .ForAttributeWithMetadataName(attribute, (node, _) => node is VariableDeclaratorSyntax, (ctx, _) => ctx.TargetSymbol.ContainingType)
                .Collect();

        static IncrementalValueProvider<ImmutableArray<INamedTypeSymbol>> GetClasses(
            IncrementalGeneratorInitializationContext context, string attribute) =>
            context.SyntaxProvider
                .ForAttributeWithMetadataName(attribute, (node, _) => node is ClassDeclarationSyntax, (ctx, _) => (INamedTypeSymbol)ctx.TargetSymbol)
                .Collect();

        static string GetHintName(INamedTypeSymbol type) =>
            type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace("global::", "").Replace('<', '[').Replace('>', ']') + ".g.cs";
    }
}
