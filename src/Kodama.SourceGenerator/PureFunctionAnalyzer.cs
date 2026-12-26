using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace Kodama.SourceGenerator
{
    // ScriptFunction の結果が入力ポートの値だけで決まるかを調べる. 決まると言い切れないものはすべて false
    static class PureFunctionAnalyzer
    {
        public static bool IsPureFunction(INamedTypeSymbol type, Compilation compilation)
        {
            if (RegistrationSource.GetCategory(type) != "ScriptFunction") return false;

            var evaluate = type.GetMembers("Evaluate").OfType<IMethodSymbol>().FirstOrDefault(method => method.IsOverride);
            if (evaluate == null || evaluate.DeclaringSyntaxReferences.Length != 1) return false;

            // ほかのメンバーがあると、そこでポートを差し替えられる
            foreach (var member in type.GetMembers())
            {
                if (member.IsImplicitlyDeclared || SymbolEqualityComparer.Default.Equals(member, evaluate)) continue;
                if (!(member is IFieldSymbol field) || field.DeclaredAccessibility != Accessibility.Private) return false;
            }

            var syntax = evaluate.DeclaringSyntaxReferences[0].GetSyntax();
            var body = compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax);
            return body != null && body.Descendants().All(IsAllowed);
        }

        static bool IsAllowed(IOperation operation)
        {
            switch (operation)
            {
                case IBlockOperation _:
                case IReturnOperation _:
                case IVariableDeclarationGroupOperation _:
                case IVariableDeclarationOperation _:
                case IVariableDeclaratorOperation _:
                case IVariableInitializerOperation _:
                case IExpressionStatementOperation _:
                case ISimpleAssignmentOperation _:
                case IConditionalOperation _:
                case IParenthesizedOperation _:
                case ILiteralOperation _:
                case ILocalReferenceOperation _:
                case IInstanceReferenceOperation _:
                case IArgumentOperation _:
                    return true;
                case IBinaryOperation binary:
                    return binary.OperatorMethod == null || binary.OperatorMethod.ContainingType.SpecialType == SpecialType.System_String;
                case IUnaryOperation unary:
                    return unary.OperatorMethod == null;
                case IConversionOperation conversion:
                    return conversion.OperatorMethod == null && conversion.Type?.IsValueType == true && conversion.Operand.Type?.IsValueType == true;
                case IFieldReferenceOperation field:
                    return field.Field.IsConst || IsPort(field);
                case IPropertyReferenceOperation property:
                    return property.Property.Name == "Value" && property.Instance is IFieldReferenceOperation port && IsPort(port);
                case IInvocationOperation invocation:
                    var container = invocation.TargetMethod.ContainingType.ToDisplayString();
                    return container == "System.Math" || container == "System.MathF";
                default:
                    return false;
            }
        }

        static bool IsPort(IFieldReferenceOperation field) =>
            field.Instance is IInstanceReferenceOperation && NodeSource.HasAttribute(field.Field, "Kodama.PortAttribute");
    }
}
