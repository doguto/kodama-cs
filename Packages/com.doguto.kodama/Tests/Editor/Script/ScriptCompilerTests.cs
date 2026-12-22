using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class ScriptCompilerTests
    {
        sealed class IsPositive : ScriptFunction
        {
            public int Evaluations;
            In<long> x;

            public Context GetContext() => Context;

            protected override void Bind(in PortBinder portBinder, InjectTable injectTable)
            {
                x = portBinder.In<long>(0);
            }

            public override bool Evaluate()
            {
                Evaluations++;
                return x.Value > 0;
            }
        }

        static readonly Dictionary<Type, ScriptType> scriptTypes = new Dictionary<Type, ScriptType>
        {
            { typeof(bool), ScriptType.Boolean },
            { typeof(int), ScriptType.Integer },
            { typeof(long), ScriptType.Integer },
            { typeof(float), ScriptType.Float },
            { typeof(double), ScriptType.Float },
            { typeof(string), ScriptType.String },
        };

        // 推論で決まった変数のスロット
        static readonly Dictionary<ScriptType, SlotType> inferredSlotTypes = new Dictionary<ScriptType, SlotType>
        {
            { ScriptType.Boolean, SlotType<bool>.Instance },
            { ScriptType.Integer, SlotType<long>.Instance },
            { ScriptType.Float, SlotType<double>.Instance },
            { ScriptType.String, SlotType<string>.Instance },
        };

        // 1 つのツリーの式とスクリプトを Template にし、個体を作る
        sealed class Fixture
        {
            public readonly List<IsPositive> Functions = new List<IsPositive>();
            readonly List<ScriptFactory<ScriptEvaluator<bool>>> conditions = new List<ScriptFactory<ScriptEvaluator<bool>>>();
            readonly List<ScriptFactory<ScriptAssigner[]>> scripts = new List<ScriptFactory<ScriptAssigner[]>>();
            readonly SlotLayout layout;

            // declared は <Variable> やポートで型の決まったキー
            public Fixture(string[] conditionTexts, string[] scriptTexts, params BlackboardKey[] declared)
                : this(
                    conditionTexts.Select(text => ScriptParser.ParseCondition(text, "t.xml", null)).ToList(),
                    scriptTexts.Select(text => ScriptParser.ParseStatements(text, "t.xml", null)).ToList(),
                    declared)
            {
            }

            public Fixture(List<ScriptExpression> conditionAsts, List<List<ScriptStatement>> scriptAsts, params BlackboardKey[] declared)
            {
                var environment = declared.ToDictionary(key => key.Name, key => new ScriptVariableType(scriptTypes[key.Type.ValueType], true));
                ScriptTypeChecker.Infer(conditionAsts, scriptAsts, environment, true);

                var keys = declared.ToList();
                foreach (var pair in environment)
                {
                    if (!pair.Value.Fixed) keys.Add(new BlackboardKey(pair.Key, inferredSlotTypes[pair.Value.Type]));
                }
                layout = new SlotLayout(keys.ToArray());

                foreach (var condition in conditionAsts)
                {
                    conditions.Add(ScriptCompiler.CompileCondition(condition, environment, layout, CompileCall));
                }
                foreach (var statements in scriptAsts)
                {
                    scripts.Add(ScriptCompiler.CompileStatements(statements, environment, layout, CompileCall));
                }
            }

            // IsPositive(x: key) か IsPositive(x: 整数)
            ScriptFactory<ScriptEvaluator<bool>> CompileCall(ScriptCallExpression call)
            {
                var argument = call.Arguments[0];
                var index = argument.IsKey ? layout.GetIndex(argument.Text) : -1;
                var literal = argument.IsKey ? 0 : long.Parse(argument.Text);
                return (slots, injectTable, context) =>
                {
                    var function = new IsPositive();
                    function.Bind(new[] { index < 0 ? new Slot<long> { Value = literal } : slots[index] }, injectTable);
                    function.context = context;
                    Functions.Add(function);
                    return new ScriptFunctionCall(function);
                };
            }

            public Instance Instantiate(Blackboard blackboard)
            {
                var slots = blackboard.Allocate(layout);
                var injectTable = new InjectTable();
                var context = new Context();
                return new Instance(
                    context,
                    conditions.Select(factory => factory(slots, injectTable, context)).ToArray(),
                    scripts.Select(factory => factory(slots, injectTable, context)).ToArray());
            }
        }

        sealed class Instance
        {
            public readonly Context Context;
            readonly ScriptEvaluator<bool>[] conditions;
            readonly ScriptAssigner[][] scripts;

            public Instance(Context context, ScriptEvaluator<bool>[] conditions, ScriptAssigner[][] scripts)
            {
                Context = context;
                this.conditions = conditions;
                this.scripts = scripts;
            }

            public bool Evaluate(int index = 0) => conditions[index].Evaluate();

            public void Execute(int index = 0)
            {
                foreach (var assigner in scripts[index])
                {
                    assigner.Execute();
                }
            }
        }

        static BlackboardKey Key<T>(string name) => new BlackboardKey(name, SlotType<T>.Instance);

        static Blackboard Run(string script, params BlackboardKey[] declared) => Run(script, new Blackboard(), declared);

        static Blackboard Run(string script, Blackboard blackboard, params BlackboardKey[] declared)
        {
            new Fixture(new string[0], new[] { script }, declared).Instantiate(blackboard).Execute();
            return blackboard;
        }

        static bool Evaluate(string condition, Blackboard blackboard, params BlackboardKey[] declared) =>
            new Fixture(new[] { condition }, new string[0], declared).Instantiate(blackboard).Evaluate();

        [TestCase("x := 1 + 2 * 3", 7L)]
        [TestCase("x := (1 + 2) * 3", 9L)]
        [TestCase("x := 7 - 10", -3L)]
        [TestCase("x := 7 / 2", 3L)]
        [TestCase("x := -7 / 2", -3L)]
        [TestCase("x := 7 % 3", 1L)]
        [TestCase("x := -7 % 3", -1L)]
        [TestCase("x := 7 % -3", 1L)]
        [TestCase("x := 7 / 0", 0L)]
        [TestCase("x := 7 % 0", 0L)]
        [TestCase("x := 7 / -1", -7L)]
        [TestCase("x := 7 % -1", 0L)]
        [TestCase("x := 9223372036854775807 + 1", long.MinValue)]
        [TestCase("x := -9223372036854775807 - 2", long.MaxValue)]
        [TestCase("x := 4611686018427387904 * 2", long.MinValue)]
        [TestCase("x := true ? 1 : 2", 1L)]
        [TestCase("x := 1 < 2 && false ? 1 : 2", 2L)]
        public void EvaluatesIntegerExpressions(string script, long expected)
        {
            Assert.That(Run(script).Get<long>("x"), Is.EqualTo(expected));
        }

        [Test]
        public void DividingTheMinimumByMinusOneDoesNotThrow()
        {
            var blackboard = new Blackboard();
            blackboard.Set("m", long.MinValue);
            Run("d := m / -1; r := m % -1; n := -m", blackboard, Key<long>("m"));
            Assert.That(blackboard.Get<long>("d"), Is.EqualTo(long.MinValue));
            Assert.That(blackboard.Get<long>("r"), Is.EqualTo(0L));
            Assert.That(blackboard.Get<long>("n"), Is.EqualTo(long.MinValue));
        }

        [TestCase("x := 7 / 2.0", 3.5)]
        [TestCase("x := 1 + 0.5", 1.5)]
        [TestCase("x := -0.5 * 3", -1.5)]
        [TestCase("x := 1 / 0.0", double.PositiveInfinity)]
        [TestCase("x := true ? 1 : 2.5", 1.0)]
        [TestCase("x := 1; x += 0.25", 1.25)]
        [TestCase("x := 3; x /= 2.0", 1.5)]
        public void EvaluatesFloatExpressions(string script, double expected)
        {
            Assert.That(Run(script).Get<double>("x"), Is.EqualTo(expected));
        }

        [TestCase("1 < 2", true)]
        [TestCase("2 <= 2", true)]
        [TestCase("1 > 2", false)]
        [TestCase("2 >= 3", false)]
        [TestCase("1 < 1.5", true)]
        [TestCase("2 == 2.0", true)]
        [TestCase("2 != 2.0", false)]
        [TestCase("'ab' == 'ab'", true)]
        [TestCase("'ab' != 'ab'", false)]
        [TestCase("true == !false", true)]
        [TestCase("true != true", false)]
        [TestCase("!(1 > 2)", true)]
        [TestCase("false || 1 < 2 && 2 < 3", true)]
        [TestCase("false || true && false", false)]
        [TestCase("(true ? 'a' : 'b') == 'a'", true)]
        [TestCase("false ? true : 1 == 1", true)]
        public void EvaluatesConditions(string condition, bool expected)
        {
            Assert.That(Evaluate(condition, new Blackboard()), Is.EqualTo(expected));
        }

        // Switch の case の値は、比べる相手の型で読む
        [TestCase("i", "3", true)]
        [TestCase("i", "-3", false)]
        [TestCase("f", "0.5", true)]
        [TestCase("f", "1", false)]
        [TestCase("b", "true", true)]
        [TestCase("s", "x", true)]
        [TestCase("s", "3", false)]
        public void ComparesWithCaseValues(string variable, string caseValue, bool expected)
        {
            var blackboard = new Blackboard();
            blackboard.Set("i", 3);
            blackboard.Set("f", 0.5f);
            blackboard.Set("b", true);
            blackboard.Set("s", "x");
            var location = new Location("t.xml", 1, 1);
            var condition = new ScriptBinaryExpression(location, ScriptBinaryOperator.Equal, new ScriptVariableExpression(location, variable), new ScriptCaseLiteralExpression(location, caseValue));

            var fixture = new Fixture(new List<ScriptExpression> { condition }, new List<List<ScriptStatement>>(), Key<int>("i"), Key<float>("f"), Key<bool>("b"), Key<string>("s"));
            Assert.That(fixture.Instantiate(blackboard).Evaluate(), Is.EqualTo(expected));
        }

        [Test]
        public void ReadsAndWritesSlotsOfEachType()
        {
            var blackboard = new Blackboard();
            blackboard.Set("i", 3);
            blackboard.Set("l", 4L);
            blackboard.Set("f", 0.5f);
            blackboard.Set("d", 0.25);
            blackboard.Set("b", true);
            blackboard.Set("s", "x");
            Run(
                "i += l; l *= i; f := f + d; d -= f; b := !b; s := b ? 'yes' : s",
                blackboard,
                Key<int>("i"), Key<long>("l"), Key<float>("f"), Key<double>("d"), Key<bool>("b"), Key<string>("s"));

            Assert.That(blackboard.Get<int>("i"), Is.EqualTo(7));
            Assert.That(blackboard.Get<long>("l"), Is.EqualTo(28L));
            Assert.That(blackboard.Get<float>("f"), Is.EqualTo(0.75f));
            Assert.That(blackboard.Get<double>("d"), Is.EqualTo(-0.5));
            Assert.That(blackboard.Get<bool>("b"), Is.False);
            Assert.That(blackboard.Get<string>("s"), Is.EqualTo("x"));
        }

        [Test]
        public void ConvertsToTheSlotType()
        {
            var blackboard = Run(
                "i := 2147483647 + 1; j := 7; j /= 2; f := 1; g := 0.1; h := 3; h *= 0.5",
                Key<int>("i"), Key<int>("j"), Key<float>("f"), Key<float>("g"), Key<float>("h"));

            Assert.That(blackboard.Get<int>("i"), Is.EqualTo(int.MinValue));
            Assert.That(blackboard.Get<int>("j"), Is.EqualTo(3));
            Assert.That(blackboard.Get<float>("f"), Is.EqualTo(1f));
            Assert.That(blackboard.Get<float>("g"), Is.EqualTo(0.1f));
            Assert.That(blackboard.Get<float>("h"), Is.EqualTo(1.5f));
        }

        [Test]
        public void ComparesSlotsAcrossNumericTypes()
        {
            var blackboard = new Blackboard();
            blackboard.Set("i", 2);
            blackboard.Set("f", 2.5f);
            var declared = new[] { Key<int>("i"), Key<float>("f") };

            Assert.That(Evaluate("i < f && f > i && i * 2 > f", blackboard, declared), Is.True);
            Assert.That(Evaluate("i == f", blackboard, declared), Is.False);
        }

        [Test]
        public void RunsStatementsInOrder()
        {
            var blackboard = Run("a := 1; b := a + 1; a := 5; a *= b");
            Assert.That(blackboard.Get<long>("a"), Is.EqualTo(10L));
            Assert.That(blackboard.Get<long>("b"), Is.EqualTo(2L));
        }

        [Test]
        public void BumpsTheVersionOnlyWhenTheValueChanges()
        {
            var blackboard = new Blackboard();
            var instance = new Fixture(new string[0], new[] { "x := n; s := t" }, Key<int>("n"), Key<int>("x"), Key<string>("s"), Key<string>("t")).Instantiate(blackboard);
            var x = blackboard.Allocate(new SlotLayout(new[] { Key<int>("x") }))[0];
            var s = blackboard.Allocate(new SlotLayout(new[] { Key<string>("s") }))[0];
            blackboard.Set("n", 1);
            blackboard.Set("t", "a");

            instance.Execute();
            var xVersion = x.Version;
            var sVersion = s.Version;
            instance.Execute();
            Assert.That(x.Version, Is.EqualTo(xVersion));
            Assert.That(s.Version, Is.EqualTo(sVersion));

            blackboard.Set("n", 2);
            blackboard.Set("t", "b");
            instance.Execute();
            Assert.That(x.Version, Is.Not.EqualTo(xVersion));
            Assert.That(s.Version, Is.Not.EqualTo(sVersion));
        }

        [Test]
        public void InstancesReadTheirOwnSlots()
        {
            var fixture = new Fixture(new[] { "hp > 0" }, new[] { "hp -= 1" }, Key<int>("hp"));
            var first = new Blackboard();
            var second = new Blackboard();
            first.Set("hp", 1);
            second.Set("hp", 5);
            var firstInstance = fixture.Instantiate(first);
            var secondInstance = fixture.Instantiate(second);

            firstInstance.Execute();
            Assert.That(firstInstance.Evaluate(), Is.False);
            Assert.That(secondInstance.Evaluate(), Is.True);
            Assert.That(second.Get<int>("hp"), Is.EqualTo(5));
        }

        [Test]
        public void CallsScriptFunctionsWithShortCircuit()
        {
            var blackboard = new Blackboard();
            blackboard.Set("n", 0L);
            var fixture = new Fixture(
                new[] { "IsPositive(x: n) || IsPositive(x: 3)", "IsPositive(x: n) && IsPositive(x: 3)" },
                new[] { "a := IsPositive(x: n); b := !IsPositive(x: -3) && IsPositive(x: 7)" },
                Key<long>("n"));
            var instance = fixture.Instantiate(blackboard);
            var functions = fixture.Functions;

            Assert.That(instance.Evaluate(0), Is.True);
            Assert.That(instance.Evaluate(1), Is.False);
            Assert.That(functions.Select(function => function.Evaluations), Is.EqualTo(new[] { 1, 1, 1, 0, 0, 0, 0 }));

            instance.Execute();
            Assert.That(blackboard.Get<bool>("a"), Is.False);
            Assert.That(blackboard.Get<bool>("b"), Is.True);

            blackboard.Set("n", 5L);
            Assert.That(instance.Evaluate(0), Is.True);
            Assert.That(functions[1].Evaluations, Is.EqualTo(1), "the right side is skipped when the left is true");
            Assert.That(functions.All(function => function.GetContext() == instance.Context), Is.True);
        }
    }
}
