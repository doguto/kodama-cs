using NUnit.Framework;

namespace Kodama.Tests
{
    // 書き換えた後の形を確かめる. 動作が変わらないことは FuzzTests で確かめる
    public class OptimizerTests
    {
        [OneTimeSetUp]
        public void AddComponents()
        {
            // すぐ終わる葉はまとめられるので、ほかの最適化は Action で確かめる
            ComponentRegistry.Add("Optimizer.A", ComponentCategory.Action, new PortSchema[0], () => null);
            ComponentRegistry.Add("Optimizer.B", ComponentCategory.Action, new PortSchema[0], () => null);
            ComponentRegistry.Add("Optimizer.C", ComponentCategory.Action, new PortSchema[0], () => null);
            ComponentRegistry.Add("Optimizer.Sync", ComponentCategory.SyncAction, new PortSchema[0], () => null);
            ComponentRegistry.Add("Optimizer.Decorator", ComponentCategory.Decorator, new PortSchema[0], () => null);
            ComponentRegistry.Add("Optimizer.Control", ComponentCategory.Control, new PortSchema[0], () => null);
        }

        static string Optimize(string body)
        {
            var document = XmlParser.Parse("<Kodama><Tree id='A'>" + body + "</Tree></Kodama>", "t.xml");
            var tree = new Analyzer(true).Analyze(new[] { document }, "A");
            Optimizer.Optimize(tree);
            return AnalyzerTests.Dump(tree.Root);
        }

        [TestCase("<Sequence><Optimizer.A/></Sequence>")]
        [TestCase("<SequenceWithMemory><Optimizer.A/></SequenceWithMemory>")]
        [TestCase("<Fallback><Optimizer.A/></Fallback>")]
        [TestCase("<Parallel><Optimizer.A/></Parallel>")]
        [TestCase("<ParallelAll><Optimizer.A/></ParallelAll>")]
        [TestCase("<Sequence><Fallback><Parallel><Optimizer.A/></Parallel></Fallback></Sequence>")]
        public void RemovesControlsWithASingleChild(string body)
        {
            Assert.That(Optimize(body), Is.EqualTo("Optimizer.A"));
        }

        [Test]
        public void KeepsControlsWithMoreChildren()
        {
            Assert.That(Optimize("<Sequence><Optimizer.A/><Optimizer.B/></Sequence>"), Is.EqualTo("(Sequence Optimizer.A Optimizer.B)"));
        }

        [TestCase("<Repeat cycles='1'><Optimizer.A/></Repeat>")]
        [TestCase("<Retry attempts='1'><Optimizer.A/></Retry>")]
        [TestCase("<Delay milliseconds='0'><Optimizer.A/></Delay>")]
        [TestCase("<Repeat cycles='1'><Delay milliseconds='0'><Optimizer.A/></Delay></Repeat>")]
        public void RemovesDecoratorsThatReturnTheChildResult(string body)
        {
            Assert.That(Optimize(body), Is.EqualTo("Optimizer.A"));
        }

        [TestCase("<Repeat cycles='-1'><Optimizer.A/></Repeat>", "(Repeat -1 Optimizer.A)")]
        [TestCase("<Retry attempts='-1'><Optimizer.A/></Retry>", "(Retry -1 Optimizer.A)")]
        [TestCase("<Delay milliseconds='1'><Optimizer.A/></Delay>", "(Delay 1 Optimizer.A)")]
        public void KeepsDecoratorsThatRepeatOrWait(string body, string expected)
        {
            Assert.That(Optimize(body), Is.EqualTo(expected));
        }

        [TestCase("Sequence")]
        [TestCase("SequenceWithMemory")]
        [TestCase("Fallback")]
        public void FlattensNestedControlsOfTheSameKind(string kind)
        {
            var nested = $"<{kind}><Optimizer.B/><{kind}><Optimizer.A/><Optimizer.B/></{kind}></{kind}>";
            Assert.That(Optimize($"<{kind}><Optimizer.A/>{nested}<Optimizer.A/></{kind}>"),
                Is.EqualTo($"({kind} Optimizer.A Optimizer.B Optimizer.A Optimizer.B Optimizer.A)"));
        }

        // 失敗した後の入り直し方が違うので、Sequence と SequenceWithMemory も混ぜない
        [TestCase("Sequence", "Fallback")]
        [TestCase("Sequence", "SequenceWithMemory")]
        [TestCase("SequenceWithMemory", "Sequence")]
        [TestCase("Parallel", "Parallel")]
        public void KeepsOtherNestedControls(string kind, string nestedKind)
        {
            var optimized = Optimize($"<{kind}><Optimizer.A/><{nestedKind}><Optimizer.A/><Optimizer.B/></{nestedKind}></{kind}>");
            Assert.That(optimized, Does.Contain($"Optimizer.A ({nestedKind} "));
        }

        // 間のデコレータが外れると、入れ子になる
        [Test]
        public void FlattensAfterRemovingDecorators()
        {
            var nested = "<Repeat cycles='1'><Sequence><Optimizer.A/><Optimizer.B/></Sequence></Repeat>";
            Assert.That(Optimize("<Sequence><Optimizer.A/>" + nested + "</Sequence>"), Is.EqualTo("(Sequence Optimizer.A Optimizer.A Optimizer.B)"));
        }

        [TestCase("<AlwaysSuccess/>", "Success")]
        [TestCase("<AlwaysFailure/>", "Failure")]
        // 次へ進む定数は消える
        [TestCase("<Sequence><A/><AlwaysSuccess/><B/></Sequence>", "(Sequence A B)")]
        [TestCase("<SequenceWithMemory><A/><AlwaysSuccess/><B/></SequenceWithMemory>", "(SequenceWithMemory A B)")]
        [TestCase("<Fallback><A/><AlwaysFailure/><B/></Fallback>", "(Fallback A B)")]
        // そこで終わる定数は残り、後ろが消える
        [TestCase("<Sequence><A/><AlwaysFailure/><B/></Sequence>", "(Sequence A Failure)")]
        [TestCase("<Sequence><AlwaysFailure/><A/></Sequence>", "Failure")]
        [TestCase("<SequenceWithMemory><A/><AlwaysFailure/><B/></SequenceWithMemory>", "(SequenceWithMemory A Failure)")]
        [TestCase("<Fallback><A/><AlwaysSuccess/><B/></Fallback>", "(Fallback A Success)")]
        // 子が残らなければ、そのノードも定数になる
        [TestCase("<Sequence><AlwaysSuccess/><AlwaysSuccess/></Sequence>", "Success")]
        [TestCase("<Fallback><AlwaysFailure/><AlwaysFailure/></Fallback>", "Failure")]
        [TestCase("<Sequence><A/><Fallback><AlwaysFailure/><AlwaysSuccess/></Fallback><B/></Sequence>", "(Sequence A B)")]
        // 子が 1 つ残れば、その子になる
        [TestCase("<Sequence><AlwaysSuccess/><A/></Sequence>", "A")]
        [TestCase("<Parallel><AlwaysSuccess/><A/></Parallel>", "(Parallel 2/1 Success A)")]
        public void RemovesConstantChildren(string body, string expected)
        {
            var optimized = Optimize(body.Replace("<A/>", "<Optimizer.A/>").Replace("<B/>", "<Optimizer.B/>"));
            Assert.That(optimized.Replace("Optimizer.", ""), Is.EqualTo(expected));
        }

        [TestCase("<Timeout milliseconds='0'><A/></Timeout>", "Failure")]
        [TestCase("<Timeout milliseconds='1'><A/></Timeout>", "(Timeout 1 A)")]
        [TestCase("<Inverter><AlwaysSuccess/></Inverter>", "Failure")]
        [TestCase("<Inverter><AlwaysFailure/></Inverter>", "Success")]
        [TestCase("<ForceSuccess><AlwaysFailure/></ForceSuccess>", "Success")]
        [TestCase("<ForceFailure><AlwaysSuccess/></ForceFailure>", "Failure")]
        [TestCase("<Inverter><Inverter><A/></Inverter></Inverter>", "A")]
        [TestCase("<Inverter><Inverter><Inverter><A/></Inverter></Inverter></Inverter>", "(Inverter A)")]
        [TestCase("<Inverter><ForceSuccess><A/></ForceSuccess></Inverter>", "(ForceFailure A)")]
        [TestCase("<Inverter><ForceFailure><A/></ForceFailure></Inverter>", "(ForceSuccess A)")]
        [TestCase("<ForceSuccess><Inverter><A/></Inverter></ForceSuccess>", "(ForceSuccess A)")]
        [TestCase("<ForceFailure><ForceSuccess><A/></ForceSuccess></ForceFailure>", "(ForceFailure A)")]
        // KeepRunningUntilFailure は Success を Running にするので、まとめない
        [TestCase("<Inverter><KeepRunningUntilFailure><A/></KeepRunningUntilFailure></Inverter>", "(Inverter (KeepRunningUntilFailure A))")]
        [TestCase("<KeepRunningUntilFailure><Inverter><A/></Inverter></KeepRunningUntilFailure>", "(KeepRunningUntilFailure (Inverter A))")]
        [TestCase("<KeepRunningUntilFailure><AlwaysSuccess/></KeepRunningUntilFailure>", "(KeepRunningUntilFailure Success)")]
        public void SimplifiesDecorators(string body, string expected)
        {
            var optimized = Optimize(body.Replace("<A/>", "<Optimizer.A/>"));
            Assert.That(optimized.Replace("Optimizer.", ""), Is.EqualTo(expected));
        }

        [TestCase("<If if='true'><A/></If>", "A")]
        [TestCase("<If if='false' else='Success'><A/></If>", "Success")]
        [TestCase("<If if='false' else='Failure'><A/></If>", "Failure")]
        [TestCase("<While if='true'><A/></While>", "(Repeat -1 A)")]
        [TestCase("<While if='true' loop_count='3'><A/></While>", "(Repeat 3 A)")]
        [TestCase("<While if='true' loop_count='1'><A/></While>", "A")]
        [TestCase("<While if='false' else='Success'><A/></While>", "Success")]
        [TestCase("<While if='false' else='Failure'><A/></While>", "Failure")]
        [TestCase("<IfElse if='true'><A/><B/></IfElse>", "A")]
        [TestCase("<IfElse if='false'><A/><B/></IfElse>", "B")]
        public void RemovesLiteralConditions(string body, string expected)
        {
            var optimized = Optimize(body.Replace("<A/>", "<Optimizer.A/>").Replace("<B/>", "<Optimizer.B/>"));
            Assert.That(optimized.Replace("Optimizer.", ""), Is.EqualTo(expected));
        }

        [TestCase("true", "Optimizer.A")]
        [TestCase("false", "Failure")]
        public void RemovesConditionsOnLiteralSubTreeArguments(string argument, string expected)
        {
            var document = XmlParser.Parse(
                "<Kodama><Tree id='A'><SubTree id='B' enabled='" + argument + "'/></Tree>"
                + "<Tree id='B'><Variable name='enabled' type='bool'/><If if='enabled' else='Failure'><Optimizer.A/></If></Tree></Kodama>", "t.xml");
            var tree = new Analyzer(true).Analyze(new[] { document }, "A");
            Optimizer.Optimize(tree);
            Assert.That(AnalyzerTests.Dump(tree.Root), Is.EqualTo(expected));
        }

        [TestCase("c && true", "c")]
        [TestCase("true && c", "c")]
        [TestCase("c || false", "c")]
        [TestCase("false || c", "c")]
        [TestCase("c && (1 < 2) && !false", "c")]
        [TestCase("!!c", "c")]
        [TestCase("!!!c", "(! c)")]
        [TestCase("x > 1 + 2 * 3", "(> x int:7)")]
        [TestCase("x == 7 / 2", "(== x int:3)")]
        [TestCase("x == 7 / 0", "(== x int:0)")]
        [TestCase("x == 7 % 0", "(== x int:0)")]
        [TestCase("x == -9223372036854775807 - 2", "(== x int:9223372036854775807)")]
        [TestCase("x == -(2 + 3)", "(== x int:-5)")]
        [TestCase("f == 1 + 0.5", "(== f float:1.5)")]
        [TestCase("f == (true ? 1 : 2.5) / 2", "(== f float:0.5)")]
        [TestCase("x == (1 > 2 ? 3 : 4)", "(== x int:4)")]
        [TestCase("s == (1 > 2 ? 'a' : 'b')", "(== s 'b')")]
        // 変数のあるところは残す
        [TestCase("x + 1 * 2 > 0", "(> (+ x int:2) int:0)")]
        [TestCase("x == (c ? 1 : 2)", "(== x (? c int:1 int:2))")]
        [TestCase("f == (true ? x : 0.5)", "(== f (? true x float:0.5))")]
        public void FoldsConditions(string condition, string expected)
        {
            var variables = "<Variable name='c' type='bool'/><Variable name='x' type='int'/><Variable name='f' type='float'/><Variable name='s' type='string'/>";
            var escaped = condition.Replace("&", "&amp;").Replace("<", "&lt;").Replace("'", "&apos;");
            Assert.That(Optimize($"{variables}<If if='{escaped}'><Optimizer.A/></If>"), Is.EqualTo($"(If {expected} else=Success Optimizer.A)"));
        }

        [TestCase("1 > 2", "Failure")]
        [TestCase("'a' == 'a'", "Optimizer.A")]
        [TestCase("c && false", "Failure")]
        [TestCase("false && c", "Failure")]
        [TestCase("c || true", "Optimizer.A")]
        public void RemovesConditionsThatFoldToLiterals(string condition, string expected)
        {
            var escaped = condition.Replace("&", "&amp;").Replace("'", "&apos;");
            Assert.That(Optimize($"<Variable name='c' type='bool'/><If if='{escaped}' else='Failure'><Optimizer.A/></If>"), Is.EqualTo(expected));
        }

        [Test]
        public void FoldsConditionsOfOtherNodes()
        {
            var variable = "<Variable name='c' type='bool'/>";
            Assert.That(Optimize(variable + "<While if='!!c'><Optimizer.A/></While>"), Is.EqualTo("(While c else=Failure loop=-1 Optimizer.A)"));
            Assert.That(Optimize(variable + "<IfElse if='!!c'><Optimizer.A/><Optimizer.B/></IfElse>"), Is.EqualTo("(IfElse c Optimizer.A Optimizer.B)"));
        }

        // 1 と比べる. {x} の case は実行するまで決まらない
        [TestCase("1", "2", "A")]
        [TestCase("2", "1", "B")]
        [TestCase("2", "3", "C")]
        [TestCase("{x}", "1", "(Switch [(== int:1 x)] A B)")]
        [TestCase("{x}", "2", "(Switch [(== int:1 x)] A C)")]
        [TestCase("2", "{x}", "(Switch [(== int:1 x)] B C)")]
        [TestCase("1", "{x}", "A")]
        [TestCase("{x}", "{x}", "(Switch [(== int:1 x), (== int:1 x)] A B C)")]
        public void RemovesLiteralCases(string firstCase, string secondCase, string expected)
        {
            var optimized = Optimize($"<Variable name='x' type='int'/><Switch2 variable='1' case_1='{firstCase}' case_2='{secondCase}'><Optimizer.A/><Optimizer.B/><Optimizer.C/></Switch2>");
            Assert.That(optimized.Replace("Optimizer.", ""), Is.EqualTo(expected));
        }

        [Test]
        public void FoldsScripts()
        {
            var document = XmlParser.Parse("<Kodama><Tree id='A'><Script code='a := 2 * 3 + 1; b := a + 4 / 2; b += 1 - 3'/></Tree></Kodama>", "t.xml");
            var tree = new Analyzer(true).Analyze(new[] { document }, "A");
            Optimizer.Optimize(tree);

            var values = ((IrScript)tree.Root).Statements.ConvertAll(statement => ScriptParserTests.Dump(statement.Value));
            Assert.That(values, Is.EqualTo(new[] { "int:7", "(+ a int:2)", "int:-2" }));
        }

        [TestCase("<Sequence><Script code='a := 1'/><Script code='b := a; c := 2'/></Sequence>", "(Script a b c)")]
        [TestCase("<SequenceWithMemory><A/><Script code='a := 1'/><Script code='b := 2'/><Script code='c := 3'/></SequenceWithMemory>", "(SequenceWithMemory A (Script a b c))")]
        [TestCase("<Sequence><Script code='a := 1'/><A/><Script code='b := 2'/></Sequence>", "(Sequence (Script a) A (Script b))")]
        // 間の定数や入れ子がなくなって隣り合ったものもまとめる
        [TestCase("<Sequence><Script code='a := 1'/><AlwaysSuccess/><Sequence><Script code='b := 2'/><A/></Sequence></Sequence>", "(Sequence (Script a b) A)")]
        // Fallback は最初の Script で終わる
        [TestCase("<Fallback><Script code='a := 1'/><Script code='b := 2'/></Fallback>", "(SyncFallback (Script a) (Script b))")]
        public void MergesAdjacentScripts(string body, string expected)
        {
            var optimized = Optimize(body.Replace("<A/>", "<Optimizer.A/>"));
            Assert.That(optimized.Replace("Optimizer.", ""), Is.EqualTo(expected));
        }

        // どのノードの下でも最適化する
        [TestCase("<Inverter>{0}</Inverter>", "(Inverter {0})")]
        [TestCase("<Repeat cycles='2'>{0}</Repeat>", "(Repeat 2 {0})")]
        [TestCase("<Retry attempts='2'>{0}</Retry>", "(Retry 2 {0})")]
        [TestCase("<Timeout milliseconds='2'>{0}</Timeout>", "(Timeout 2 {0})")]
        [TestCase("<Delay milliseconds='2'>{0}</Delay>", "(Delay 2 {0})")]
        [TestCase("<Variable name='c' type='bool'/><If if='c'>{0}</If>", "(If c else=Success {0})")]
        [TestCase("<Variable name='c' type='bool'/><While if='c'>{0}</While>", "(While c else=Failure loop=-1 {0})")]
        [TestCase("<Optimizer.Decorator>{0}</Optimizer.Decorator>", "(Optimizer.Decorator {0})")]
        [TestCase("<Sequence>{0}{0}</Sequence>", "(Sequence {0} {0})")]
        [TestCase("<Parallel>{0}{0}</Parallel>", "(Parallel 2/1 {0} {0})")]
        [TestCase("<ParallelAll>{0}{0}</ParallelAll>", "(ParallelAll 1 {0} {0})")]
        [TestCase("<Variable name='c' type='bool'/><IfElse if='c'>{0}{0}</IfElse>", "(IfElse c {0} {0})")]
        [TestCase("<Variable name='x' type='int'/><Switch2 variable='{{x}}' case_1='1' case_2='2'>{0}{0}{0}</Switch2>", "(Switch [(== x case:'1'), (== x case:'2')] {0} {0} {0})")]
        [TestCase("<Optimizer.Control>{0}</Optimizer.Control>", "(Optimizer.Control {0})")]
        public void OptimizesChildren(string body, string expected)
        {
            Assert.That(Optimize(string.Format(body, "<Sequence><Optimizer.A/></Sequence>")), Is.EqualTo(string.Format(expected, "Optimizer.A")));
        }

        // S はすぐ終わる葉、A は Action
        [TestCase("<Sequence><S/><Script code='x := 1'/><AlwaysFailure/></Sequence>", "(SyncSequence S (Script x) Failure)")]
        [TestCase("<Fallback><S/><S/></Fallback>", "(SyncFallback S S)")]
        [TestCase("<Sequence><S/><S/><A/><S/><A/><S/><S/></Sequence>", "(Sequence (SyncSequence S S) A S A (SyncSequence S S))")]
        [TestCase("<Fallback><A/><S/><S/></Fallback>", "(Fallback A (SyncFallback S S))")]
        [TestCase("<Sequence><S/><Fallback><S/><S/></Fallback><A/></Sequence>", "(Sequence (SyncSequence S (SyncFallback S S)) A)")]
        [TestCase("<Sequence><S/><Sequence><S/><S/></Sequence><A/></Sequence>", "(Sequence (SyncSequence S S S) A)")]
        [TestCase("<Inverter><Sequence><S/><S/></Sequence></Inverter>", "(Inverter (SyncSequence S S))")]
        [TestCase("<Sequence><Inverter><S/></Inverter><S/></Sequence>", "(Sequence (Inverter S) S)")]
        [TestCase("<SequenceWithMemory><S/><S/></SequenceWithMemory>", "(SequenceWithMemory S S)")]
        [TestCase("<Parallel><S/><S/></Parallel>", "(Parallel 2/1 S S)")]
        public void GroupsChildrenThatFinishAtOnce(string body, string expected)
        {
            body = "<Variable name='x' type='int'/>" + body.Replace("<S/>", "<Optimizer.Sync/>").Replace("<A/>", "<Optimizer.A/>");
            var optimized = Optimize(body).Replace("Optimizer.Sync", "S").Replace("Optimizer.A", "A");
            Assert.That(optimized, Is.EqualTo(expected));
        }
    }
}
