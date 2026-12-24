using NUnit.Framework;

namespace Kodama.Tests
{
    // 書き換えた後の形を確かめる. 動作が変わらないことは FuzzTests で確かめる
    public class OptimizerTests
    {
        [OneTimeSetUp]
        public void AddComponents()
        {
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

        [TestCase("<Sequence><AlwaysSuccess/></Sequence>")]
        [TestCase("<SequenceWithMemory><AlwaysSuccess/></SequenceWithMemory>")]
        [TestCase("<Fallback><AlwaysSuccess/></Fallback>")]
        [TestCase("<Parallel><AlwaysSuccess/></Parallel>")]
        [TestCase("<ParallelAll><AlwaysSuccess/></ParallelAll>")]
        [TestCase("<Sequence><Fallback><Parallel><AlwaysSuccess/></Parallel></Fallback></Sequence>")]
        public void RemovesControlsWithASingleChild(string body)
        {
            Assert.That(Optimize(body), Is.EqualTo("AlwaysSuccess"));
        }

        [Test]
        public void KeepsControlsWithMoreChildren()
        {
            Assert.That(Optimize("<Sequence><AlwaysSuccess/><AlwaysFailure/></Sequence>"), Is.EqualTo("(Sequence AlwaysSuccess AlwaysFailure)"));
        }

        [TestCase("<Repeat cycles='1'><AlwaysSuccess/></Repeat>")]
        [TestCase("<Retry attempts='1'><AlwaysSuccess/></Retry>")]
        [TestCase("<Delay milliseconds='0'><AlwaysSuccess/></Delay>")]
        [TestCase("<Repeat cycles='1'><Delay milliseconds='0'><AlwaysSuccess/></Delay></Repeat>")]
        public void RemovesDecoratorsThatReturnTheChildResult(string body)
        {
            Assert.That(Optimize(body), Is.EqualTo("AlwaysSuccess"));
        }

        [TestCase("<Repeat cycles='-1'><AlwaysSuccess/></Repeat>", "(Repeat -1 AlwaysSuccess)")]
        [TestCase("<Retry attempts='-1'><AlwaysSuccess/></Retry>", "(Retry -1 AlwaysSuccess)")]
        [TestCase("<Delay milliseconds='1'><AlwaysSuccess/></Delay>", "(Delay 1 AlwaysSuccess)")]
        public void KeepsDecoratorsThatRepeatOrWait(string body, string expected)
        {
            Assert.That(Optimize(body), Is.EqualTo(expected));
        }

        [TestCase("Sequence")]
        [TestCase("SequenceWithMemory")]
        [TestCase("Fallback")]
        public void FlattensNestedControlsOfTheSameKind(string kind)
        {
            var nested = $"<{kind}><AlwaysFailure/><{kind}><AlwaysSuccess/><AlwaysFailure/></{kind}></{kind}>";
            Assert.That(Optimize($"<{kind}><AlwaysSuccess/>{nested}<AlwaysSuccess/></{kind}>"),
                Is.EqualTo($"({kind} AlwaysSuccess AlwaysFailure AlwaysSuccess AlwaysFailure AlwaysSuccess)"));
        }

        // 失敗した後の入り直し方が違うので、Sequence と SequenceWithMemory も混ぜない
        [TestCase("Sequence", "Fallback")]
        [TestCase("Sequence", "SequenceWithMemory")]
        [TestCase("SequenceWithMemory", "Sequence")]
        [TestCase("Parallel", "Parallel")]
        public void KeepsOtherNestedControls(string kind, string nestedKind)
        {
            var optimized = Optimize($"<{kind}><AlwaysSuccess/><{nestedKind}><AlwaysSuccess/><AlwaysFailure/></{nestedKind}></{kind}>");
            Assert.That(optimized, Does.Contain($"AlwaysSuccess ({nestedKind} "));
        }

        // 間のデコレータが外れると、入れ子になる
        [Test]
        public void FlattensAfterRemovingDecorators()
        {
            var nested = "<Repeat cycles='1'><Sequence><AlwaysSuccess/><AlwaysFailure/></Sequence></Repeat>";
            Assert.That(Optimize("<Sequence><AlwaysSuccess/>" + nested + "</Sequence>"), Is.EqualTo("(Sequence AlwaysSuccess AlwaysSuccess AlwaysFailure)"));
        }

        // どのノードの下でも最適化する
        [TestCase("<Inverter>{0}</Inverter>", "(Inverter {0})")]
        [TestCase("<Repeat cycles='2'>{0}</Repeat>", "(Repeat 2 {0})")]
        [TestCase("<Retry attempts='2'>{0}</Retry>", "(Retry 2 {0})")]
        [TestCase("<Timeout milliseconds='2'>{0}</Timeout>", "(Timeout 2 {0})")]
        [TestCase("<Delay milliseconds='2'>{0}</Delay>", "(Delay 2 {0})")]
        [TestCase("<If if='true'>{0}</If>", "(If true else=Success {0})")]
        [TestCase("<While if='true'>{0}</While>", "(While true else=Failure loop=-1 {0})")]
        [TestCase("<Optimizer.Decorator>{0}</Optimizer.Decorator>", "(Optimizer.Decorator {0})")]
        [TestCase("<Sequence>{0}{0}</Sequence>", "(Sequence {0} {0})")]
        [TestCase("<Parallel>{0}{0}</Parallel>", "(Parallel 2/1 {0} {0})")]
        [TestCase("<ParallelAll>{0}{0}</ParallelAll>", "(ParallelAll 1 {0} {0})")]
        [TestCase("<IfElse if='true'>{0}{0}</IfElse>", "(IfElse true {0} {0})")]
        [TestCase("<Variable name='x' type='int'/><Switch2 variable='{{x}}' case_1='1' case_2='2'>{0}{0}{0}</Switch2>", "(Switch [(== x case:'1'), (== x case:'2')] {0} {0} {0})")]
        [TestCase("<Optimizer.Control>{0}</Optimizer.Control>", "(Optimizer.Control {0})")]
        public void OptimizesChildren(string body, string expected)
        {
            Assert.That(Optimize(string.Format(body, "<Sequence><AlwaysSuccess/></Sequence>")), Is.EqualTo(string.Format(expected, "AlwaysSuccess")));
        }
    }
}
