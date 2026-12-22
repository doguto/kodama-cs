using System.Collections.Generic;
using System.Globalization;

namespace Kodama
{
    // <Tree> 1 つを解析する
    internal sealed class TreeAnalyzer
    {
        const string RootKeyMessage = "'@' can only be used in SubTree arguments";

        readonly bool strict;
        readonly List<IrVariable> variables = new List<IrVariable>();

        public TreeAnalyzer(bool strict)
        {
            this.strict = strict;
        }

        public IrTree Analyze(string id, XmlElement tree)
        {
            XmlElement body = null;
            foreach (var element in tree.Children)
            {
                if (element.Name == "Variable")
                {
                    if (body != null) throw Error(element, $"<Variable> must come before the node of <Tree id=\"{id}\">");
                    AnalyzeVariable(element);
                    continue;
                }

                if (body != null) throw Error(tree, $"<Tree id=\"{id}\"> must have exactly one child node");
                body = element;
            }
            if (body == null) throw Error(tree, $"<Tree id=\"{id}\"> must have exactly one child node");

            return new IrTree(AnalyzeNode(body), variables.ToArray());
        }

        static KodamaBuildException Error(XmlElement element, string message) => new KodamaBuildException(element.Location, message);

        void AnalyzeVariable(XmlElement element)
        {
            string name = null;
            var type = ScriptType.Unknown;
            string initialValue = null;
            foreach (var attribute in element.Attributes)
            {
                switch (attribute.Name)
                {
                    case "name":
                        name = attribute.Value;
                        break;
                    case "type":
                        switch (attribute.Value)
                        {
                            case "int": type = ScriptType.Integer; break;
                            case "float": type = ScriptType.Float; break;
                            case "bool": type = ScriptType.Boolean; break;
                            case "string": type = ScriptType.String; break;
                            default: throw Error(element, "<Variable> type must be int, float, bool or string");
                        }
                        break;
                    case "initial_value":
                        initialValue = attribute.Value;
                        break;
                    default:
                        throw Error(element, $"<Variable> has no attribute '{attribute.Name}'");
                }
            }

            if (string.IsNullOrEmpty(name)) throw Error(element, "<Variable> requires 'name'");
            if (name[0] == '@') throw Error(element, RootKeyMessage);
            if (type == ScriptType.Unknown) throw Error(element, "<Variable> requires 'type'");
            if (element.Children.Count != 0) throw Error(element, "<Variable> must not have children");
            foreach (var variable in variables)
            {
                if (variable.Name == name) throw Error(element, $"duplicate <Variable {name}>");
            }

            variables.Add(new IrVariable(name, type, initialValue, element.Location));
        }

        IrNode AnalyzeNode(XmlElement element)
        {
            switch (element.Name)
            {
                case "Sequence": return AnalyzeControl(element, IrControlKind.Sequence);
                case "SequenceWithMemory": return AnalyzeControl(element, IrControlKind.SequenceWithMemory);
                case "Fallback": return AnalyzeControl(element, IrControlKind.Fallback);
                case "Parallel": return AnalyzeParallel(element);
                case "ParallelAll": return AnalyzeParallelAll(element);
                case "Inverter": return AnalyzeDecorator(element, IrDecoratorKind.Inverter);
                case "ForceSuccess": return AnalyzeDecorator(element, IrDecoratorKind.ForceSuccess);
                case "ForceFailure": return AnalyzeDecorator(element, IrDecoratorKind.ForceFailure);
                case "KeepRunningUntilFailure": return AnalyzeDecorator(element, IrDecoratorKind.KeepRunningUntilFailure);
                case "Repeat":
                {
                    var cycles = ReadParameter(element, "cycles", "num_cycles");
                    return new IrRepeat(element.Name, element.Location, cycles, AnalyzeOnlyChild(element));
                }
                case "Retry":
                case "RetryUntilSuccessful":
                {
                    var attempts = ReadParameter(element, "attempts", "num_attempts");
                    return new IrRetry(element.Name, element.Location, attempts, AnalyzeOnlyChild(element));
                }
                case "Timeout":
                {
                    var milliseconds = ReadParameter(element, "milliseconds", "msec");
                    return new IrTimeout(element.Name, element.Location, milliseconds, AnalyzeOnlyChild(element));
                }
                case "Delay":
                {
                    var milliseconds = ReadParameter(element, "milliseconds", "delay_msec");
                    return new IrDelay(element.Name, element.Location, milliseconds, AnalyzeOnlyChild(element));
                }
                case "If":
                case "While":
                    return AnalyzeIf(element);
                case "IfElse":
                {
                    CheckAttributes(element, "if");
                    if (element.Children.Count != 2) throw Error(element, "<IfElse> must have exactly two children (then and else)");
                    var condition = ParseCondition(element);
                    return new IrIfElse(element.Name, element.Location, condition, AnalyzeNode(element.Children[0]), AnalyzeNode(element.Children[1]));
                }
                case "Script":
                {
                    CheckAttributes(element, "code");
                    if (element.Children.Count != 0) throw Error(element, "<Script> must not have children");
                    var statements = ScriptParser.ParseStatements(GetRequiredAttribute(element, "code"), element.Location.File, element.GetValuePositions("code"));
                    foreach (var statement in statements)
                    {
                        if (statement.Variable[0] == '@') throw new KodamaBuildException(statement.Location, RootKeyMessage);
                        CheckRootKeys(statement.Value);
                    }
                    return new IrScript(element.Name, element.Location, statements);
                }
                case "ReactiveSequence":
                case "ReactiveFallback":
                    throw Error(element, $"<{element.Name}> was removed: guard the work with <While if=\"...\"> (script functions are called inside the expression)");
                case "Condition":
                    throw Error(element, "<Condition> was removed: use <If if=\"...\" else=\"Failure\"> around the work instead");
                case "Precondition":
                    throw Error(element, "<Precondition> was removed: use <If if=\"...\" else=\"Failure\">");
                case "Tree":
                case "Kodama":
                case "Variable":
                    throw Error(element, $"<{element.Name}> is not allowed here");
            }

            if (IsSwitch(element.Name)) return AnalyzeSwitch(element);
            return AnalyzeRegistered(element);
        }

        IrNode AnalyzeControl(XmlElement element, IrControlKind kind)
        {
            CheckAttributes(element);
            return new IrControl(element.Name, element.Location, kind, AnalyzeChildren(element));
        }

        IrNode AnalyzeDecorator(XmlElement element, IrDecoratorKind kind)
        {
            CheckAttributes(element);
            return new IrDecorator(element.Name, element.Location, kind, AnalyzeOnlyChild(element));
        }

        // しきい値は >0: その数、<0: 子の数 + 値 + 1（-1 は全部）、0 か省略: 既定値
        static int GetThreshold(int value, int defaultValue, int childCount)
        {
            if (value > 0) return value;
            if (value < 0) return childCount + value + 1;
            return defaultValue;
        }

        IrNode AnalyzeParallel(XmlElement element)
        {
            CheckAttributes(element, "success_count", "failure_count");
            var children = AnalyzeChildren(element);
            var success = GetThreshold(ReadOptionalParameter(element, "success_count", 0), children.Length, children.Length);
            var failure = GetThreshold(ReadOptionalParameter(element, "failure_count", 0), 1, children.Length);
            CheckThresholds(element, success, failure, children.Length);

            // 失敗数が「子の数 - 成功のしきい値」を超えたら成功には届かないので、そこで Failure にする（BT.CPP と同じ）
            if (failure > children.Length - success + 1) failure = children.Length - success + 1;
            return new IrParallel(element.Name, element.Location, success, failure, children);
        }

        IrNode AnalyzeParallelAll(XmlElement element)
        {
            CheckAttributes(element, "max_failures");
            var children = AnalyzeChildren(element);
            var failure = GetThreshold(ReadOptionalParameter(element, "max_failures", 1), 1, children.Length);
            CheckThresholds(element, children.Length, failure, children.Length);
            return new IrParallelAll(element.Name, element.Location, failure, children);
        }

        // 範囲の外だと、決着が付かないか、子を tick する前に決まってしまう
        static void CheckThresholds(XmlElement element, int success, int failure, int childCount)
        {
            if (success < 1 || success > childCount || failure < 1 || failure > childCount)
            {
                throw Error(element, $"<{element.Name}> thresholds must be between 1 and the number of children ({childCount})");
            }
        }

        IrNode AnalyzeIf(XmlElement element)
        {
            var isWhile = element.Name == "While";
            if (isWhile) CheckAttributes(element, "if", "else", "loop_count");
            else CheckAttributes(element, "if", "else");
            if (element.Children.Count != 1) throw Error(element, $"<{element.Name}> must have exactly one child");

            var otherwise = isWhile ? Status.Failure : Status.Success;
            var elseValue = element.GetAttributeValue("else");
            if (elseValue == "Failure" || elseValue == "FAILURE") otherwise = Status.Failure;
            else if (elseValue == "Success" || elseValue == "SUCCESS") otherwise = Status.Success;
            else if (elseValue != null) throw Error(element, $"<{element.Name}> else must be Success or Failure");

            var condition = ParseCondition(element);
            if (!isWhile) return new IrIf(element.Name, element.Location, condition, otherwise, AnalyzeNode(element.Children[0]));

            var loopCount = -1;
            var loopCountValue = element.GetAttributeValue("loop_count");
            if (loopCountValue != null && (!TryParseInteger(loopCountValue, out loopCount) || loopCount == 0 || loopCount < -1))
            {
                throw Error(element, "<While> loop_count must be -1 (endless) or a positive integer");
            }
            return new IrWhile(element.Name, element.Location, condition, otherwise, loopCount, AnalyzeNode(element.Children[0]));
        }

        // Switch と SwitchN（N は 1 以上の数）. SwitchLight など、Switch で始まる登録ノードは含めない
        static bool IsSwitch(string name)
        {
            if (!name.StartsWith("Switch", System.StringComparison.Ordinal)) return false;
            for (var i = "Switch".Length; i < name.Length; i++)
            {
                if (name[i] < '0' || name[i] > '9') return false;
            }
            return true;
        }

        IrNode AnalyzeSwitch(XmlElement element)
        {
            var digits = element.Name.Substring("Switch".Length);
            var expected = -1;
            if (digits.Length > 0 && (!TryParseInteger(digits, out expected) || expected < 1)) throw Error(element, $"unknown element <{element.Name}>");

            var variable = GetRequiredAttribute(element, "variable");
            var cases = new List<string>();
            for (var number = 1; ; number++)
            {
                var value = element.GetAttributeValue("case_" + number);
                if (value == null) break;
                cases.Add(value);
            }
            foreach (var attribute in element.Attributes)
            {
                var allowed = attribute.Name == "variable";
                for (var number = 1; number <= cases.Count && !allowed; number++)
                {
                    allowed = attribute.Name == "case_" + number;
                }
                if (!allowed) throw Error(element, $"<{element.Name}> has no attribute '{attribute.Name}'");
            }

            if (cases.Count == 0) throw Error(element, $"<{element.Name}> requires case_1");
            if (expected > 0 && cases.Count != expected) throw Error(element, $"<{element.Name}> requires case_1 .. case_{expected}");
            if (element.Children.Count != cases.Count + 1)
            {
                throw Error(element, $"<{element.Name}> needs {cases.Count + 1} children (one per case and a default)");
            }

            var conditions = new ScriptExpression[cases.Count];
            for (var i = 0; i < conditions.Length; i++)
            {
                var left = GetSwitchOperand(element, variable, false);
                var right = GetSwitchOperand(element, cases[i], true);
                conditions[i] = new ScriptBinaryExpression(element.Location, ScriptBinaryOperator.Equal, left, right);
            }
            return new IrSwitch(element.Name, element.Location, conditions, AnalyzeChildren(element));
        }

        // "{key}" なら変数. それ以外は、case なら比べる相手の型で読むリテラル、variable なら書き方から型を決めたリテラル
        static ScriptExpression GetSwitchOperand(XmlElement element, string text, bool isCase)
        {
            var location = element.Location;
            if (IsKey(text))
            {
                var name = text.Substring(1, text.Length - 2);
                if (name.Length > 0 && name[0] == '@') throw Error(element, RootKeyMessage);
                return new ScriptVariableExpression(location, name);
            }
            if (isCase) return new ScriptCaseLiteralExpression(location, text);

            if (text == "true" || text == "false") return new ScriptBooleanLiteralExpression(location, text == "true");
            if (long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var integer)) return new ScriptIntegerLiteralExpression(location, integer);
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)) return new ScriptFloatLiteralExpression(location, number);
            return new ScriptStringLiteralExpression(location, text);
        }

        IrNode AnalyzeRegistered(XmlElement element)
        {
            var schema = ComponentRegistry.GetSchema(element.Name);
            if (schema == null && strict) throw Error(element, $"unknown node type '{element.Name}'");

            var category = schema?.Category;
            if (category == ComponentCategory.ScriptFunction)
            {
                throw Error(element, $"'{element.Name}' is a script function: call it inside <If if=\"...\"> or <While if=\"...\">, e.g. if=\"{element.Name}(...)\"");
            }

            var ports = GetPorts(element);
            if (element.Children.Count == 0)
            {
                if (category == ComponentCategory.Decorator) throw Error(element, $"'{element.Name}' is a decorator and needs exactly one child");
                if (category == ComponentCategory.Control) throw Error(element, $"'{element.Name}' is a control node and needs at least one child");
                return new IrAction(element.Name, element.Location, element.Name, ports);
            }

            if (category == ComponentCategory.Action || category == ComponentCategory.SyncAction) throw Error(element, $"'{element.Name}' is an action and cannot have a child");

            // 未登録の種別は子の数で決める
            if (category == ComponentCategory.Decorator || (schema == null && element.Children.Count == 1))
            {
                if (element.Children.Count != 1) throw Error(element, $"<{element.Name}> (a custom decorator) must have exactly one child");
                return new IrCustomDecorator(element.Name, element.Location, element.Name, ports, AnalyzeNode(element.Children[0]));
            }
            return new IrCustomControl(element.Name, element.Location, element.Name, ports, AnalyzeChildren(element));
        }

        static IrPort[] GetPorts(XmlElement element)
        {
            var ports = new IrPort[element.Attributes.Count];
            for (var i = 0; i < ports.Length; i++)
            {
                var attribute = element.Attributes[i];
                if (IsKey(attribute.Value))
                {
                    var key = attribute.Value.Substring(1, attribute.Value.Length - 2);
                    if (key.Length > 0 && key[0] == '@') throw Error(element, RootKeyMessage);
                    ports[i] = new IrPort(attribute.Name, true, key);
                }
                else
                {
                    ports[i] = new IrPort(attribute.Name, false, attribute.Value);
                }
            }
            return ports;
        }

        static bool IsKey(string text) => text.Length >= 2 && text[0] == '{' && text[text.Length - 1] == '}';

        IrNode AnalyzeOnlyChild(XmlElement element)
        {
            if (element.Children.Count != 1) throw Error(element, $"<{element.Name}> must have exactly one child");
            return AnalyzeNode(element.Children[0]);
        }

        IrNode[] AnalyzeChildren(XmlElement element)
        {
            if (element.Children.Count == 0) throw Error(element, $"<{element.Name}> must have at least one child");
            var children = new IrNode[element.Children.Count];
            for (var i = 0; i < children.Length; i++)
            {
                children[i] = AnalyzeNode(element.Children[i]);
            }
            return children;
        }

        ScriptExpression ParseCondition(XmlElement element)
        {
            var condition = ScriptParser.ParseCondition(GetRequiredAttribute(element, "if"), element.Location.File, element.GetValuePositions("if"));
            CheckRootKeys(condition);
            return condition;
        }

        // ツリーの中身では '@' を使えない
        static void CheckRootKeys(ScriptExpression expression)
        {
            switch (expression)
            {
                case ScriptVariableExpression variable:
                    if (variable.Name[0] == '@') throw new KodamaBuildException(variable.Location, RootKeyMessage);
                    break;
                case ScriptCallExpression call:
                    foreach (var argument in call.Arguments)
                    {
                        if (argument.IsKey && argument.Text[0] == '@') throw new KodamaBuildException(argument.Location, RootKeyMessage);
                    }
                    break;
                case ScriptUnaryExpression unary:
                    CheckRootKeys(unary.Operand);
                    break;
                case ScriptBinaryExpression binary:
                    CheckRootKeys(binary.Left);
                    CheckRootKeys(binary.Right);
                    break;
                case ScriptTernaryExpression ternary:
                    CheckRootKeys(ternary.Condition);
                    CheckRootKeys(ternary.WhenTrue);
                    CheckRootKeys(ternary.WhenFalse);
                    break;
            }
        }

        static string GetRequiredAttribute(XmlElement element, string name) =>
            element.GetAttributeValue(name) ?? throw Error(element, $"<{element.Name}> requires '{name}'");

        // names 以外の属性をエラーにする
        static void CheckAttributes(XmlElement element, params string[] names)
        {
            foreach (var attribute in element.Attributes)
            {
                if (System.Array.IndexOf(names, attribute.Name) < 0) throw Error(element, $"<{element.Name}> has no attribute '{attribute.Name}'");
            }
        }

        // 整数の属性. alternative は BT.CPP での属性名
        static int ReadParameter(XmlElement element, string name, string alternative)
        {
            CheckAttributes(element, name, alternative);
            var value = element.GetAttributeValue(name);
            var attributeName = name;
            if (value == null)
            {
                value = element.GetAttributeValue(alternative);
                attributeName = alternative;
            }
            if (value == null) throw Error(element, $"<{element.Name}> requires '{name}'");
            if (!TryParseInteger(value, out var result)) throw Error(element, $"<{element.Name}> {attributeName}=\"{value}\" is not an integer");
            return result;
        }

        static int ReadOptionalParameter(XmlElement element, string name, int defaultValue)
        {
            var value = element.GetAttributeValue(name);
            if (value == null) return defaultValue;
            if (!TryParseInteger(value, out var result)) throw Error(element, $"<{element.Name}> {name}=\"{value}\" is not an integer");
            return result;
        }

        static bool TryParseInteger(string text, out int value) => int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }
}
