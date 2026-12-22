using System;
using System.Collections.Generic;

namespace Kodama
{
    // SubTree の呼び出し先の展開済みの木を複製し、キーを rename で付け替える. ノード名には namePrefix を付ける
    internal static class NodeRemapper
    {
        public static IrNode Remap(IrNode node, Func<string, string> rename, string namePrefix)
        {
            var name = namePrefix + node.Name;
            var location = node.Location;
            switch (node)
            {
                case IrAction action: return new IrAction(name, location, action.Type, RemapPorts(action.Ports, rename));
                case IrScript script:
                {
                    var statements = new List<ScriptStatement>(script.Statements.Count);
                    foreach (var statement in script.Statements)
                    {
                        statements.Add(new ScriptStatement(statement.Location, rename(statement.Variable), statement.Assignment, RemapExpression(statement.Value, rename)));
                    }
                    return new IrScript(name, location, statements);
                }
                case IrDecorator decorator: return new IrDecorator(name, location, decorator.Kind, Remap(decorator.Child, rename, namePrefix));
                case IrRepeat repeat: return new IrRepeat(name, location, repeat.Limit, Remap(repeat.Child, rename, namePrefix));
                case IrRetry retry: return new IrRetry(name, location, retry.Limit, Remap(retry.Child, rename, namePrefix));
                case IrTimeout timeout: return new IrTimeout(name, location, timeout.Milliseconds, Remap(timeout.Child, rename, namePrefix));
                case IrDelay delay: return new IrDelay(name, location, delay.Milliseconds, Remap(delay.Child, rename, namePrefix));
                case IrIf @if: return new IrIf(name, location, RemapExpression(@if.Condition, rename), @if.Otherwise, Remap(@if.Child, rename, namePrefix));
                case IrWhile @while:
                    return new IrWhile(name, location, RemapExpression(@while.Condition, rename), @while.Otherwise, @while.LoopCount, Remap(@while.Child, rename, namePrefix));
                case IrCustomDecorator decorator:
                    return new IrCustomDecorator(name, location, decorator.Type, RemapPorts(decorator.Ports, rename), Remap(decorator.Child, rename, namePrefix));
                case IrControl control: return new IrControl(name, location, control.Kind, RemapChildren(control.Children, rename, namePrefix));
                case IrParallel parallel:
                    return new IrParallel(name, location, parallel.SuccessThreshold, parallel.FailureThreshold, RemapChildren(parallel.Children, rename, namePrefix));
                case IrParallelAll parallel: return new IrParallelAll(name, location, parallel.FailureThreshold, RemapChildren(parallel.Children, rename, namePrefix));
                case IrIfElse ifElse:
                    return new IrIfElse(name, location, RemapExpression(ifElse.Condition, rename), Remap(ifElse.WhenTrue, rename, namePrefix), Remap(ifElse.WhenFalse, rename, namePrefix));
                case IrSwitch @switch:
                {
                    var cases = new ScriptExpression[@switch.Cases.Length];
                    for (var i = 0; i < cases.Length; i++)
                    {
                        cases[i] = RemapExpression(@switch.Cases[i], rename);
                    }
                    return new IrSwitch(name, location, cases, RemapChildren(@switch.Children, rename, namePrefix));
                }
                case IrCustomControl control: return new IrCustomControl(name, location, control.Type, RemapPorts(control.Ports, rename), RemapChildren(control.Children, rename, namePrefix));
            }
            throw new ArgumentException($"unknown IR node {node.GetType().Name}");
        }

        static IrNode[] RemapChildren(IrNode[] children, Func<string, string> rename, string namePrefix)
        {
            var remapped = new IrNode[children.Length];
            for (var i = 0; i < remapped.Length; i++)
            {
                remapped[i] = Remap(children[i], rename, namePrefix);
            }
            return remapped;
        }

        static IrPort[] RemapPorts(IrPort[] ports, Func<string, string> rename)
        {
            var remapped = new IrPort[ports.Length];
            for (var i = 0; i < remapped.Length; i++)
            {
                var port = ports[i];
                remapped[i] = port.IsKey ? new IrPort(port.Name, true, rename(port.Text)) : port;
            }
            return remapped;
        }

        // リテラルは変わらないので、そのまま使う
        static ScriptExpression RemapExpression(ScriptExpression expression, Func<string, string> rename)
        {
            switch (expression)
            {
                case ScriptVariableExpression variable: return new ScriptVariableExpression(variable.Location, rename(variable.Name));
                case ScriptCallExpression call:
                {
                    // ScriptFunction の呼び出しの引数は、ポートと同じく付け替える
                    var arguments = new ScriptCallArgument[call.Arguments.Length];
                    for (var i = 0; i < arguments.Length; i++)
                    {
                        var argument = call.Arguments[i];
                        arguments[i] = argument.IsKey ? new ScriptCallArgument(argument.Location, argument.Port, true, rename(argument.Text)) : argument;
                    }
                    return new ScriptCallExpression(call.Location, call.Name, arguments);
                }
                case ScriptUnaryExpression unary: return new ScriptUnaryExpression(unary.Location, unary.Operator, RemapExpression(unary.Operand, rename));
                case ScriptBinaryExpression binary:
                    return new ScriptBinaryExpression(binary.Location, binary.Operator, RemapExpression(binary.Left, rename), RemapExpression(binary.Right, rename));
                case ScriptTernaryExpression ternary:
                    return new ScriptTernaryExpression(
                        ternary.Location, RemapExpression(ternary.Condition, rename), RemapExpression(ternary.WhenTrue, rename), RemapExpression(ternary.WhenFalse, rename));
            }
            return expression;
        }
    }
}
