using NUnit.Framework;

namespace Kodama.SourceGenerator.Tests
{
    public class DiagnosticTests
    {
        [Test]
        public void TypeMustBePartial()
        {
            var ids = NodeCompilation.GetDiagnosticIds(@"
using Kodama;

public class MoveTo : ActionNode
{
    [Port] In<float> speed;

    protected override Status OnTick() => Status.Success;
}");
            Assert.That(ids, Is.EqualTo(new[] { "KODAMA001" }));
        }

        [Test]
        public void ContainingTypeMustBePartial()
        {
            var ids = NodeCompilation.GetDiagnosticIds(@"
using Kodama;

public static class Nodes
{
    public partial class MoveTo : ActionNode
    {
        [Port] In<float> speed;

        protected override Status OnTick() => Status.Success;
    }
}");
            Assert.That(ids, Is.EqualTo(new[] { "KODAMA001" }));
        }

        [Test]
        public void PortsNeedKodamaComponent()
        {
            var ids = NodeCompilation.GetDiagnosticIds(@"
using Kodama;

public sealed class Body { }

public partial class Helper
{
    [KodamaInject] Body body;
}");
            Assert.That(ids, Is.EqualTo(new[] { "KODAMA002" }));
        }

        [Test]
        public void NodeMustDeriveFromANodeBase()
        {
            var ids = NodeCompilation.GetDiagnosticIds(@"
using Kodama;

[KodamaNode(""MoveTo"")]
public partial class MoveTo : KodamaComponent { }");
            Assert.That(ids, Is.EqualTo(new[] { "KODAMA003" }));
        }

        [Test]
        public void NodeMustNotBeAbstract()
        {
            var ids = NodeCompilation.GetDiagnosticIds(@"
using Kodama;

[KodamaNode(""MoveBase"")]
public abstract partial class MoveBase : ActionNode { protected override Status OnTick() => Status.Success; }");
            Assert.That(ids, Is.EqualTo(new[] { "KODAMA004" }));
        }

        [Test]
        public void NodeMustNotBeGeneric()
        {
            var ids = NodeCompilation.GetDiagnosticIds(@"
using Kodama;

[KodamaNode(""Hold"")]
public partial class Hold<T> : ActionNode { protected override Status OnTick() => Status.Success; }");
            Assert.That(ids, Is.EqualTo(new[] { "KODAMA004" }));
        }

        [Test]
        public void NodeNameMustBeUnique()
        {
            var ids = NodeCompilation.GetDiagnosticIds(@"
using Kodama;

[KodamaNode(""Move"")] public partial class Walk : ActionNode { protected override Status OnTick() => Status.Success; }
[KodamaNode(""Move"")] public partial class Run : ActionNode { protected override Status OnTick() => Status.Success; }");
            Assert.That(ids, Is.EqualTo(new[] { "KODAMA005" }));
        }

        [Test]
        public void BindMustNotBeWrittenByHand()
        {
            var ids = NodeCompilation.GetDiagnosticIds(@"
using Kodama;

[KodamaNode(""MoveTo"")]
public partial class MoveTo : ActionNode
{
    protected override void Bind(in PortBinder portBinder, InjectTable injectTable) { }

    protected override Status OnTick() => Status.Success;
}");
            Assert.That(ids, Is.EqualTo(new[] { "KODAMA006" }));
        }

        [Test]
        public void PortMustBeInOrOut()
        {
            var ids = NodeCompilation.GetDiagnosticIds(@"
using Kodama;

public partial class MoveTo : ActionNode
{
    [Port] float speed;

    protected override Status OnTick() => Status.Success;
}");
            Assert.That(ids, Is.EqualTo(new[] { "KODAMA007" }));
        }

        [Test]
        public void LiteralParserMustDeriveFromLiteralParser()
        {
            var ids = NodeCompilation.GetDiagnosticIds(@"
using Kodama;

[KodamaLiteralParser]
public sealed class RangeLiteralParser { }");
            Assert.That(ids, Is.EqualTo(new[] { "KODAMA008" }));
        }

        [Test]
        public void LiteralParserNeedsAParameterlessConstructor()
        {
            var ids = NodeCompilation.GetDiagnosticIds(@"
using Kodama;

[KodamaLiteralParser]
public sealed class IntLiteral : LiteralParser<int>
{
    public IntLiteral(int offset) { }
    public override bool TryParse(string text, out int value) { value = 0; return true; }
}");
            Assert.That(ids, Is.EqualTo(new[] { "KODAMA008" }));
        }
    }
}
