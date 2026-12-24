using System.Linq;
using NUnit.Framework;

namespace Kodama.Tests
{
    public class AnalyzerTests
    {
        static readonly PortSchema[] noPorts = new PortSchema[0];
        static readonly PortSchema[] copyPorts = { PortSchema.In<string>("in"), PortSchema.Out<string>("out") };
        static readonly PortSchema[] isPositivePorts = { PortSchema.In<int>("x") };
        static readonly PortSchema[] nearPorts = { PortSchema.In<float>("range", 2f), PortSchema.In<AnalyzerTests>("owner", null) };
        static readonly PortSchema[] movePorts = { PortSchema.In<float>("speed", 1f), PortSchema.In<AnalyzerTests>("owner", null), PortSchema.Out<bool>("arrived") };

        [OneTimeSetUp]
        public void AddComponents()
        {
            ComponentRegistry.Add("Test.Work", ComponentCategory.Action, noPorts, () => null);
            ComponentRegistry.Add("Test.Copy", ComponentCategory.SyncAction, copyPorts, () => null);
            ComponentRegistry.Add("TestIsPositive", ComponentCategory.ScriptFunction, isPositivePorts, () => null);
            ComponentRegistry.Add("Test.Guard", ComponentCategory.Decorator, noPorts, () => null);
            ComponentRegistry.Add("Test.Pair", ComponentCategory.Control, noPorts, () => null);
            ComponentRegistry.Add("TestWork", ComponentCategory.Action, noPorts, () => null);
            ComponentRegistry.Add("TestNear", ComponentCategory.ScriptFunction, nearPorts, () => null);
            ComponentRegistry.Add("Test.Move", ComponentCategory.Action, movePorts, () => null);
        }

        // 木を S 式で書く
        internal static string Dump(IrNode node)
        {
            switch (node)
            {
                case IrAction action: return action.Type + Dump(action.Ports);
                case IrScript script: return "(Script " + string.Join(" ", script.Statements.Select(statement => statement.Variable)) + ")";
                case IrConstant constant: return constant.Status.ToString();
                case IrDecorator decorator: return "(" + decorator.Kind + " " + Dump(decorator.Child) + ")";
                case IrRepeat repeat: return "(Repeat " + repeat.Limit + " " + Dump(repeat.Child) + ")";
                case IrRetry retry: return "(Retry " + retry.Limit + " " + Dump(retry.Child) + ")";
                case IrTimeout timeout: return "(Timeout " + timeout.Milliseconds + " " + Dump(timeout.Child) + ")";
                case IrDelay delay: return "(Delay " + delay.Milliseconds + " " + Dump(delay.Child) + ")";
                case IrIf @if: return "(If " + ScriptParserTests.Dump(@if.Condition) + " else=" + @if.Otherwise + " " + Dump(@if.Child) + ")";
                case IrWhile @while:
                    return "(While " + ScriptParserTests.Dump(@while.Condition) + " else=" + @while.Otherwise + " loop=" + @while.LoopCount + " " + Dump(@while.Child) + ")";
                case IrCustomDecorator decorator: return "(" + decorator.Type + Dump(decorator.Ports) + " " + Dump(decorator.Child) + ")";
                case IrControl control: return "(" + control.Kind + " " + Dump(control.Children) + ")";
                case IrParallel parallel: return "(Parallel " + parallel.SuccessThreshold + "/" + parallel.FailureThreshold + " " + Dump(parallel.Children) + ")";
                case IrParallelAll parallel: return "(ParallelAll " + parallel.FailureThreshold + " " + Dump(parallel.Children) + ")";
                case IrIfElse ifElse: return "(IfElse " + ScriptParserTests.Dump(ifElse.Condition) + " " + Dump(ifElse.WhenTrue) + " " + Dump(ifElse.WhenFalse) + ")";
                case IrSwitch @switch:
                    return "(Switch [" + string.Join(", ", @switch.Cases.Select(ScriptParserTests.Dump)) + "] " + Dump(@switch.Children) + ")";
                case IrCustomControl control: return "(" + control.Type + Dump(control.Ports) + " " + Dump(control.Children) + ")";
                default: throw new System.ArgumentException(node.GetType().Name);
            }
        }

        static string Dump(IrNode[] nodes) => string.Join(" ", nodes.Select(Dump));

        static string Dump(IrPort[] ports) =>
            ports.Length == 0 ? "" : "(" + string.Join(", ", ports.Select(port => port.Name + ": " + (port.IsKey ? "{" + port.Text + "}" : "'" + port.Text + "'"))) + ")";

        static IrTree Analyze(string xml, string entry = "A", bool strict = true) =>
            new Analyzer(strict).Analyze(new[] { XmlParser.Parse(xml, "t.xml") }, entry);

        static string DumpTree(string body, bool strict = true) => Dump(Analyze("<Kodama><Tree id='A'>" + body + "</Tree></Kodama>", "A", strict).Root);

        // 型（ポートで決まらなければ script）と書き込みの有無
        static string[] DumpKeys(IrTree tree) =>
            tree.Keys.OrderBy(pair => pair.Key)
                .Select(pair => pair.Key + ":" + (pair.Value.Type?.ValueType.ToString() ?? "?") + (pair.Value.Exact || pair.Value.Type == null ? "" : " script") + (pair.Value.Written ? " written" : "") + "@" + pair.Value.Location)
                .ToArray();

        static string ErrorOf(string xml) =>
            Assert.Throws<KodamaBuildException>(() => new Analyzer(true).Check(new[] { XmlParser.Parse(xml, "t.xml") })).Message;

        static string ErrorOfBody(string body) => ErrorOf("<Kodama><Tree id='A'>" + body + "</Tree></Kodama>");

        [Test]
        public void BuildsBuiltinNodes()
        {
            var tree = Analyze(@"<Kodama><Tree id='A'>
  <While if='TestIsPositive(x: v) &amp;&amp; v &lt; 3' else='Success'>
    <Sequence>
      <Timeout milliseconds='3000'><Repeat cycles='-1'><Test.Work/></Repeat></Timeout>
      <Fallback><Retry attempts='2'><Test.Work/></Retry><Delay milliseconds='10'><Test.Work/></Delay></Fallback>
      <SequenceWithMemory><Inverter><Test.Work/></Inverter><ForceSuccess><Test.Work/></ForceSuccess></SequenceWithMemory>
      <If if='done' else='Failure'><ForceFailure><KeepRunningUntilFailure><Test.Work/></KeepRunningUntilFailure></ForceFailure></If>
      <IfElse if='!done'><Script code='n := 1; done := true'/><Test.Copy in='a' out='{o}'/></IfElse>
    </Sequence>
  </While></Tree></Kodama>");

            Assert.That(Dump(tree.Root), Is.EqualTo(
                "(While (&& TestIsPositive(x: v) (< v int:3)) else=Success loop=-1 (Sequence " +
                "(Timeout 3000 (Repeat -1 Test.Work)) " +
                "(Fallback (Retry 2 Test.Work) (Delay 10 Test.Work)) " +
                "(SequenceWithMemory (Inverter Test.Work) (ForceSuccess Test.Work)) " +
                "(If done else=Failure (ForceFailure (KeepRunningUntilFailure Test.Work))) " +
                "(IfElse (! done) (Script n done) Test.Copy(in: 'a', out: {o}))))"));

            var @while = (IrWhile)tree.Root;
            Assert.That(@while.Location.ToString(), Is.EqualTo("t.xml:2:3"));
            Assert.That(((ScriptBinaryExpression)@while.Condition).Left.Location.ToString(), Is.EqualTo("t.xml:2:14"));
        }

        [TestCase("<If if='true'><Test.Work/></If>", "(If true else=Success Test.Work)")]
        [TestCase("<If if='true' else='FAILURE'><Test.Work/></If>", "(If true else=Failure Test.Work)")]
        [TestCase("<While if='true'><Test.Work/></While>", "(While true else=Failure loop=-1 Test.Work)")]
        [TestCase("<While if='true' else='SUCCESS' loop_count='3'><Test.Work/></While>", "(While true else=Success loop=3 Test.Work)")]
        [TestCase("<Repeat num_cycles='2'><Test.Work/></Repeat>", "(Repeat 2 Test.Work)")]
        [TestCase("<RetryUntilSuccessful num_attempts='4'><Test.Work/></RetryUntilSuccessful>", "(Retry 4 Test.Work)")]
        [TestCase("<Timeout msec='5'><Test.Work/></Timeout>", "(Timeout 5 Test.Work)")]
        [TestCase("<Delay delay_msec='6'><Test.Work/></Delay>", "(Delay 6 Test.Work)")]
        public void ReadsDefaultsAndAlternativeAttributes(string body, string expected)
        {
            Assert.That(DumpTree(body), Is.EqualTo(expected));
        }

        // 成功・失敗のしきい値は子の数から確定する
        [TestCase("<Parallel><Test.Work/><Test.Work/><Test.Work/></Parallel>", "(Parallel 3/1 Test.Work Test.Work Test.Work)")]
        [TestCase("<Parallel success_count='-1' failure_count='1'><Test.Work/><Test.Work/><Test.Work/></Parallel>", "(Parallel 3/1 Test.Work Test.Work Test.Work)")]
        [TestCase("<Parallel success_count='2' failure_count='-1'><Test.Work/><Test.Work/><Test.Work/></Parallel>", "(Parallel 2/2 Test.Work Test.Work Test.Work)")]
        [TestCase("<Parallel success_count='-2'><Test.Work/><Test.Work/><Test.Work/></Parallel>", "(Parallel 2/1 Test.Work Test.Work Test.Work)")]
        [TestCase("<ParallelAll><Test.Work/><Test.Work/><Test.Work/></ParallelAll>", "(ParallelAll 1 Test.Work Test.Work Test.Work)")]
        [TestCase("<ParallelAll max_failures='-1'><Test.Work/><Test.Work/><Test.Work/></ParallelAll>", "(ParallelAll 3 Test.Work Test.Work Test.Work)")]
        public void ResolvesParallelThresholds(string body, string expected)
        {
            Assert.That(DumpTree(body), Is.EqualTo(expected));
        }

        [TestCase("<Parallel success_count='4'><Test.Work/><Test.Work/><Test.Work/></Parallel>", "<Parallel> thresholds must be between 1 and the number of children (3)")]
        [TestCase("<Parallel failure_count='-4'><Test.Work/><Test.Work/><Test.Work/></Parallel>", "<Parallel> thresholds must be between 1 and the number of children (3)")]
        [TestCase("<ParallelAll max_failures='4'><Test.Work/><Test.Work/><Test.Work/></ParallelAll>", "<ParallelAll> thresholds must be between 1 and the number of children (3)")]
        public void ReportsThresholdsOutOfRange(string body, string expected)
        {
            Assert.That(ErrorOfBody(body), Is.EqualTo("t.xml:1:22: " + expected));
        }

        // case は比べる相手の型で読む. {key} は変数
        [Test]
        public void BuildsSwitchCases()
        {
            Assert.That(
                DumpTree("<Variable name='state' type='string'/><Variable name='next' type='string'/><Switch2 variable='{state}' case_1='idle' case_2='{next}'><Test.Work/><Test.Work/><Test.Work/></Switch2>"),
                Is.EqualTo("(Switch [(== state case:'idle'), (== state next)] Test.Work Test.Work Test.Work)"));
            Assert.That(
                DumpTree("<Switch variable='3' case_1='3'><Test.Work/><Test.Work/></Switch>"),
                Is.EqualTo("(Switch [(== int:3 case:'3')] Test.Work Test.Work)"));
        }

        [TestCase("<Switch case_1='a'><Test.Work/><Test.Work/></Switch>", "<Switch> requires 'variable'")]
        [TestCase("<Switch variable='{v}'><Test.Work/></Switch>", "<Switch> requires case_1")]
        [TestCase("<Switch variable='{v}' case_2='a'><Test.Work/></Switch>", "<Switch> has no attribute 'case_2'")]
        [TestCase("<Switch2 variable='{v}' case_1='a'><Test.Work/><Test.Work/></Switch2>", "<Switch2> requires case_1 .. case_2")]
        [TestCase("<Switch variable='{v}' case_1='a'><Test.Work/></Switch>", "<Switch> needs 2 children (one per case and a default)")]
        [TestCase("<Switch0 variable='{v}' case_1='a'><Test.Work/><Test.Work/></Switch0>", "unknown element <Switch0>")]
        [TestCase("<Switch variable='{@v}' case_1='a'><Test.Work/><Test.Work/></Switch>", "'@' can only be used in SubTree arguments")]
        public void ReportsSwitchErrors(string body, string expected)
        {
            Assert.That(ErrorOfBody(body), Is.EqualTo("t.xml:1:22: " + expected));
        }

        [Test]
        public void KeepsPortsOfRegisteredNodesAsWritten()
        {
            Assert.That(
                DumpTree("<Test.Pair><Test.Guard><Test.Copy in='a&lt;b' out='{o}'/></Test.Guard><Test.Work/></Test.Pair>"),
                Is.EqualTo("(Test.Pair (Test.Guard Test.Copy(in: 'a<b', out: {o})) Test.Work)"));
        }

        // 登録内容を知らない検査ツールは、未登録の種別を子の数で決める
        [Test]
        public void DecidesUnknownNodesByTheNumberOfChildrenWhenNotStrict()
        {
            Assert.That(
                DumpTree("<Nope a='{k}'><Deco><Test.Work/></Deco><Leaf b='1'/></Nope>", false),
                Is.EqualTo("(Nope(a: {k}) (Deco Test.Work) Leaf(b: '1'))"));
            Assert.That(ErrorOfBody("<Sequence><Nope/></Sequence>"), Is.EqualTo("t.xml:1:32: unknown node type 'Nope'"));
        }

        [Test]
        public void ReadsVariables()
        {
            var tree = Analyze(@"<Kodama><Tree id='A'>
  <Variable name='hp' type='int' initial_value='10'/>
  <Variable name='speed' type='float'/>
  <Variable name='alive' type='bool' initial_value='true'/>
  <Variable name='name' type='string' initial_value=''/>
  <Test.Work/></Tree></Kodama>");

            Assert.That(
                tree.Variables.Select(variable => variable.Name + ":" + variable.Type + "=" + (variable.InitialValue ?? "null") + "@" + variable.Location),
                Is.EqualTo(new[] { "hp:Integer=10@t.xml:2:3", "speed:Float=null@t.xml:3:3", "alive:Boolean=true@t.xml:4:3", "name:String=@t.xml:5:3" }));
        }

        [TestCase("<Variable type='int'/><Test.Work/>", "t.xml:1:22: <Variable> requires 'name'")]
        [TestCase("<Variable name='v'/><Test.Work/>", "t.xml:1:22: <Variable> requires 'type'")]
        [TestCase("<Variable name='v' type='double'/><Test.Work/>", "t.xml:1:22: <Variable> type must be int, float, bool or string")]
        [TestCase("<Variable name='v' type='int' value='1'/><Test.Work/>", "t.xml:1:22: <Variable> has no attribute 'value'")]
        [TestCase("<Variable name='@v' type='int'/><Test.Work/>", "t.xml:1:22: '@' can only be used in SubTree arguments")]
        [TestCase("<Variable name='v' type='int'><Test.Work/></Variable><Test.Work/>", "t.xml:1:22: <Variable> must not have children")]
        [TestCase("<Variable name='v' type='int'/><Variable name='v' type='bool'/><Test.Work/>", "t.xml:1:53: duplicate <Variable v>")]
        [TestCase("<Test.Work/><Variable name='v' type='int'/>", "t.xml:1:34: <Variable> must come before the node of <Tree id=\"A\">")]
        public void ReportsVariableErrors(string body, string expected)
        {
            Assert.That(ErrorOfBody(body), Is.EqualTo(expected));
        }

        [Test]
        public void SelectsTheEntryTree()
        {
            const string xml = "<Kodama><Tree id='A'><Test.Work/></Tree><Tree id='B'><Test.Copy in='1' out='{o}'/></Tree></Kodama>";
            Assert.That(Dump(Analyze(xml, "B").Root), Is.EqualTo("Test.Copy(in: '1', out: {o})"));
            Assert.That(Assert.Throws<KodamaBuildException>(() => Analyze(xml, "Z")).Message, Is.EqualTo("unknown tree 'Z'"));
            Assert.That(Assert.Throws<KodamaBuildException>(() => Analyze(xml, "")).Message, Is.EqualTo("the id of the entry tree is required"));
        }

        // 入口から呼ばれないツリーも検査する
        [Test]
        public void ChecksTreesOtherThanTheEntry()
        {
            Assert.That(
                Assert.Throws<KodamaBuildException>(() => Analyze("<Kodama><Tree id='A'><Test.Work/></Tree><Tree id='B'><Nope/></Tree></Kodama>")).Message,
                Is.EqualTo("t.xml:1:54: unknown node type 'Nope'"));
        }

        // ツリーの id はファイルをまたいで一意. エラーは要素のあるファイルを指す
        [Test]
        public void AnalyzesSeveralFiles()
        {
            var main = XmlParser.Parse("<Kodama><Tree id='Main'><Test.Work/></Tree></Kodama>", "main.xml");
            var move = XmlParser.Parse("<Kodama><Tree id='Move'><Test.Copy in='a' out='{o}'/></Tree></Kodama>", "move.xml");
            Assert.That(Dump(new Analyzer(true).Analyze(new[] { main, move }, "Move").Root), Is.EqualTo("Test.Copy(in: 'a', out: {o})"));

            var broken = XmlParser.Parse("<Kodama><Tree id='Move'><Nope/></Tree></Kodama>", "move.xml");
            Assert.That(
                Assert.Throws<KodamaBuildException>(() => new Analyzer(true).Analyze(new[] { main, broken }, "Main")).Message,
                Is.EqualTo("move.xml:1:25: unknown node type 'Nope'"));

            var duplicate = XmlParser.Parse("<Kodama><Tree id='Main'><Test.Work/></Tree></Kodama>", "move.xml");
            Assert.That(
                Assert.Throws<KodamaBuildException>(() => new Analyzer(true).Check(new[] { main, duplicate })).Message,
                Is.EqualTo("move.xml:1:9: duplicate tree 'Main', already defined in main.xml:1:9"));
        }

        [TestCase("<root/>", "t.xml:1:1: root element must be <Kodama>")]
        [TestCase("<Kodama main='A'><Tree id='A'><Test.Work/></Tree></Kodama>", "t.xml:1:1: <Kodama> has no attribute 'main'")]
        [TestCase("<Kodama></Kodama>", "t.xml:1:1: no <Tree> defined")]
        [TestCase("<Kodama><Variable name='v' type='int'/><Tree id='A'><Test.Work/></Tree></Kodama>", "t.xml:1:9: <Variable> must be inside <Tree>")]
        [TestCase("<Kodama><Test.Work/></Kodama>", "t.xml:1:9: expected <Tree>, got <Test.Work>")]
        [TestCase("<Kodama><Tree><Test.Work/></Tree></Kodama>", "t.xml:1:9: <Tree> requires 'id'")]
        [TestCase("<Kodama><Tree id='A' name='x'><Test.Work/></Tree></Kodama>", "t.xml:1:9: <Tree> has no attribute 'name'")]
        [TestCase("<Kodama><Tree id='A'><Test.Work/></Tree><Tree id='A'><Test.Work/></Tree></Kodama>", "t.xml:1:41: duplicate tree 'A', already defined in t.xml:1:9")]
        [TestCase("<Kodama><Tree id='A'><Test.Work/><Test.Work/></Tree></Kodama>", "t.xml:1:9: <Tree id=\"A\"> must have exactly one child node")]
        [TestCase("<Kodama><Tree id='A'></Tree></Kodama>", "t.xml:1:9: <Tree id=\"A\"> must have exactly one child node")]
        public void ReportsDocumentErrors(string xml, string expected)
        {
            Assert.That(ErrorOf(xml), Is.EqualTo(expected));
        }

        [TestCase("<Inverter/>", "<Inverter> must have exactly one child")]
        [TestCase("<Inverter><Test.Work/><Test.Work/></Inverter>", "<Inverter> must have exactly one child")]
        [TestCase("<Sequence/>", "<Sequence> must have at least one child")]
        [TestCase("<Sequence foo='1'><Test.Work/></Sequence>", "<Sequence> has no attribute 'foo'")]
        [TestCase("<Sequence name='x'><Test.Work/></Sequence>", "<Sequence> has no attribute 'name'")]
        [TestCase("<Inverter name='x'><Test.Work/></Inverter>", "<Inverter> has no attribute 'name'")]
        [TestCase("<Timeout><Test.Work/></Timeout>", "<Timeout> requires 'milliseconds'")]
        [TestCase("<Timeout milliseconds='1s'><Test.Work/></Timeout>", "<Timeout> milliseconds=\"1s\" is not an integer")]
        [TestCase("<Repeat cycles='1' foo='2'><Test.Work/></Repeat>", "<Repeat> has no attribute 'foo'")]
        [TestCase("<Parallel success_count='x'><Test.Work/></Parallel>", "<Parallel> success_count=\"x\" is not an integer")]
        [TestCase("<If if='true'><Test.Work/><Test.Work/></If>", "<If> must have exactly one child")]
        [TestCase("<While if='true'/>", "<While> must have exactly one child")]
        [TestCase("<While><Test.Work/></While>", "<While> requires 'if'")]
        [TestCase("<If if='true' else='Running'><Test.Work/></If>", "<If> else must be Success or Failure")]
        [TestCase("<If if='true' loop_count='2'><Test.Work/></If>", "<If> has no attribute 'loop_count'")]
        [TestCase("<While if='true' then='x'><Test.Work/></While>", "<While> has no attribute 'then'")]
        [TestCase("<While if='true' loop_count='0'><Test.Work/></While>", "<While> loop_count must be -1 (endless) or a positive integer")]
        [TestCase("<While if='true' loop_count='-2'><Test.Work/></While>", "<While> loop_count must be -1 (endless) or a positive integer")]
        [TestCase("<IfElse><Test.Work/><Test.Work/></IfElse>", "<IfElse> requires 'if'")]
        [TestCase("<IfElse if='true'><Test.Work/></IfElse>", "<IfElse> must have exactly two children (then and else)")]
        [TestCase("<IfElse if='true' else='Success'><Test.Work/><Test.Work/></IfElse>", "<IfElse> has no attribute 'else'")]
        [TestCase("<Script/>", "<Script> requires 'code'")]
        [TestCase("<Script code='a := 1' name='x'/>", "<Script> has no attribute 'name'")]
        [TestCase("<Script code='a := 1'><Test.Work/></Script>", "<Script> must not have children")]
        [TestCase("<Tree id='B'><Test.Work/></Tree>", "<Tree> is not allowed here")]
        [TestCase("<Test.Work><Test.Work/></Test.Work>", "'Test.Work' is an action and cannot have a child")]
        [TestCase("<Test.Copy in='a' out='{o}'><Test.Work/></Test.Copy>", "'Test.Copy' is an action and cannot have a child")]
        [TestCase("<Test.Guard/>", "'Test.Guard' is a decorator and needs exactly one child")]
        [TestCase("<Test.Guard><Test.Work/><Test.Work/></Test.Guard>", "<Test.Guard> (a custom decorator) must have exactly one child")]
        [TestCase("<Test.Pair/>", "'Test.Pair' is a control node and needs at least one child")]
        [TestCase("<TestIsPositive x='1'/>", "'TestIsPositive' is a script function: call it inside <If if=\"...\"> or <While if=\"...\">, e.g. if=\"TestIsPositive(...)\"")]
        [TestCase("<ReactiveSequence><Test.Work/></ReactiveSequence>", "<ReactiveSequence> was removed: guard the work with <While if=\"...\"> (script functions are called inside the expression)")]
        [TestCase("<ReactiveFallback><Test.Work/></ReactiveFallback>", "<ReactiveFallback> was removed: guard the work with <While if=\"...\"> (script functions are called inside the expression)")]
        [TestCase("<Condition if='true'/>", "<Condition> was removed: use <If if=\"...\" else=\"Failure\"> around the work instead")]
        [TestCase("<Precondition if='true'><Test.Work/></Precondition>", "<Precondition> was removed: use <If if=\"...\" else=\"Failure\">")]
        [TestCase("<Test.Copy in='{@x}' out='{o}'/>", "'@' can only be used in SubTree arguments")]
        public void ReportsNodeErrors(string body, string expected)
        {
            Assert.That(ErrorOfBody(body), Is.EqualTo("t.xml:1:22: " + expected));
        }

        // スクリプトの誤りは属性の中の位置で報告する
        [TestCase("<Script code='@x := 1'/>", "t.xml:1:36: '@' can only be used in SubTree arguments")]
        [TestCase("<Script code='x := @y + 1'/>", "t.xml:1:41: '@' can only be used in SubTree arguments")]
        [TestCase("<If if='@x &gt; 1'><Test.Work/></If>", "t.xml:1:30: '@' can only be used in SubTree arguments")]
        [TestCase("<If if='TestIsPositive(x: @x)'><Test.Work/></If>", "t.xml:1:45: '@' can only be used in SubTree arguments")]
        [TestCase("<If if='a == '><Test.Work/></If>", "t.xml:1:35: unexpected end of expression")]
        [TestCase("<Script code='x := 1 y := 2'/>", "t.xml:1:43: expected ';'")]
        public void ReportsScriptErrorsAtTheirPositions(string body, string expected)
        {
            Assert.That(ErrorOfBody(body), Is.EqualTo(expected));
        }

        // ポートは登録したスキーマで検査する. 既定値のあるポートは省ける
        [TestCase("<Test.Move arrived='{done}'/>", "Test.Move(arrived: {done})")]
        [TestCase("<Test.Move speed='2.5' owner='{me}' arrived='{done}'/>", "Test.Move(speed: '2.5', owner: {me}, arrived: {done})")]
        [TestCase("<Test.Move speed='{s}' arrived='{done}'/>", "Test.Move(speed: {s}, arrived: {done})")]
        public void AcceptsPortsOfTheSchema(string body, string expected)
        {
            Assert.That(DumpTree(body), Is.EqualTo(expected));
        }

        [TestCase("<Test.Move arrived='{done}' fast='1'/>", "<Test.Move> has no port 'fast'")]
        [TestCase("<Test.Move arrived='true'/>", "port 'arrived' of <Test.Move> is an output and needs a {key}")]
        [TestCase("<Test.Move speed='fast' arrived='{done}'/>", "port 'speed' of <Test.Move>: cannot read 'fast' as System.Single")]
        [TestCase("<Test.Move owner='me' arrived='{done}'/>", "port 'owner' of <Test.Move> is Kodama.Tests.AnalyzerTests, which cannot be written as a literal")]
        [TestCase("<Test.Move speed='1'/>", "<Test.Move> requires port 'arrived'")]
        [TestCase("<Test.Copy in='a'/>", "<Test.Copy> requires port 'out'")]
        [TestCase("<Test.Move arrived='{@done}'/>", "'@' can only be used in SubTree arguments")]
        public void ReportsPortErrors(string body, string expected)
        {
            Assert.That(ErrorOfBody(body), Is.EqualTo("t.xml:1:22: " + expected));
        }

        // 式の中の呼び出しも、引数をポートとして検査する
        [Test]
        public void AcceptsArgumentsOfScriptFunctions()
        {
            Assert.That(
                DumpTree("<If if='TestIsPositive(x: -2) &amp;&amp; TestNear(range: 0.5) &amp;&amp; TestNear(owner: me)'><Test.Work/></If>"),
                Is.EqualTo("(If (&& (&& TestIsPositive(x: '-2') TestNear(range: '0.5')) TestNear(owner: me)) else=Success Test.Work)"));
        }

        // 位置は呼び出しの名前か、引数のポート名
        [TestCase("<If if='Unknown(a: 1)'><Test.Work/></If>", "t.xml:1:30: unknown script function 'Unknown'")]
        [TestCase("<If if='TestIsPositive(x: 1) || Test()'><Test.Work/></If>", "t.xml:1:54: unknown script function 'Test'")]
        [TestCase("<If if='TestIsPositive()'><Test.Work/></If>", "t.xml:1:30: TestIsPositive requires argument 'x'")]
        [TestCase("<If if='TestIsPositive(x: 1, y: 2)'><Test.Work/></If>", "t.xml:1:51: TestIsPositive has no port 'y'")]
        [TestCase("<If if='TestIsPositive(x: 1, x: 2)'><Test.Work/></If>", "t.xml:1:51: argument 'x' is given twice")]
        [TestCase("<If if='TestIsPositive(x: 1.5)'><Test.Work/></If>", "t.xml:1:45: port 'x' of TestIsPositive: cannot read '1.5' as System.Int32")]
        [TestCase("<If if='TestIsPositive(x: \"a\")'><Test.Work/></If>", "t.xml:1:45: port 'x' of TestIsPositive: cannot read 'a' as System.Int32")]
        [TestCase("<If if='TestNear(owner: \"me\")'><Test.Work/></If>", "t.xml:1:39: port 'owner' of TestNear is Kodama.Tests.AnalyzerTests, which cannot be written as a literal")]
        [TestCase("<Script code='b := TestIsPositive(x: 1, x: 2)'/>", "t.xml:1:62: argument 'x' is given twice")]
        public void ReportsArgumentErrors(string body, string expected)
        {
            Assert.That(ErrorOfBody(body), Is.EqualTo(expected));
        }

        [Test]
        public void ReportsCallsOfNodesThatAreNotScriptFunctions()
        {
            Assert.That(
                ErrorOfBody("<Script code='b := TestWork()'/>"),
                Is.EqualTo("t.xml:1:41: 'TestWork' is not a script function (derive it from ScriptFunction)"));
        }

        // 登録内容を知らない検査ツールは、未登録の呼び出しを検査しない
        [Test]
        public void SkipsUnknownScriptFunctionsWhenNotStrict()
        {
            Assert.That(
                DumpTree("<While if='k &gt; 0 &amp;&amp; Unknown(a: k, b: 1)'><Test.Work/></While>", false),
                Is.EqualTo("(While (&& (> k int:0) Unknown(a: k, b: '1')) else=Failure loop=-1 Test.Work)"));
        }

        // ポートの型でキーの型が決まる. 位置は型を決めた最初のポート
        [Test]
        public void CollectsTypesOfKeysFromPorts()
        {
            var tree = Analyze("<Kodama><Tree id='A'><Sequence><Test.Move speed='{v}' arrived='{done}'/><If if='TestIsPositive(x: n) &amp;&amp; TestNear(range: v)'><Test.Move speed='{v}' arrived='{done}'/></If></Sequence></Tree></Kodama>");
            Assert.That(
                DumpKeys(tree),
                Is.EqualTo(new[] { "done:System.Boolean written@t.xml:1:32", "n:System.Int32@t.xml:1:96", "v:System.Single@t.xml:1:32" }));
        }

        [TestCase("<Test.Move speed='{k}' arrived='{a}'/><Test.Copy in='{k}' out='{o}'/>", "t.xml:1:70: 'k' is System.String here, but System.Single in t.xml:1:32")]
        [TestCase("<Test.Move arrived='{k}'/><If if='TestIsPositive(x: k)'><Test.Work/></If>", "t.xml:1:81: 'k' is System.Int32 here, but System.Boolean in t.xml:1:32")]
        [TestCase("<If if='TestNear(range: k) || TestIsPositive(x: k)'><Test.Work/></If>", "t.xml:1:77: 'k' is System.Int32 here, but System.Single in t.xml:1:49")]
        public void ReportsKeysUsedAsDifferentTypes(string nodes, string expected)
        {
            Assert.That(ErrorOfBody("<Sequence>" + nodes + "</Sequence>"), Is.EqualTo(expected));
        }

        // スクリプトだけが使うキーは、代入と <Variable> から型を推論し、スクリプトの値の型のスロットにする
        [Test]
        public void InfersTypesOfKeysOnlyScriptsUse()
        {
            var tree = Analyze(@"<Kodama><Tree id='A'>
  <Variable name='hp' type='int'/>
  <Variable name='range' type='float'/>
  <Sequence>
    <Script code='count := hp + 1; ratio := count * 0.5'/>
    <If if='TestNear(range: range) &amp;&amp; ratio &gt; 1'><Test.Move speed='{range}' arrived='{done}'/></If>
  </Sequence></Tree></Kodama>");

            Assert.That(
                DumpKeys(tree),
                Is.EqualTo(new[]
                {
                    "count:System.Int64 script written@t.xml:5:19", "done:System.Boolean written@t.xml:6:61", "hp:System.Int64 script@t.xml:2:3",
                    "range:System.Single@t.xml:6:22", "ratio:System.Double script written@t.xml:5:36",
                }));
        }

        [TestCase("<Test.Move owner='{o}' arrived='{a}'/><If if='o == o'><Test.Work/></If>", "t.xml:1:78: 'o' is Kodama.Tests.AnalyzerTests, which scripts cannot use")]
        [TestCase("<Variable name='k' type='int'/><Test.Copy in='{k}' out='{o}'/>", "t.xml:1:22: <Variable k> is declared int, but it is System.String in t.xml:1:53")]
        [TestCase("<If if='k &gt; 0'><Test.Work/></If>", "t.xml:1:40: nothing defines 'k' (declare it with <Variable> if it is set from outside the tree)")]
        [TestCase("<Test.Copy in='{k}' out='{o}'/><Script code='k := 1'/>", "t.xml:1:82: cannot assign int to 'k' (string)")]
        [TestCase("<Variable name='n' type='int'/><Switch variable='{n}' case_1='a'><Test.Work/><Test.Work/></Switch>", "t.xml:1:53: cannot read case 'a' as int")]
        public void ReportsTypeErrorsOfKeys(string nodes, string expected)
        {
            Assert.That(ErrorOfBody(nodes.StartsWith("<Variable") ? nodes : "<Sequence>" + nodes + "</Sequence>"), Is.EqualTo(expected));
        }

        // 検査ツールでは、型の決まらないキーを残す（未登録の種別のポートかもしれない）
        [Test]
        public void KeepsKeysWithoutTypesWhenNotStrict()
        {
            var tree = Analyze("<Kodama><Tree id='A'><If if='Unknown(a: k) &amp;&amp; k &gt; 0'><Unknown speed='{k}'/></If></Tree></Kodama>", "A", false);
            Assert.That(DumpKeys(tree), Is.EqualTo(new[] { "k:?@t.xml:1:38" }));
        }

        // 後のポートで型が決まれば、その型と位置にする. 書き込みはどこか 1 か所で書けば true
        [Test]
        public void LaterPortsDecideTypesOfKeys()
        {
            var tree = Analyze("<Kodama><Tree id='A'><Sequence><Unknown a='{k}'/><Test.Copy in='{k}' out='{o}'/><Script code='k := o'/></Sequence></Tree></Kodama>", "A", false);
            Assert.That(DumpKeys(tree), Is.EqualTo(new[] { "k:System.String written@t.xml:1:50", "o:System.String written@t.xml:1:50" }));
        }

        // SubTree は呼び出し先の展開済みの木を複製して埋め込む. キーは呼び出しごとの非公開キー、ノード名には「id/」を付ける
        [Test]
        public void ExpandsSubTrees()
        {
            var tree = Analyze(@"<Kodama>
  <Tree id='M'><Sequence><SubTree id='P'/><SubTree id='P'/></Sequence></Tree>
  <Tree id='P'><Sequence><Test.Copy in='a' out='{o}'/><If if='TestIsPositive(x: n)'><Script code='n := 1'/></If></Sequence></Tree>
</Kodama>", "M");

            Assert.That(
                Dump(tree.Root),
                Is.EqualTo(
                    "(Sequence (Sequence Test.Copy(in: 'a', out: {P#1/o}) (If TestIsPositive(x: P#1/n) else=Success (Script P#1/n)))"
                    + " (Sequence Test.Copy(in: 'a', out: {P#2/o}) (If TestIsPositive(x: P#2/n) else=Success (Script P#2/n))))"));

            var first = (IrControl)((IrControl)tree.Root).Children[0];
            Assert.That(first.Name, Is.EqualTo("P/Sequence"));
            Assert.That(first.Children[0].Name, Is.EqualTo("P/Test.Copy"));

            Assert.That(
                DumpKeys(tree),
                Is.EqualTo(new[]
                {
                    "P#1/n:System.Int32 written@t.xml:3:78", "P#1/o:System.String written@t.xml:3:26",
                    "P#2/n:System.Int32 written@t.xml:3:78", "P#2/o:System.String written@t.xml:3:26",
                }));
            Assert.That(tree.Signature, Is.Empty);
        }

        // 非公開キーの番号は <Tree> ごとに 1 から振る. 入れ子の SubTree は接頭辞を重ねる
        [Test]
        public void NumbersPrivateKeysPerTree()
        {
            const string xml = @"<Kodama>
  <Tree id='M'><Sequence><SubTree id='P'/><SubTree id='Q'/></Sequence></Tree>
  <Tree id='Q'><SubTree id='P'/></Tree>
  <Tree id='P'><Test.Copy in='a' out='{o}'/></Tree>
</Kodama>";
            Assert.That(Dump(Analyze(xml, "M").Root), Is.EqualTo("(Sequence Test.Copy(in: 'a', out: {P#1/o}) Test.Copy(in: 'a', out: {Q#1/P#1/o}))"));
            Assert.That(Dump(Analyze(xml, "Q").Root), Is.EqualTo("Test.Copy(in: 'a', out: {P#1/o})"));
            Assert.That(((IrControl)Analyze(xml, "M").Root).Children[1].Name, Is.EqualTo("Q/P/Test.Copy"));
        }

        // 呼び出し先の <Variable> は、非公開キーに名前を付け替えて初期値を引き継ぐ
        [Test]
        public void InlinesVariablesOfSubTrees()
        {
            var tree = Analyze(@"<Kodama>
  <Tree id='M'><Variable name='hp' type='int'/><Sequence><SubTree id='P'/><SubTree id='P'/></Sequence></Tree>
  <Tree id='P'><Variable name='a' type='int' initial_value='1'/><Script code='a += 1'/></Tree>
</Kodama>", "M");

            Assert.That(tree.Variables.Select(variable => variable.Name + "=" + variable.InitialValue), Is.EqualTo(new[] { "hp=", "P#1/a=1", "P#2/a=1" }));
            Assert.That(DumpKeys(tree), Is.EqualTo(new[] { "hp:System.Int64 script@t.xml:2:16", "P#1/a:System.Int64 script written@t.xml:3:16", "P#2/a:System.Int64 script written@t.xml:3:16" }));
        }

        // どの種類のノードも、キーだけを付け替えて複製する
        [Test]
        public void ExpandsEveryKindOfNode()
        {
            const string xml = @"<Kodama>
  <Tree id='M'><SubTree id='P'/></Tree>
  <Tree id='P'><Sequence>
    <While if='TestIsPositive(x: v) &amp;&amp; v &lt; 3' else='Success' loop_count='2'><Timeout milliseconds='30'><Repeat cycles='2'><Test.Work/></Repeat></Timeout></While>
    <Fallback><Retry attempts='2'><Test.Work/></Retry><Delay milliseconds='10'><Test.Work/></Delay></Fallback>
    <SequenceWithMemory><Inverter><Test.Work/></Inverter></SequenceWithMemory>
    <Parallel success_count='1' failure_count='1'><Test.Work/><Test.Work/></Parallel>
    <ParallelAll max_failures='1'><Test.Work/></ParallelAll>
    <IfElse if='done ? n &gt; 0 : false'><Script code='n := -v; done := !done'/><Test.Copy in='{s}' out='{t}'/></IfElse>
    <Switch2 variable='{s}' case_1='a' case_2='{t}'><Test.Guard><Test.Work/></Test.Guard><Test.Pair><Test.Work/></Test.Pair><Test.Work/></Switch2>
  </Sequence></Tree>
</Kodama>";
            var dump = Dump(Analyze(xml, "M").Root);
            StringAssert.Contains("(While (&& TestIsPositive(x: P#1/v) (< P#1/v int:3)) else=Success loop=2 (Timeout 30 (Repeat 2 Test.Work)))", dump);
            StringAssert.Contains("(Script P#1/n P#1/done) Test.Copy(in: {P#1/s}, out: {P#1/t}))", dump);
            StringAssert.Contains("(Switch [(== P#1/s case:'a'), (== P#1/s P#1/t)]", dump);
            Assert.That(dump.Replace("P#1/", ""), Is.EqualTo(Dump(Analyze(xml, "P").Root)));
        }

        // 引数に書いたキーは、呼び出し側のキーかリテラルに付け替える. 番号は呼び出し側の <Tree> ごとに振り、引数は呼び出しごとに別々に渡る
        [Test]
        public void PassesArgumentsToSubTrees()
        {
            const string xml = @"<Kodama>
  <Tree id='M'><Sequence><SubTree id='A' x='5'/><SubTree id='A' x='{n}'/></Sequence></Tree>
  <Tree id='A'><SubTree id='B' r='{x}'/></Tree>
  <Tree id='B'><Sequence><Test.Copy in='{r}' out='{o}'/><Script code='w := o'/></Sequence></Tree>
</Kodama>";
            var tree = Analyze(xml, "M");
            Assert.That(
                Dump(tree.Root),
                Is.EqualTo(
                    "(Sequence (Sequence Test.Copy(in: '5', out: {A#1/B#1/o}) (Script A#1/B#1/w))"
                    + " (Sequence Test.Copy(in: {n}, out: {A#2/B#1/o}) (Script A#2/B#1/w)))"));
            Assert.That(
                DumpKeys(tree),
                Is.EqualTo(new[]
                {
                    "A#1/B#1/o:System.String written@t.xml:4:26", "A#1/B#1/w:System.String script written@t.xml:4:71",
                    "A#2/B#1/o:System.String written@t.xml:4:26", "A#2/B#1/w:System.String script written@t.xml:4:71",
                    "n:System.String@t.xml:2:49",
                }));
            Assert.That(tree.Signature.Keys, Is.EqualTo(new[] { "n" }));
            Assert.That(Analyze(xml, "A").Signature.Keys, Is.EqualTo(new[] { "x" }));
        }

        // リテラルの引数は、入れ子の SubTree の先のスクリプトでも呼び出し先のキーの型で読む. 引数につながった <Variable> は引き継がない
        [Test]
        public void ReadsLiteralArgumentsAsTypesOfKeys()
        {
            var tree = Analyze(@"<Kodama>
  <Tree id='M'><SubTree id='A' x='2'/></Tree>
  <Tree id='A'><SubTree id='B' v='{x}'/></Tree>
  <Tree id='B'><Variable name='v' type='float' initial_value='1'/><If if='v &gt; 1'><Script code='w := v / 4'/></If></Tree>
</Kodama>", "M");
            Assert.That(Dump(tree.Root), Is.EqualTo("(If (> float:2 int:1) else=Success (Script A#1/B#1/w))"));
            Assert.That(DumpKeys(tree), Is.EqualTo(new[] { "A#1/B#1/w:System.Double script written@t.xml:4:99" }));
            Assert.That(tree.Variables, Is.Empty);
        }

        // {key} の引数では、呼び出し先のキーの型と書き込みが呼び出し側のキーに伝わる
        [Test]
        public void ConnectsKeysOfSubTrees()
        {
            var tree = Analyze(@"<Kodama>
  <Tree id='M'><Variable name='hp' type='int'/><SubTree id='P' a='{hp}' b='{s}'/></Tree>
  <Tree id='P'><Variable name='a' type='int' initial_value='1'/><Sequence><Script code='a += 1'/><Test.Copy in='{b}' out='{o}'/></Sequence></Tree>
</Kodama>", "M");
            Assert.That(Dump(tree.Root), Is.EqualTo("(Sequence (Script hp) Test.Copy(in: {s}, out: {P#1/o}))"));
            Assert.That(tree.Variables.Select(variable => variable.Name), Is.EqualTo(new[] { "hp" }));
            Assert.That(
                DumpKeys(tree),
                Is.EqualTo(new[] { "hp:System.Int64 script written@t.xml:2:16", "P#1/o:System.String written@t.xml:3:98", "s:System.String@t.xml:2:48" }));
        }

        // 呼び出し先でスクリプトの型だけが決まったキーは、スクリプトの型の合うポートにもつなげる. 型はポートで決まる
        [TestCase("<SubTree id='P' v='{k}'/><If if='TestIsPositive(x: k)'><Test.Work/></If>")]
        [TestCase("<If if='TestIsPositive(x: k)'><Test.Work/></If><SubTree id='P' v='{k}'/>")]
        public void PortsDecideTypesOfKeysConnectedToScripts(string nodes)
        {
            var tree = Analyze("<Kodama><Tree id='M'><Sequence>" + nodes + "</Sequence></Tree><Tree id='P'><Variable name='v' type='int'/><Script code='v += 1'/></Tree></Kodama>", "M");
            var key = tree.Keys["k"];
            Assert.That(key.Type.ValueType, Is.EqualTo(typeof(int)));
            Assert.That(key.Exact, Is.True);
            Assert.That(key.Written, Is.True);
        }

        // _autoremap は、引数に書かなかったキーを同じ名前のキーにつなぐ. _ で始まるキーはつながない
        [Test]
        public void AutoremapsKeysExceptPrivateOnes()
        {
            var tree = Analyze(@"<Kodama>
  <Tree id='M'><SubTree id='P' _autoremap='true' i='{j}'/></Tree>
  <Tree id='P'><Sequence><Test.Copy in='{i}' out='{o}'/><Test.Copy in='a' out='{_t}'/></Sequence></Tree>
</Kodama>", "M");
            Assert.That(Dump(tree.Root), Is.EqualTo("(Sequence Test.Copy(in: {j}, out: {o}) Test.Copy(in: 'a', out: {P#1/_t}))"));
            Assert.That(tree.Signature.Keys.OrderBy(key => key), Is.EqualTo(new[] { "j", "o" }));
        }

        // {@key} の引数は、入れ子の途中のツリーを飛ばして入口のツリーのキーにつなぐ
        [Test]
        public void ConnectsRootKeysToTheEntryTree()
        {
            const string xml = @"<Kodama>
  <Tree id='M'><Variable name='y' type='string' initial_value='z'/><SubTree id='C'/></Tree>
  <Tree id='C'><Sequence><Test.Copy in='a' out='{y}'/><SubTree id='R'/></Sequence></Tree>
  <Tree id='R'><SubTree id='W' r='{@y}'/></Tree>
  <Tree id='W'><Test.Copy in='b' out='{r}'/></Tree>
</Kodama>";
            var tree = Analyze(xml, "M");
            Assert.That(Dump(tree.Root), Is.EqualTo("(Sequence Test.Copy(in: 'a', out: {C#1/y}) Test.Copy(in: 'b', out: {y}))"));
            Assert.That(tree.Variables.Select(variable => variable.Name), Is.EqualTo(new[] { "y" }));
            Assert.That(tree.Keys.Keys, Is.EquivalentTo(new[] { "y", "C#1/y" }));
            Assert.That(tree.Keys["y"].Exact, Is.True);
            Assert.That(tree.Keys["y"].Written, Is.True);

            // C が入口なら、C の y が根のキーになる
            Assert.That(Dump(Analyze(xml, "C").Root), Is.EqualTo("(Sequence Test.Copy(in: 'a', out: {y}) Test.Copy(in: 'b', out: {y}))"));
        }

        // スクリプトだけが使う根のキーの型は、入口のツリーのポートで決まる
        [Test]
        public void PortsOfTheEntryTreeDecideTypesOfRootKeys()
        {
            var tree = Analyze(@"<Kodama>
  <Tree id='M'><Sequence><SubTree id='P' v='{@k}'/><If if='TestIsPositive(x: k)'><Test.Work/></If></Sequence></Tree>
  <Tree id='P'><Script code='v := 1'/></Tree>
</Kodama>", "M");
            Assert.That(DumpKeys(tree), Is.EqualTo(new[] { "k:System.Int32 written@t.xml:2:75" }));
        }

        // 根のキーと入口のツリーのキーの型は、入口を決めたときに比べる
        [Test]
        public void RootKeysMustMatchKeysOfTheEntryTree()
        {
            const string xml = "<Kodama><Tree id='M'><Sequence><SubTree id='P' o='{@r}'/><Test.Copy in='a' out='{r}'/></Sequence></Tree>"
                + "<Tree id='P'><If if='TestIsPositive(x: o)'><Test.Work/></If></Tree></Kodama>";
            var exception = Assert.Throws<KodamaBuildException>(() => Analyze(xml, "M"));
            Assert.That(exception.Message, Is.EqualTo("t.xml:1:32: 'r' is System.Int32 here, but System.String in t.xml:1:58"));
        }

        [TestCase(
            "<Tree id='M'><Sequence><SubTree id='P' o='{@r}'/><SubTree id='Q'/></Sequence></Tree><Tree id='P'><If if='TestIsPositive(x: o)'><Test.Work/></If></Tree>"
            + "<Tree id='Q'><SubTree id='W' w='{@r}'/></Tree><Tree id='W'><Test.Copy in='a' out='{w}'/></Tree>",
            "'@r' is System.String here, but System.Int32 in t.xml:1:32")]
        [TestCase("<Tree id='M'><SubTree id='P' nope='{x}'/></Tree><Tree id='P'><Test.Copy in='a' out='{o}'/></Tree>", "t.xml:1:22: tree 'P' has no key 'nope'")]
        [TestCase("<Tree id='M'><SubTree id='P' _autoremap='yes'/></Tree><Tree id='P'><Test.Work/></Tree>", "t.xml:1:22: _autoremap must be true or false")]
        [TestCase(
            "<Tree id='W'><SubTree id='M' shared='1'/></Tree><Tree id='M'><SubTree id='P' a='{shared}'/></Tree><Tree id='P'><Script code='a := 1'/></Tree>",
            "t.xml:1:22: cannot pass the literal '1' to key 'shared' of tree 'M', which the tree writes")]
        [TestCase(
            "<Tree id='M'><SubTree id='P' k='a'/></Tree><Tree id='P'><If if='TestIsPositive(x: k)'><Test.Work/></If></Tree>",
            "t.xml:1:22: key 'k' of tree 'P': cannot read 'a' as System.Int32")]
        [TestCase(
            "<Tree id='M'><SubTree id='P' o='a'/></Tree><Tree id='P'><If if='TestNear(owner: o)'><Test.Work/></If></Tree>",
            "t.xml:1:22: key 'o' of tree 'P' is Kodama.Tests.AnalyzerTests, which cannot be written as a literal")]
        [TestCase(
            "<Tree id='M'><Sequence><SubTree id='P' x='{k}'/><If if='TestIsPositive(x: k)'><Test.Work/></If></Sequence></Tree><Tree id='P'><Test.Copy in='{x}' out='{o}'/></Tree>",
            "'k' is System.Int32 here, but System.String in t.xml:1:32")]
        [TestCase(
            "<Tree id='M'><Sequence><SubTree id='P' v='{k}'/><If if='TestIsPositive(x: k)'><Test.Work/></If></Sequence></Tree>"
            + "<Tree id='P'><Variable name='v' type='float'/><Script code='v += 1'/></Tree>",
            "'k' is System.Int32 here, but float in t.xml:1:32")]
        [TestCase(
            "<Tree id='M'><Variable name='k' type='int'/><SubTree id='P' v='{k}'/></Tree><Tree id='P'><Variable name='v' type='float'/><Script code='v += 1'/></Tree>",
            "t.xml:1:22: <Variable k> is declared int, but it is float in t.xml:1:53")]
        public void ReportsErrorsOfSubTreeArguments(string trees, string expected)
        {
            StringAssert.Contains(expected, ErrorOf("<Kodama>" + trees + "</Kodama>"));
        }

        [TestCase("<Tree id='A'><SubTree id='B'/></Tree>", "t.xml:1:22: unknown tree 'B'")]
        [TestCase("<Tree id='A'><SubTree id='B'/></Tree><Tree id='B'><SubTree id='A'/></Tree>", "t.xml:1:59: recursive SubTree 'A'")]
        [TestCase("<Tree id='A'><SubTree id='A'/></Tree>", "t.xml:1:22: recursive SubTree 'A'")]
        [TestCase("<Tree id='A'><SubTree/></Tree>", "t.xml:1:22: <SubTree> requires 'id'")]
        [TestCase("<Tree id='A'><SubTree id='B'><Test.Work/></SubTree></Tree><Tree id='B'><Test.Work/></Tree>", "t.xml:1:22: <SubTree> must not have children")]
        public void ReportsErrorsOfSubTrees(string trees, string expected)
        {
            Assert.That(ErrorOf("<Kodama>" + trees + "</Kodama>"), Is.EqualTo(expected));
        }

        // 初期値はスクリプトの型（long・double・bool・string）で読む
        [TestCase("int", "-9223372036854775808")]
        [TestCase("float", "1e-3")]
        [TestCase("bool", "false")]
        [TestCase("string", "anything")]
        public void AcceptsInitialValues(string type, string value)
        {
            var tree = Analyze($"<Kodama><Tree id='A'><Variable name='v' type='{type}' initial_value='{value}'/><Test.Work/></Tree></Kodama>");
            Assert.That(tree.Variables[0].InitialValue, Is.EqualTo(value));
        }

        [TestCase("int", "1.5")]
        [TestCase("int", "9223372036854775808")]
        [TestCase("int", " 1")]
        [TestCase("float", "fast")]
        [TestCase("bool", "1")]
        [TestCase("bool", "True")]
        public void ReportsInitialValuesOfAnotherType(string type, string value)
        {
            Assert.That(
                ErrorOfBody($"<Variable name='v' type='{type}' initial_value='{value}'/><Test.Work/>"),
                Is.EqualTo($"t.xml:1:22: <Variable v> initial_value: cannot read '{value}' as {type}"));
        }
    }
}
