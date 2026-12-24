using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Kodama.SourceGenerator
{
    // コードを生成する前の検査. エラーのある型にはコードを生成しない（生成コードのエラーが重ならないように）
    static class Validator
    {
        // [Port]・[KodamaInject]・[KodamaNode] を持つ型. KodamaPorts と Bind を生成する前提
        public static List<Diagnostic> ValidateComponent(INamedTypeSymbol type)
        {
            var diagnostics = new List<Diagnostic>();
            for (var current = type; current != null; current = current.ContainingType)
            {
                if (!IsPartial(current)) diagnostics.Add(Diagnostic.Create(KodamaDiagnosticDescriptor.NotPartial, current.Locations[0], current.Name));
            }
            if (!DerivesFrom(type, "Kodama.KodamaComponent"))
            {
                diagnostics.Add(Diagnostic.Create(KodamaDiagnosticDescriptor.NotComponent, type.Locations[0], type.Name));
            }
            foreach (var bind in type.GetMembers("Bind"))
            {
                diagnostics.Add(Diagnostic.Create(KodamaDiagnosticDescriptor.HandWrittenBind, bind.Locations[0], type.Name));
            }
            foreach (var field in type.GetMembers().OfType<IFieldSymbol>())
            {
                if (NodeSource.HasAttribute(field, "Kodama.PortAttribute") && !NodeSource.IsPort(field))
                {
                    diagnostics.Add(Diagnostic.Create(KodamaDiagnosticDescriptor.NotPort, field.Locations[0], field.Name));
                }
            }
            return diagnostics;
        }

        // [KodamaNode] の登録
        public static List<Diagnostic> ValidateNode(INamedTypeSymbol type)
        {
            var diagnostics = new List<Diagnostic>();
            if (type.IsAbstract || IsGeneric(type))
            {
                diagnostics.Add(Diagnostic.Create(KodamaDiagnosticDescriptor.NotInstantiable, type.Locations[0], type.Name));
            }
            if (RegistrationSource.GetCategory(type) == null)
            {
                diagnostics.Add(Diagnostic.Create(KodamaDiagnosticDescriptor.NoCategory, type.Locations[0], type.Name));
            }
            return diagnostics;
        }

        // 同じアセンブリの中での重複. names はそれまでに見たノード名. 2 つ目以降に付ける
        public static List<Diagnostic> ValidateNodeName(INamedTypeSymbol node, Dictionary<string, INamedTypeSymbol> names)
        {
            var diagnostics = new List<Diagnostic>();
            var name = NodeSource.GetNodeName(node);
            if (names.TryGetValue(name, out var other))
            {
                diagnostics.Add(Diagnostic.Create(KodamaDiagnosticDescriptor.DuplicateName, node.Locations[0], name, other.Name, node.Name));
            }
            else
            {
                names.Add(name, node);
            }
            return diagnostics;
        }

        public static List<Diagnostic> ValidateLiteralParser(INamedTypeSymbol type)
        {
            var diagnostics = new List<Diagnostic>();
            var creatable = !type.IsAbstract && !IsGeneric(type)
                && type.InstanceConstructors.Any(constructor => constructor.Parameters.Length == 0 && constructor.DeclaredAccessibility == Accessibility.Public);
            if (!creatable || !DerivesFrom(type, "Kodama.LiteralParser<T>"))
            {
                diagnostics.Add(Diagnostic.Create(KodamaDiagnosticDescriptor.NotLiteralParser, type.Locations[0], type.Name));
            }
            return diagnostics;
        }

        static bool IsPartial(INamedTypeSymbol type) =>
            type.DeclaringSyntaxReferences
                .Select(reference => reference.GetSyntax())
                .OfType<TypeDeclarationSyntax>()
                .All(declaration => declaration.Modifiers.Any(SyntaxKind.PartialKeyword));

        static bool IsGeneric(INamedTypeSymbol type)
        {
            for (var current = type; current != null; current = current.ContainingType)
            {
                if (current.TypeParameters.Length > 0) return true;
            }
            return false;
        }

        static bool DerivesFrom(INamedTypeSymbol type, string baseName)
        {
            for (var current = type.BaseType; current != null; current = current.BaseType)
            {
                if (current.OriginalDefinition.ToDisplayString() == baseName) return true;
            }
            return false;
        }
    }
}
