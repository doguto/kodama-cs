using System.Collections.Generic;

namespace Kodama.Editor
{
    // ツリーの中で使っている Blackboard のキー. 入力の候補に出す
    internal static class TreeKeys
    {
        public static SortedSet<string> Collect(XmlTextElement tree)
        {
            var keys = new SortedSet<string>(System.StringComparer.Ordinal);
            Collect(tree, keys);
            return keys;
        }

        static void Collect(XmlTextElement element, SortedSet<string> keys)
        {
            foreach (var attribute in element.Attributes)
            {
                if (element.Name == "Variable")
                {
                    if (attribute.Name == "name") keys.Add(attribute.Value);
                    continue;
                }
                if (KeyNotation.IsKey(attribute.Value))
                {
                    var name = KeyNotation.GetKeyName(attribute.Value);
                    if (name != "" && !KeyNotation.IsRootKey(name)) keys.Add(name);
                }
                else if (attribute.Name == "if" || attribute.Name == "code")
                {
                    CollectFromScript(attribute, keys);
                }
            }
            foreach (var child in element.Children)
            {
                Collect(child, keys);
            }
        }

        static void CollectFromScript(XmlTextAttribute attribute, SortedSet<string> keys)
        {
            var positions = new Location[attribute.Value.Length];
            try
            {
                if (attribute.Name == "if")
                {
                    Collect(ScriptParser.ParseCondition(attribute.Value, "", positions), keys);
                    return;
                }
                foreach (var statement in ScriptParser.ParseStatements(attribute.Value, "", positions))
                {
                    keys.Add(statement.Variable);
                    Collect(statement.Value, keys);
                }
            }
            catch (KodamaBuildException)
            {
                // 書きかけの式からは集めない
            }
        }

        static void Collect(ScriptExpression expression, SortedSet<string> keys)
        {
            switch (expression)
            {
                case ScriptVariableExpression variable:
                    keys.Add(variable.Name);
                    break;
                case ScriptCallExpression call:
                    foreach (var argument in call.Arguments)
                    {
                        if (argument.IsKey) keys.Add(argument.Text);
                    }
                    break;
                case ScriptUnaryExpression unary:
                    Collect(unary.Operand, keys);
                    break;
                case ScriptBinaryExpression binary:
                    Collect(binary.Left, keys);
                    Collect(binary.Right, keys);
                    break;
                case ScriptTernaryExpression ternary:
                    Collect(ternary.Condition, keys);
                    Collect(ternary.WhenTrue, keys);
                    Collect(ternary.WhenFalse, keys);
                    break;
            }
        }
    }
}
