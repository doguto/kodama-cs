using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Kodama.SourceGenerator.Tests
{
    public class RegistrationTests
    {
        [Test]
        public void Nodes_AreAddedByNameWithTheirCategory()
        {
            var result = NodeCompilation.Run(@"
using Kodama;

[KodamaNode(""MoveTo"")] public partial class MoveTo : ActionNode { [Port] In<float> speed; protected override Status OnTick() => Status.Success; }
[KodamaNode(""Log"")] public partial class Log : SyncActionNode { public override NodeResult Tick() => Done(Status.Success); }
[KodamaNode(""Cooldown"")] public partial class Cooldown : DecoratorNode { public override NodeResult Tick() => EnterChild(); }
[KodamaNode(""RandomFallback"")] public partial class RandomFallback : ControlNode { public override NodeResult Tick() => EnterChild(0); }
[KodamaNode(""CanSee"")] public partial class CanSee : ScriptFunction { public override bool Evaluate() => true; }

public static class Probe
{
    public static object Run()
    {
        Kodama.Generated.KodamaRegistration.Register();
        var values = new System.Collections.Generic.List<string>();
        foreach (var name in new[] { ""MoveTo"", ""Log"", ""Cooldown"", ""RandomFallback"", ""CanSee"" })
        {
            var schema = ComponentRegistry.GetSchema(name);
            values.Add(name + "":"" + schema.Category + "":"" + schema.Ports.Length + "":"" + schema.Factory().GetType().Name);
        }
        return string.Join("" "", values);
    }
}");
            Assert.That(result, Is.EqualTo("MoveTo:Action:1:MoveTo Log:SyncAction:0:Log Cooldown:Decorator:0:Cooldown RandomFallback:Control:0:RandomFallback CanSee:ScriptFunction:0:CanSee"));
        }

        [Test]
        public void NodeName_CanDifferFromTheClassName()
        {
            var result = NodeCompilation.Run(@"
using Kodama;

namespace Game.AI
{
    [KodamaNode(""Chase"")] public partial class ChaseNode : ActionNode { protected override Status OnTick() => Status.Success; }
}

public static class Probe
{
    public static object Run()
    {
        Kodama.Generated.KodamaRegistration.Register();
        return ComponentRegistry.GetSchema(""Chase"").Factory().GetType().FullName + "" "" + (ComponentRegistry.GetSchema(""ChaseNode"") == null);
    }
}");
            Assert.That(result, Is.EqualTo("Game.AI.ChaseNode True"));
        }

        [Test]
        public void MissingInject_ReportsTheNodeName()
        {
            var assembly = NodeCompilation.Compile(@"
using Kodama;

public sealed class Body { }

[KodamaNode(""Chase"")]
public partial class ChaseNode : ActionNode
{
    [KodamaInject] Body body;

    protected override Status OnTick() => Status.Success;
}

public static class Probe
{
    public static void Run() => new ChaseNode().Bind(new Slot[0], new InjectTable());
}");
            var exception = Assert.Throws<TargetInvocationException>(() => assembly.GetType("Probe").GetMethod("Run").Invoke(null, null));
            Assert.That(exception.InnerException.Message, Is.EqualTo("Chase.body: Body is not in the InjectTable"));
        }

        [Test]
        public void LiteralParsers_AreAddedToTheRegistry()
        {
            var result = NodeCompilation.Run(@"
using Kodama;

public struct Range { public int Min, Max; }

[KodamaLiteralParser]
public sealed class RangeLiteralParser : LiteralParser<Range>
{
    public override bool TryParse(string text, out Range value)
    {
        var parts = text.Split('-');
        value = new Range { Min = int.Parse(parts[0]), Max = int.Parse(parts[1]) };
        return true;
    }
}

public static class Probe
{
    public static object Run()
    {
        Kodama.Generated.KodamaRegistration.Register();
        LiteralParserRegistry.GetParser<Range>().TryParse(""2-5"", out var range);
        return range.Min + "" "" + range.Max;
    }
}");
            Assert.That(result, Is.EqualTo("2 5"));
        }

        // Play 開始時に Unity が呼ぶ
        [Test]
        public void Registration_RunsOnLoad()
        {
            var assembly = NodeCompilation.Compile(@"
using Kodama;

[KodamaNode(""Log"")] public partial class Log : SyncActionNode { public override NodeResult Tick() => Done(Status.Success); }
");
            var register = assembly.GetType("Kodama.Generated.KodamaRegistration").GetMethod("Register", BindingFlags.Static | BindingFlags.NonPublic);
            var attributes = register.GetCustomAttributes(false).Select(attribute => attribute.GetType().FullName);
            Assert.That(attributes, Does.Contain("UnityEngine.RuntimeInitializeOnLoadMethodAttribute"));
        }
    }
}
