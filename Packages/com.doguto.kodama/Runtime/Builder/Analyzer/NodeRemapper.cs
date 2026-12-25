using System;
using System.Collections.Generic;
using System.Globalization;

namespace Kodama
{
    // SubTree の呼び出し先の展開済みの木を複製し、キーを付け替える. ノード名には namePrefix を付ける
    internal sealed class NodeRemapper
    {
        // 呼び出し先のキー名から、"{呼び出し側のキー}" か引数のリテラルを返す
        readonly Func<string, string> resolve;

        // 呼び出し先のシグネチャ. 式の変数をリテラルに置き換えるとき、型をここから引く
        readonly Dictionary<string, IrKey> signature;

        readonly string namePrefix;

        // 呼び出す <SubTree>. 入口のツリーなら null
        readonly Location? call;

        public NodeRemapper(Func<string, string> resolve, Dictionary<string, IrKey> signature, string namePrefix, Location? call)
        {
            this.resolve = resolve;
            this.signature = signature;
            this.namePrefix = namePrefix;
            this.call = call;
        }

        public IrNode Remap(IrNode node)
        {
            var name = namePrefix + node.Name;
            var location = call.HasValue ? node.Location.CalledFrom(call.Value) : node.Location;
            switch (node)
            {
                case IrAction action: return new IrAction(name, location, action.Type, RemapPorts(action.Ports));
                case IrScript script:
                {
                    var statements = new List<ScriptStatement>(script.Statements.Count);
                    foreach (var statement in script.Statements)
                    {
                        var resolved = resolve(statement.Variable);
                        if (!KeyNotation.IsKey(resolved))
                        {
                            throw new KodamaBuildException(statement.Location, $"cannot assign to '{statement.Variable}': the SubTree argument is the literal '{resolved}'");
                        }
                        statements.Add(new ScriptStatement(statement.Location, KeyNotation.GetKeyName(resolved), statement.Assignment, RemapExpression(statement.Value)));
                    }
                    return new IrScript(name, location, statements);
                }
                case IrDecorator decorator: return new IrDecorator(name, location, decorator.Kind, Remap(decorator.Child));
                case IrRepeat repeat: return new IrRepeat(name, location, repeat.Limit, Remap(repeat.Child));
                case IrRetry retry: return new IrRetry(name, location, retry.Limit, Remap(retry.Child));
                case IrTimeout timeout: return new IrTimeout(name, location, timeout.Milliseconds, Remap(timeout.Child));
                case IrDelay delay: return new IrDelay(name, location, delay.Milliseconds, Remap(delay.Child));
                case IrIf @if: return new IrIf(name, location, RemapExpression(@if.Condition), @if.Otherwise, Remap(@if.Child));
                case IrWhile @while: return new IrWhile(name, location, RemapExpression(@while.Condition), @while.Otherwise, @while.LoopCount, Remap(@while.Child));
                case IrCustomDecorator decorator: return new IrCustomDecorator(name, location, decorator.Type, RemapPorts(decorator.Ports), Remap(decorator.Child));
                case IrControl control: return new IrControl(name, location, control.Kind, RemapChildren(control.Children));
                case IrParallel parallel: return new IrParallel(name, location, parallel.SuccessThreshold, parallel.FailureThreshold, RemapChildren(parallel.Children));
                case IrParallelAll parallel: return new IrParallelAll(name, location, parallel.FailureThreshold, RemapChildren(parallel.Children));
                case IrIfElse ifElse: return new IrIfElse(name, location, RemapExpression(ifElse.Condition), Remap(ifElse.WhenTrue), Remap(ifElse.WhenFalse));
                case IrSwitch @switch:
                {
                    var cases = new ScriptExpression[@switch.Cases.Length];
                    for (var i = 0; i < cases.Length; i++)
                    {
                        cases[i] = RemapExpression(@switch.Cases[i]);
                    }
                    return new IrSwitch(name, location, cases, RemapChildren(@switch.Children));
                }
                case IrCustomControl control: return new IrCustomControl(name, location, control.Type, RemapPorts(control.Ports), RemapChildren(control.Children));
            }
            throw new ArgumentException($"unknown IR node {node.GetType().Name}");
        }

        IrNode[] RemapChildren(IrNode[] children)
        {
            var remapped = new IrNode[children.Length];
            for (var i = 0; i < remapped.Length; i++)
            {
                remapped[i] = Remap(children[i]);
            }
            return remapped;
        }

        IrPort[] RemapPorts(IrPort[] ports)
        {
            var remapped = new IrPort[ports.Length];
            for (var i = 0; i < remapped.Length; i++)
            {
                var port = ports[i];
                if (!port.IsKey)
                {
                    remapped[i] = port;
                    continue;
                }
                var resolved = resolve(port.Text);
                var isKey = KeyNotation.IsKey(resolved);
                remapped[i] = new IrPort(port.Name, isKey, isKey ? KeyNotation.GetKeyName(resolved) : resolved);
            }
            return remapped;
        }

        // リテラルは変わらないので、そのまま使う
        ScriptExpression RemapExpression(ScriptExpression expression)
        {
            switch (expression)
            {
                case ScriptVariableExpression variable:
                {
                    var location = variable.Location;
                    var resolved = resolve(variable.Name);
                    if (KeyNotation.IsKey(resolved)) return new ScriptVariableExpression(location, KeyNotation.GetKeyName(resolved));

                    // 引数のリテラルは呼び出し先のキーの型で読む. 型が決まっていなければ、書き方から型を決める
                    var culture = CultureInfo.InvariantCulture;
                    var type = signature.TryGetValue(variable.Name, out var key) && key.Type != null ? TreeAnalyzer.GetScriptType(key.Type) : ScriptType.Unknown;
                    if (type == ScriptType.Unknown)
                    {
                        if (resolved == "true" || resolved == "false") type = ScriptType.Boolean;
                        else if (long.TryParse(resolved, NumberStyles.AllowLeadingSign, culture, out _)) type = ScriptType.Integer;
                        else if (double.TryParse(resolved, NumberStyles.Float, culture, out _)) type = ScriptType.Float;
                        else type = ScriptType.String;
                    }
                    switch (type)
                    {
                        case ScriptType.Boolean: return new ScriptBooleanLiteralExpression(location, resolved == "true");
                        case ScriptType.Integer: return new ScriptIntegerLiteralExpression(location, long.Parse(resolved, NumberStyles.AllowLeadingSign, culture));
                        case ScriptType.Float: return new ScriptFloatLiteralExpression(location, double.Parse(resolved, NumberStyles.Float, culture));
                    }
                    return new ScriptStringLiteralExpression(location, resolved);
                }
                case ScriptCallExpression call:
                {
                    // ScriptFunction の呼び出しの引数は、ポートと同じく付け替える
                    var arguments = new ScriptCallArgument[call.Arguments.Length];
                    for (var i = 0; i < arguments.Length; i++)
                    {
                        var argument = call.Arguments[i];
                        if (!argument.IsKey)
                        {
                            arguments[i] = argument;
                            continue;
                        }
                        var resolved = resolve(argument.Text);
                        var isKey = KeyNotation.IsKey(resolved);
                        arguments[i] = new ScriptCallArgument(argument.Location, argument.Port, isKey, isKey ? KeyNotation.GetKeyName(resolved) : resolved);
                    }
                    return new ScriptCallExpression(call.Location, call.Name, arguments);
                }
                case ScriptUnaryExpression unary: return new ScriptUnaryExpression(unary.Location, unary.Operator, RemapExpression(unary.Operand));
                case ScriptBinaryExpression binary: return new ScriptBinaryExpression(binary.Location, binary.Operator, RemapExpression(binary.Left), RemapExpression(binary.Right));
                case ScriptTernaryExpression ternary:
                    return new ScriptTernaryExpression(ternary.Location, RemapExpression(ternary.Condition), RemapExpression(ternary.WhenTrue), RemapExpression(ternary.WhenFalse));
            }
            return expression;
        }
    }
}
