using System;
using System.Collections.Generic;
using System.Globalization;

namespace Kodama
{
    // 型の検査を済ませた式を、評価の木を作る関数（ScriptFactory）にする. Template の構築のときに 1 回.
    // 変数の型はスロットの型で決める. variableTypes は ScriptTypeChecker.Infer(final = true) 済み、変数はすべて layout にあること
    internal sealed class ScriptCompiler
    {
        readonly Dictionary<string, ScriptVariableType> variableTypes;
        readonly SlotLayout layout;
        readonly Func<ScriptCallExpression, ScriptFactory<ScriptEvaluator<bool>>> compileCall;

        ScriptCompiler(Dictionary<string, ScriptVariableType> variableTypes, SlotLayout layout, Func<ScriptCallExpression, ScriptFactory<ScriptEvaluator<bool>>> compileCall)
        {
            this.variableTypes = variableTypes;
            this.layout = layout;
            this.compileCall = compileCall;
        }

        // compileCall は ScriptFunction の呼び出しを作る（引数のポートを結ぶのは Generator）
        public static ScriptFactory<ScriptEvaluator<bool>> CompileCondition(
            ScriptExpression condition,
            Dictionary<string, ScriptVariableType> variableTypes,
            SlotLayout layout,
            Func<ScriptCallExpression, ScriptFactory<ScriptEvaluator<bool>>> compileCall) =>
            new ScriptCompiler(variableTypes, layout, compileCall).CompileBoolean(condition);

        public static ScriptFactory<ScriptAssigner[]> CompileStatements(
            List<ScriptStatement> statements,
            Dictionary<string, ScriptVariableType> variableTypes,
            SlotLayout layout,
            Func<ScriptCallExpression, ScriptFactory<ScriptEvaluator<bool>>> compileCall)
        {
            var compiler = new ScriptCompiler(variableTypes, layout, compileCall);
            var factories = new ScriptFactory<ScriptAssigner>[statements.Count];
            for (var i = 0; i < factories.Length; i++)
            {
                factories[i] = compiler.CompileAssigner(statements[i]);
            }

            return context =>
            {
                var assigners = new ScriptAssigner[factories.Length];
                for (var i = 0; i < assigners.Length; i++)
                {
                    assigners[i] = factories[i](context);
                }
                return assigners;
            };
        }

        // リテラルだけの式を計算し、結果をリテラルにする. 実行時と同じ評価の木で計算するので、値は必ず一致する
        public static ScriptExpression EvaluateLiterals(ScriptExpression expression)
        {
            // 変数も呼び出しもないので、スロットなどは使わない
            var compiler = new ScriptCompiler(new Dictionary<string, ScriptVariableType>(), null, null);
            switch (compiler.GetExpressionType(expression))
            {
                case ScriptType.Boolean:
                    return new ScriptBooleanLiteralExpression(expression.Location, compiler.CompileBoolean(expression)(null).Evaluate());
                case ScriptType.Integer:
                    return new ScriptIntegerLiteralExpression(expression.Location, compiler.CompileInteger(expression)(null).Evaluate());
                case ScriptType.Float:
                    return new ScriptFloatLiteralExpression(expression.Location, compiler.CompileFloat(expression)(null).Evaluate());
                default:
                    return new ScriptStringLiteralExpression(expression.Location, compiler.CompileString(expression)(null).Evaluate());
            }
        }

        ScriptFactory<ScriptEvaluator<bool>> CompileBoolean(ScriptExpression expression)
        {
            switch (expression)
            {
                case ScriptBooleanLiteralExpression literal:
                {
                    var constant = new Constant<bool>(literal.Value);
                    return context => constant;
                }
                case ScriptCaseLiteralExpression literal:
                {
                    var constant = new Constant<bool>(literal.Text == "true");
                    return context => constant;
                }
                case ScriptVariableExpression variable:
                {
                    var index = GetSlotIndex(variable.Name, typeof(bool));
                    return context => new Read<bool>((Slot<bool>)context.Slots[index]);
                }
                case ScriptUnaryExpression unary:
                {
                    var operand = CompileBoolean(unary.Operand);
                    return context => new BooleanNot(operand(context));
                }
                case ScriptBinaryExpression binary when binary.Operator == ScriptBinaryOperator.And || binary.Operator == ScriptBinaryOperator.Or:
                {
                    var operands = new List<ScriptFactory<ScriptEvaluator<bool>>>();
                    CollectOperands(binary, binary.Operator, operands);
                    var factories = operands.ToArray();
                    var isAnd = binary.Operator == ScriptBinaryOperator.And;
                    return context =>
                    {
                        var evaluators = new ScriptEvaluator<bool>[factories.Length];
                        for (var i = 0; i < evaluators.Length; i++)
                        {
                            evaluators[i] = factories[i](context);
                        }
                        return isAnd ? new BooleanAnd(evaluators) : (ScriptEvaluator<bool>)new BooleanOr(evaluators);
                    };
                }
                case ScriptBinaryExpression binary:
                    switch (binary.Operator)
                    {
                        case ScriptBinaryOperator.Less: return CompileOrder<LessOperator>(binary);
                        case ScriptBinaryOperator.LessEqual: return CompileOrder<LessEqualOperator>(binary);
                        case ScriptBinaryOperator.Greater: return CompileOrder<GreaterOperator>(binary);
                        case ScriptBinaryOperator.GreaterEqual: return CompileOrder<GreaterEqualOperator>(binary);
                        case ScriptBinaryOperator.Equal: return CompileEquality<EqualOperator>(binary);
                        case ScriptBinaryOperator.NotEqual: return CompileEquality<NotEqualOperator>(binary);
                    }
                    break;
                case ScriptTernaryExpression ternary:
                {
                    var condition = CompileBoolean(ternary.Condition);
                    var whenTrue = CompileBoolean(ternary.WhenTrue);
                    var whenFalse = CompileBoolean(ternary.WhenFalse);
                    return context =>
                        new Ternary<bool>(condition(context), whenTrue(context), whenFalse(context));
                }
                case ScriptCallExpression call:
                    return compileCall(call);
            }
            throw new InvalidOperationException("not a bool expression");
        }

        // 同じ演算子（&& か ||）の入れ子を、左から順に 1 列に並べる
        void CollectOperands(ScriptExpression expression, ScriptBinaryOperator @operator, List<ScriptFactory<ScriptEvaluator<bool>>> operands)
        {
            if (expression is ScriptBinaryExpression binary && binary.Operator == @operator)
            {
                CollectOperands(binary.Left, @operator, operands);
                CollectOperands(binary.Right, @operator, operands);
                return;
            }
            operands.Add(CompileBoolean(expression));
        }

        ScriptFactory<ScriptEvaluator<bool>> CompileOrder<TOperator>(ScriptBinaryExpression binary) where TOperator : struct, INumericComparisonOperator
        {
            if (GetExpressionType(binary.Left) == ScriptType.Float || GetExpressionType(binary.Right) == ScriptType.Float)
            {
                var floatLeft = CompileFloat(binary.Left);
                var floatRight = CompileFloat(binary.Right);
                return context => new FloatComparison<TOperator>(floatLeft(context), floatRight(context));
            }

            var left = CompileInteger(binary.Left);
            var right = CompileInteger(binary.Right);
            return context => new IntegerComparison<TOperator>(left(context), right(context));
        }

        ScriptFactory<ScriptEvaluator<bool>> CompileEquality<TOperator>(ScriptBinaryExpression binary) where TOperator : struct, INumericComparisonOperator, IEqualityOperator
        {
            switch (GetExpressionType(binary.Left))
            {
                case ScriptType.Boolean:
                {
                    var left = CompileBoolean(binary.Left);
                    var right = CompileBoolean(binary.Right);
                    return context => new BooleanEquality<TOperator>(left(context), right(context));
                }
                case ScriptType.String:
                {
                    var left = CompileString(binary.Left);
                    var right = CompileString(binary.Right);
                    return context => new StringEquality<TOperator>(left(context), right(context));
                }
                default:
                    return CompileOrder<TOperator>(binary);
            }
        }

        ScriptFactory<ScriptEvaluator<long>> CompileInteger(ScriptExpression expression)
        {
            switch (expression)
            {
                case ScriptIntegerLiteralExpression literal:
                {
                    var constant = new Constant<long>(literal.Value);
                    return context => constant;
                }
                case ScriptCaseLiteralExpression literal:
                {
                    var constant = new Constant<long>(long.Parse(literal.Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture));
                    return context => constant;
                }
                case ScriptVariableExpression variable:
                {
                    var index = GetSlotIndex(variable.Name, typeof(int), typeof(long));
                    if (layout.Keys[index].Type.ValueType == typeof(int)) return context => new Int32Read((Slot<int>)context.Slots[index]);
                    return context => new Read<long>((Slot<long>)context.Slots[index]);
                }
                case ScriptUnaryExpression unary:
                {
                    var operand = CompileInteger(unary.Operand);
                    return context => new IntegerNegate(operand(context));
                }
                case ScriptBinaryExpression binary:
                    switch (binary.Operator)
                    {
                        case ScriptBinaryOperator.Add: return CompileIntegerArithmetic<AddOperator>(binary);
                        case ScriptBinaryOperator.Subtract: return CompileIntegerArithmetic<SubtractOperator>(binary);
                        case ScriptBinaryOperator.Multiply: return CompileIntegerArithmetic<MultiplyOperator>(binary);
                        case ScriptBinaryOperator.Divide: return CompileIntegerArithmetic<DivideOperator>(binary);
                        case ScriptBinaryOperator.Modulo: return CompileIntegerArithmetic<ModuloOperator>(binary);
                    }
                    break;
                case ScriptTernaryExpression ternary:
                {
                    var condition = CompileBoolean(ternary.Condition);
                    var whenTrue = CompileInteger(ternary.WhenTrue);
                    var whenFalse = CompileInteger(ternary.WhenFalse);
                    return context =>
                        new Ternary<long>(condition(context), whenTrue(context), whenFalse(context));
                }
            }
            throw new InvalidOperationException("not an int expression");
        }

        ScriptFactory<ScriptEvaluator<long>> CompileIntegerArithmetic<TOperator>(ScriptBinaryExpression binary) where TOperator : struct, IIntegerOperator
        {
            var left = CompileInteger(binary.Left);
            var right = CompileInteger(binary.Right);
            return context => new IntegerArithmetic<TOperator>(left(context), right(context));
        }

        // int の式は double にしてから使う
        ScriptFactory<ScriptEvaluator<double>> CompileFloat(ScriptExpression expression)
        {
            if (GetExpressionType(expression) == ScriptType.Integer)
            {
                var integer = CompileInteger(expression);
                return context => new IntegerToFloat(integer(context));
            }

            switch (expression)
            {
                case ScriptFloatLiteralExpression literal:
                {
                    var constant = new Constant<double>(literal.Value);
                    return context => constant;
                }
                case ScriptCaseLiteralExpression literal:
                {
                    var constant = new Constant<double>(double.Parse(literal.Text, NumberStyles.Float, CultureInfo.InvariantCulture));
                    return context => constant;
                }
                case ScriptVariableExpression variable:
                {
                    var index = GetSlotIndex(variable.Name, typeof(float), typeof(double));
                    if (layout.Keys[index].Type.ValueType == typeof(float)) return context => new SingleRead((Slot<float>)context.Slots[index]);
                    return context => new Read<double>((Slot<double>)context.Slots[index]);
                }
                case ScriptUnaryExpression unary:
                {
                    var operand = CompileFloat(unary.Operand);
                    return context => new FloatNegate(operand(context));
                }
                case ScriptBinaryExpression binary:
                    switch (binary.Operator)
                    {
                        case ScriptBinaryOperator.Add: return CompileFloatArithmetic<AddOperator>(binary);
                        case ScriptBinaryOperator.Subtract: return CompileFloatArithmetic<SubtractOperator>(binary);
                        case ScriptBinaryOperator.Multiply: return CompileFloatArithmetic<MultiplyOperator>(binary);
                        case ScriptBinaryOperator.Divide: return CompileFloatArithmetic<DivideOperator>(binary);
                    }
                    break;
                case ScriptTernaryExpression ternary:
                {
                    var condition = CompileBoolean(ternary.Condition);
                    var whenTrue = CompileFloat(ternary.WhenTrue);
                    var whenFalse = CompileFloat(ternary.WhenFalse);
                    return context =>
                        new Ternary<double>(condition(context), whenTrue(context), whenFalse(context));
                }
            }
            throw new InvalidOperationException("not a float expression");
        }

        ScriptFactory<ScriptEvaluator<double>> CompileFloatArithmetic<TOperator>(ScriptBinaryExpression binary) where TOperator : struct, IFloatOperator
        {
            var left = CompileFloat(binary.Left);
            var right = CompileFloat(binary.Right);
            return context => new FloatArithmetic<TOperator>(left(context), right(context));
        }

        ScriptFactory<ScriptEvaluator<string>> CompileString(ScriptExpression expression)
        {
            switch (expression)
            {
                case ScriptStringLiteralExpression literal:
                {
                    var constant = new Constant<string>(literal.Value);
                    return context => constant;
                }
                case ScriptCaseLiteralExpression literal:
                {
                    var constant = new Constant<string>(literal.Text);
                    return context => constant;
                }
                case ScriptVariableExpression variable:
                {
                    var index = GetSlotIndex(variable.Name, typeof(string));
                    return context => new Read<string>((Slot<string>)context.Slots[index]);
                }
                case ScriptTernaryExpression ternary:
                {
                    var condition = CompileBoolean(ternary.Condition);
                    var whenTrue = CompileString(ternary.WhenTrue);
                    var whenFalse = CompileString(ternary.WhenFalse);
                    return context =>
                        new Ternary<string>(condition(context), whenTrue(context), whenFalse(context));
                }
            }
            throw new InvalidOperationException("not a string expression");
        }

        ScriptFactory<ScriptAssigner> CompileAssigner(ScriptStatement statement)
        {
            var index = layout.GetIndex(statement.Variable);
            if (index < 0) throw new InvalidOperationException($"'{statement.Variable}' is not in the slot layout");
            var type = layout.Keys[index].Type.ValueType;

            if (type == typeof(bool))
            {
                var value = CompileBoolean(statement.Value);
                return context => new BooleanSet((Slot<bool>)context.Slots[index], value(context));
            }
            if (type == typeof(string))
            {
                var value = CompileString(statement.Value);
                return context => new StringSet((Slot<string>)context.Slots[index], value(context));
            }
            if (type == typeof(int) || type == typeof(long))
            {
                var value = CompileInteger(statement.Value);
                var isInt32 = type == typeof(int);
                switch (statement.Assignment)
                {
                    case ScriptAssignment.Set:
                        if (isInt32) return context => new Int32Set((Slot<int>)context.Slots[index], value(context));
                        return context => new Int64Set((Slot<long>)context.Slots[index], value(context));
                    case ScriptAssignment.Add: return CompileIntegerUpdate<AddOperator>(index, isInt32, value);
                    case ScriptAssignment.Subtract: return CompileIntegerUpdate<SubtractOperator>(index, isInt32, value);
                    case ScriptAssignment.Multiply: return CompileIntegerUpdate<MultiplyOperator>(index, isInt32, value);
                    case ScriptAssignment.Divide: return CompileIntegerUpdate<DivideOperator>(index, isInt32, value);
                }
            }
            if (type == typeof(float) || type == typeof(double))
            {
                var value = CompileFloat(statement.Value);
                var isSingle = type == typeof(float);
                switch (statement.Assignment)
                {
                    case ScriptAssignment.Set:
                        if (isSingle) return context => new SingleSet((Slot<float>)context.Slots[index], value(context));
                        return context => new DoubleSet((Slot<double>)context.Slots[index], value(context));
                    case ScriptAssignment.Add: return CompileFloatUpdate<AddOperator>(index, isSingle, value);
                    case ScriptAssignment.Subtract: return CompileFloatUpdate<SubtractOperator>(index, isSingle, value);
                    case ScriptAssignment.Multiply: return CompileFloatUpdate<MultiplyOperator>(index, isSingle, value);
                    case ScriptAssignment.Divide: return CompileFloatUpdate<DivideOperator>(index, isSingle, value);
                }
            }
            throw new InvalidOperationException($"cannot assign to '{statement.Variable}' ({type})");
        }

        static ScriptFactory<ScriptAssigner> CompileIntegerUpdate<TOperator>(int index, bool isInt32, ScriptFactory<ScriptEvaluator<long>> value) where TOperator : struct, IIntegerOperator
        {
            if (isInt32) return context => new Int32Update<TOperator>((Slot<int>)context.Slots[index], value(context));
            return context => new Int64Update<TOperator>((Slot<long>)context.Slots[index], value(context));
        }

        static ScriptFactory<ScriptAssigner> CompileFloatUpdate<TOperator>(int index, bool isSingle, ScriptFactory<ScriptEvaluator<double>> value) where TOperator : struct, IFloatOperator
        {
            if (isSingle) return context => new SingleUpdate<TOperator>((Slot<float>)context.Slots[index], value(context));
            return context => new DoubleUpdate<TOperator>((Slot<double>)context.Slots[index], value(context));
        }

        ScriptType GetExpressionType(ScriptExpression expression) => ScriptTypeChecker.GetExpressionType(expression, variableTypes);

        int GetSlotIndex(string name, Type type, Type otherType = null)
        {
            var index = layout.GetIndex(name);
            if (index < 0) throw new InvalidOperationException($"'{name}' is not in the slot layout");
            var slotType = layout.Keys[index].Type.ValueType;
            if (slotType != type && slotType != otherType) throw new InvalidOperationException($"'{name}' has an unexpected slot type {slotType}");
            return index;
        }
    }
}
