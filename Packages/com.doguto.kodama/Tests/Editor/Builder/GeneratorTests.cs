using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class GeneratorTests
    {
        static readonly PortSchema[] successPorts = new PortSchema[0];
        static readonly PortSchema[] failurePorts = new PortSchema[0];
        static readonly PortSchema[] actionPorts = new PortSchema[0];
        static readonly PortSchema[] inverterPorts = new PortSchema[0];
        static readonly PortSchema[] fallbackPorts = new PortSchema[0];

        // Source Generator が作るものと同じ形を手で書く
        sealed class Copy : SyncActionNode
        {
            internal static readonly PortSchema[] KodamaPorts =
            {
                PortSchema.In<int>("in"),
                PortSchema.In<int>("add", 100),
                PortSchema.Out<int>("out"),
            };

            In<int> input;
            In<int> add;
            Out<int> output;

            protected override void Bind(in PortBinder portBinder, InjectTable injectTable)
            {
                input = portBinder.In<int>(0);
                add = portBinder.In<int>(1);
                output = portBinder.Out<int>(2);
            }

            public override NodeResult Tick()
            {
                output.Set(input.Value + add.Value);
                return NodeResult.Success;
            }
        }

        // ポートを持つデコレータ. 子が終わったら count に書く
        sealed class Count : DecoratorNode
        {
            internal static readonly PortSchema[] KodamaPorts = { PortSchema.Out<int>("count") };

            Out<int> count;
            int current;

            protected override void Bind(in PortBinder portBinder, InjectTable injectTable) => count = portBinder.Out<int>(0);

            public override NodeResult Tick() => EnterChild();

            public override NodeResult Next(Status child)
            {
                count.Set(++current);
                return (NodeResult)child;
            }
        }

        sealed class IsNear : ScriptFunction
        {
            internal static readonly PortSchema[] KodamaPorts = { PortSchema.In<int>("x"), PortSchema.In<int>("limit", 10) };

            In<int> x;
            In<int> limit;
            Squad squad;

            protected override void Bind(in PortBinder portBinder, InjectTable injectTable)
            {
                x = portBinder.In<int>(0);
                limit = portBinder.In<int>(1);
                squad = injectTable.Require<Squad>("IsNear", "squad");
            }

            public override bool Evaluate()
            {
                squad.Orders++;
                return Context.Now >= 0 && x.Value < limit.Value;
            }
        }

        sealed class Squad
        {
            public int Orders;
        }

        sealed class Order : SyncActionNode
        {
            internal static readonly PortSchema[] KodamaPorts = new PortSchema[0];

            Squad squad;

            protected override void Bind(in PortBinder portBinder, InjectTable injectTable) => squad = injectTable.Require<Squad>("Order", "squad");

            public override NodeResult Tick()
            {
                squad.Orders++;
                return NodeResult.Success;
            }
        }

        // Instantiate で作られた順
        static readonly List<ScriptedAction> actions = new List<ScriptedAction>();

        [OneTimeSetUp]
        public void AddComponents()
        {
            ComponentRegistry.Add("Generator.Success", ComponentCategory.SyncAction, successPorts, () => new Quick());
            ComponentRegistry.Add("Generator.Failure", ComponentCategory.SyncAction, failurePorts, () => new Fail());
            ComponentRegistry.Add("Generator.Inverter", ComponentCategory.Decorator, inverterPorts, () => new TestInverter());
            ComponentRegistry.Add("Generator.Fallback", ComponentCategory.Control, fallbackPorts, () => new TestFallback());
            ComponentRegistry.Add("Generator.Copy", ComponentCategory.SyncAction, Copy.KodamaPorts, () => new Copy());
            ComponentRegistry.Add("Generator.Count", ComponentCategory.Decorator, Count.KodamaPorts, () => new Count());
            ComponentRegistry.Add("Generator.Order", ComponentCategory.SyncAction, Order.KodamaPorts, () => new Order());
            ComponentRegistry.Add("GeneratorIsNear", ComponentCategory.ScriptFunction, IsNear.KodamaPorts, () => new IsNear());
            ComponentRegistry.Add("Generator.Action", ComponentCategory.Action, actionPorts, () =>
            {
                var action = new ScriptedAction { Behavior = () => Status.Running };
                actions.Add(action);
                return action;
            });
        }

        [SetUp]
        public void ClearActions() => actions.Clear();

        static TreeTemplate Generate(string trees) =>
            Generator.Generate(new Analyzer(true).Analyze(new[] { XmlParser.Parse("<Kodama>" + trees + "</Kodama>", "t.xml") }, "M"));

        static TreeTemplate GenerateBody(string body) =>
            Generate("<Tree id='M'>" + body.Replace("<S/>", "<Generator.Success/>").Replace("<F/>", "<Generator.Failure/>").Replace("<A/>", "<Generator.Action/>") + "</Tree>");

        [TestCase("<S/>", Status.Success)]
        [TestCase("<Sequence><S/><F/></Sequence>", Status.Failure)]
        [TestCase("<Sequence><S/><S/></Sequence>", Status.Success)]
        [TestCase("<SequenceWithMemory><S/><F/></SequenceWithMemory>", Status.Failure)]
        [TestCase("<Fallback><F/><S/></Fallback>", Status.Success)]
        [TestCase("<Parallel success_count='1'><A/><S/></Parallel>", Status.Success)]
        [TestCase("<Parallel success_count='1' failure_count='2'><F/><A/></Parallel>", Status.Running)]
        [TestCase("<ParallelAll><S/><F/></ParallelAll>", Status.Failure)]
        [TestCase("<ParallelAll max_failures='2'><S/><F/></ParallelAll>", Status.Success)]
        [TestCase("<Inverter><S/></Inverter>", Status.Failure)]
        [TestCase("<ForceSuccess><F/></ForceSuccess>", Status.Success)]
        [TestCase("<ForceFailure><S/></ForceFailure>", Status.Failure)]
        [TestCase("<KeepRunningUntilFailure><S/></KeepRunningUntilFailure>", Status.Running)]
        [TestCase("<Repeat cycles='2'><S/></Repeat>", Status.Success)]
        [TestCase("<Retry attempts='2'><F/></Retry>", Status.Failure)]
        [TestCase("<Timeout milliseconds='0'><S/></Timeout>", Status.Failure)]
        [TestCase("<Timeout milliseconds='60000'><S/></Timeout>", Status.Success)]
        [TestCase("<Delay milliseconds='60000'><S/></Delay>", Status.Running)]
        [TestCase("<Generator.Inverter><S/></Generator.Inverter>", Status.Failure)]
        [TestCase("<Generator.Fallback><F/><S/></Generator.Fallback>", Status.Success)]
        [TestCase("<AlwaysSuccess/>", Status.Success)]
        [TestCase("<AlwaysFailure/>", Status.Failure)]
        [TestCase("<Sleep milliseconds='0'/>", Status.Success)]
        [TestCase("<Sleep milliseconds='60000'/>", Status.Running)]
        [TestCase("<Wait milliseconds='0'/>", Status.Success)]
        [TestCase("<Wait milliseconds='60000'/>", Status.Running)]
        [TestCase("<If if='false'><F/></If>", Status.Success)]
        [TestCase("<If if='false' else='Failure'><S/></If>", Status.Failure)]
        [TestCase("<If if='true' else='Failure'><S/></If>", Status.Success)]
        [TestCase("<While if='false'><S/></While>", Status.Failure)]
        [TestCase("<While if='false' else='Success'><F/></While>", Status.Success)]
        [TestCase("<While if='true' loop_count='2'><S/></While>", Status.Success)]
        [TestCase("<IfElse if='true'><S/><F/></IfElse>", Status.Success)]
        [TestCase("<IfElse if='false'><S/><F/></IfElse>", Status.Failure)]
        [TestCase("<Script code='x := 1'/>", Status.Success)]
        public void GeneratesEveryKindOfNode(string body, Status expected)
        {
            Assert.That(GenerateBody(body).Instantiate(new Blackboard(), new InjectTable()).Tick(), Is.EqualTo(expected));
        }

        // 子の番号は、間に孫が入っても正しい. ノードは前順に作る
        [Test]
        public void ConnectsNestedChildren()
        {
            var tree = GenerateBody("<Sequence><Repeat cycles='1'><Inverter><A/></Inverter></Repeat><Fallback><F/><A/></Fallback><A/></Sequence>").Instantiate(new Blackboard(), new InjectTable());

            Assert.That(actions.Count, Is.EqualTo(3));
            tree.Tick();
            Assert.That(actions.Select(action => action.Ticks), Is.EqualTo(new[] { 1, 0, 0 }));

            actions[0].Behavior = () => Status.Failure;
            tree.Tick();
            tree.Tick();
            Assert.That(actions.Select(action => action.Ticks), Is.EqualTo(new[] { 2, 1, 0 }));

            actions[1].Behavior = () => Status.Success;
            actions[2].Behavior = () => Status.Success;
            tree.Tick();
            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(actions.Select(action => action.Ticks), Is.EqualTo(new[] { 2, 2, 1 }));
        }

        [Test]
        public void GeneratesSubTreesInPlace()
        {
            var tree = Generate("<Tree id='M'><Sequence><SubTree id='P'/><SubTree id='P'/></Sequence></Tree><Tree id='P'><Inverter><Generator.Failure/></Inverter></Tree>").Instantiate(new Blackboard(), new InjectTable());

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
        }

        // 同じ Template から作った個体は、ノードも進み具合も共有しない. Parallel が持つ strand も個体ごと
        [Test]
        public void InstancesAreIndependent()
        {
            var template = GenerateBody("<Parallel><A/><Sequence><S/><A/></Sequence></Parallel>");
            var first = template.Instantiate(new Blackboard(), new InjectTable());
            var second = template.Instantiate(new Blackboard(), new InjectTable());

            Assert.That(actions.Count, Is.EqualTo(4));
            first.Tick();
            Assert.That(actions.Select(action => action.Ticks), Is.EqualTo(new[] { 1, 1, 0, 0 }));

            second.Tick();
            first.Halt();
            Assert.That(actions.Select(action => action.Halts), Is.EqualTo(new[] { 1, 1, 0, 0 }));
            Assert.That(first.IsRunning, Is.False);
            Assert.That(second.Tick(), Is.EqualTo(Status.Running));
            Assert.That(actions.Select(action => action.Ticks), Is.EqualTo(new[] { 1, 1, 2, 2 }));
        }

        // キー・リテラル・既定値
        [Test]
        public void BindsPorts()
        {
            var template = GenerateBody("<Sequence><Generator.Copy in='{a}' add='-3' out='{b}'/><Generator.Count count='{n}'><Generator.Copy in='{b}' out='{c}'/></Generator.Count></Sequence>");
            var blackboard = new Blackboard();
            blackboard.Set("a", 10);

            Assert.That(template.Instantiate(blackboard, new InjectTable()).Tick(), Is.EqualTo(Status.Success));

            Assert.That(blackboard.Get<int>("b"), Is.EqualTo(7));
            Assert.That(blackboard.Get<int>("c"), Is.EqualTo(107));
            Assert.That(blackboard.Get<int>("n"), Is.EqualTo(1));
        }

        [Test]
        public void BlackboardsAreIndependent()
        {
            var template = GenerateBody("<Generator.Copy in='{a}' add='1' out='{a}'/>");
            var first = new Blackboard();
            var second = new Blackboard();
            var tree = template.Instantiate(first, new InjectTable());
            template.Instantiate(second, new InjectTable());

            tree.Tick();

            Assert.That(first.Get<int>("a"), Is.EqualTo(1));
            Assert.That(second.Get<int>("a"), Is.EqualTo(0));
        }

        // SubTree の引数・非公開のキー・根のキー
        [Test]
        public void BindsSubTreeKeys()
        {
            var template = Generate(
                "<Tree id='M'><SubTree id='P' x='5' y='{result}' z='{@root}'/></Tree>"
                + "<Tree id='P'><Variable name='local' type='int' initial_value='20'/><Sequence>"
                + "<Generator.Copy in='{x}' add='{local}' out='{y}'/><Generator.Copy in='{y}' add='0' out='{z}'/></Sequence></Tree>");
            var blackboard = new Blackboard();

            template.Instantiate(blackboard, new InjectTable()).Tick();

            Assert.That(blackboard.Get<int>("result"), Is.EqualTo(25));
            Assert.That(blackboard.Get<int>("root"), Is.EqualTo(25));
        }

        // ポートで型が決まればその型、決まらなければスクリプトの値の型
        [Test]
        public void SetsInitialValues()
        {
            var template = GenerateBody(
                "<Variable name='a' type='int' initial_value='10'/><Variable name='i' type='int' initial_value='3000000000'/>"
                + "<Variable name='f' type='float' initial_value='1.5'/><Variable name='t' type='bool' initial_value='true'/>"
                + "<Variable name='s' type='string' initial_value='idle'/><Variable name='none' type='int'/>"
                + "<Generator.Copy in='{a}' out='{b}'/>");
            var blackboard = new Blackboard();

            template.Instantiate(blackboard, new InjectTable());

            Assert.That(blackboard.Get<int>("a"), Is.EqualTo(10));
            Assert.That(blackboard.Get<long>("i"), Is.EqualTo(3000000000));
            Assert.That(blackboard.Get<double>("f"), Is.EqualTo(1.5));
            Assert.That(blackboard.Get<bool>("t"), Is.True);
            Assert.That(blackboard.Get<string>("s"), Is.EqualTo("idle"));
            Assert.That(blackboard.Get<long>("none"), Is.EqualTo(0));
        }

        [Test]
        public void KeepsValuesAlreadyOnTheBlackboard()
        {
            var template = GenerateBody("<Variable name='a' type='int' initial_value='10'/><Generator.Copy in='{a}' add='1' out='{a}'/>");
            var blackboard = new Blackboard();
            blackboard.Set("a", 0);

            template.Instantiate(blackboard, new InjectTable()).Tick();
            template.Instantiate(blackboard, new InjectTable());

            Assert.That(blackboard.Get<int>("a"), Is.EqualTo(1));
        }

        [Test]
        public void ReportsInitialValuesOutOfRange()
        {
            var error = Assert.Throws<KodamaBuildException>(
                () => GenerateBody("<Variable name='a' type='int' initial_value='3000000000'/><Generator.Copy in='{a}' out='{b}'/>"));

            Assert.That(error.Message, Is.EqualTo("t.xml:1:22: <Variable a> initial_value: cannot read '3000000000' as System.Int32"));
        }

        [Test]
        public void ReportsBlackboardKeysOfAnotherType()
        {
            var template = GenerateBody("<Generator.Copy in='{a}' out='{b}'/>");
            var blackboard = new Blackboard();
            blackboard.Set("a", 1f);

            var error = Assert.Throws<KodamaBuildException>(() => template.Instantiate(blackboard, new InjectTable()));

            Assert.That(error.Message, Is.EqualTo("blackboard key 'a' is System.Single but the tree uses it as System.Int32"));
        }

        [Test]
        public void InjectsPerInstance()
        {
            var template = GenerateBody("<Generator.Order/>");
            var first = new Squad();
            var second = new Squad();
            var tree = template.Instantiate(new Blackboard(), new InjectTable().Add(first));
            template.Instantiate(new Blackboard(), new InjectTable().Add(second));

            tree.Tick();

            Assert.That(first.Orders, Is.EqualTo(1));
            Assert.That(second.Orders, Is.EqualTo(0));
            Assert.Throws<KodamaBuildException>(() => template.Instantiate(new Blackboard(), new InjectTable()));
        }

        // 前の Script の代入を、あとの条件と Script が見る
        [Test]
        public void RunsScriptsAndConditions()
        {
            var template = GenerateBody(
                "<Sequence><Script code='n := 2; x := n / 4.0'/>"
                + "<IfElse if='n == 1'><Script code='r := 10'/><Script code='r := 20'/></IfElse>"
                + "<If if='r == 20 &amp;&amp; x &lt; 1'><Script code='s := \"done\"'/></If>"
                + "<If if='r == 10'><Script code='s := \"wrong\"'/></If></Sequence>");
            var blackboard = new Blackboard();

            Assert.That(template.Instantiate(blackboard, new InjectTable()).Tick(), Is.EqualTo(Status.Success));

            Assert.That(blackboard.Get<double>("x"), Is.EqualTo(0.5));
            Assert.That(blackboard.Get<long>("r"), Is.EqualTo(20));
            Assert.That(blackboard.Get<string>("s"), Is.EqualTo("done"));
        }

        [TestCase("idle", 1)]
        [TestCase("attack", 2)]
        [TestCase("other", 3)]
        public void SwitchEntersTheMatchingCase(string mode, long expected)
        {
            var template = GenerateBody(
                "<Variable name='mode' type='string'/><Switch2 variable='{mode}' case_1='idle' case_2='attack'>"
                + "<Script code='r := 1'/><Script code='r := 2'/><Script code='r := 3'/></Switch2>");
            var blackboard = new Blackboard();
            blackboard.Set("mode", mode);

            template.Instantiate(blackboard, new InjectTable()).Tick();

            Assert.That(blackboard.Get<long>("r"), Is.EqualTo(expected));
        }

        // 別の分岐の Script の代入を、次の tick の While が見る
        [Test]
        public void WhileHaltsTheChildWhenAnotherBranchChangesTheKey()
        {
            var tree = GenerateBody(
                "<Variable name='stop' type='bool' initial_value='false'/>"
                + "<Parallel><While if='!stop'><A/></While><Sequence><A/><Script code='stop := true'/></Sequence></Parallel>").Instantiate(new Blackboard(), new InjectTable());
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));

            actions[1].Behavior = () => Status.Success;
            Assert.That(tree.Tick(), Is.EqualTo(Status.Running));
            Assert.That(tree.Tick(), Is.EqualTo(Status.Failure));
            Assert.That(actions[0].Halts, Is.EqualTo(1));
        }

        // ポートとスクリプトが同じキーを使うと、ポートの型のスロットを読み書きする
        [Test]
        public void ScriptsUseTheSlotTypeOfThePort()
        {
            var template = GenerateBody("<Sequence><Script code='a := 3'/><Generator.Copy in='{a}' add='1' out='{b}'/><Script code='b *= 2'/></Sequence>");
            var blackboard = new Blackboard();

            template.Instantiate(blackboard, new InjectTable()).Tick();

            Assert.That(blackboard.Get<int>("a"), Is.EqualTo(3));
            Assert.That(blackboard.Get<int>("b"), Is.EqualTo(8));
        }

        // 引数のキーは付け替え、リテラルは定数になる
        [Test]
        public void ScriptsUseSubTreeArguments()
        {
            var template = Generate(
                "<Tree id='M'><Variable name='count' type='int' initial_value='0'/>"
                + "<Sequence><SubTree id='P' c='{count}' step='2'/><SubTree id='P' c='{count}' step='3'/></Sequence></Tree>"
                + "<Tree id='P'><Variable name='c' type='int'/><Variable name='step' type='int'/>"
                + "<If if='c &gt;= 0' else='Failure'><Script code='tmp := c; c += step'/></If></Tree>");
            var blackboard = new Blackboard();

            Assert.That(template.Instantiate(blackboard, new InjectTable()).Tick(), Is.EqualTo(Status.Success));

            Assert.That(blackboard.Get<long>("count"), Is.EqualTo(5));
            Assert.That(blackboard.Get<long>("P#2/tmp"), Is.EqualTo(2));
        }

        // 引数・既定値・[KodamaInject]・Context
        [TestCase("GeneratorIsNear(x: a)", 9, Status.Success)]
        [TestCase("GeneratorIsNear(x: a)", 10, Status.Failure)]
        [TestCase("GeneratorIsNear(x: a, limit: 5)", 9, Status.Failure)]
        [TestCase("!GeneratorIsNear(x: a) || a == 9", 9, Status.Success)]
        public void CallsScriptFunctions(string condition, int a, Status expected)
        {
            var template = GenerateBody("<If if='" + condition + "' else='Failure'><S/></If>");
            var blackboard = new Blackboard();
            blackboard.Set("a", a);
            var squad = new Squad();

            Assert.That(template.Instantiate(blackboard, new InjectTable().Add(squad)).Tick(), Is.EqualTo(expected));
            Assert.That(squad.Orders, Is.EqualTo(1));
        }
    }
}
