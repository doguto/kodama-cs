using System;
using System.Reflection;
using NUnit.Framework;

namespace Kodama.SourceGenerator.Tests
{
    public class NodeTests
    {
        const string MoveTo = @"
using Kodama;

public sealed class Body { public float X; }

public partial class MoveTo : ActionNode
{
    [Port] In<float> speed;
    [Port] Out<bool> arrived;
    [KodamaInject] Body body;

    public float Step()
    {
        body.X += speed.Value;
        arrived.Set(body.X >= 10);
        return body.X;
    }

    protected override Status OnTick() => Status.Success;
}
";

        [Test]
        public void Ports_AreFieldsInDeclarationOrder()
        {
            var result = NodeCompilation.Run(MoveTo + @"
public static class Probe
{
    public static object Run()
    {
        var names = new System.Collections.Generic.List<string>();
        foreach (var port in MoveTo.KodamaPorts)
        {
            names.Add(port.Name + (port.IsOutput ? "":out"" : "":in""));
        }

        return string.Join("" "", names);
    }
}");
            Assert.That(result, Is.EqualTo("speed:in arrived:out"));
        }

        [Test]
        public void PortName_CanDifferFromTheFieldName()
        {
            var result = NodeCompilation.Run(@"
using Kodama;

public partial class Wait : ActionNode
{
    [Port(""seconds"")] In<float> duration;

    protected override Status OnTick() => Status.Success;
}

public static class Probe
{
    public static object Run() => Wait.KodamaPorts[0].Name;
}");
            Assert.That(result, Is.EqualTo("seconds"));
        }

        [Test]
        public void Bind_ConnectsPortsToSlotsAndInjects()
        {
            var result = NodeCompilation.Run(MoveTo + @"
public static class Probe
{
    public static object Run()
    {
        var speed = new Slot<float> { Value = 4 };
        var arrived = new Slot<bool>();
        var body = new Body { X = 8 };
        var node = new MoveTo();
        node.Bind(new Slot[] { speed, arrived }, new InjectTable().Add(body));

        node.Step();
        return body.X + "" "" + arrived.Value + "" "" + arrived.Version;
    }
}");
            Assert.That(result, Is.EqualTo("12 True 1"));
        }

        [Test]
        public void Bind_ThrowsWhenInjectIsMissing()
        {
            var assembly = NodeCompilation.Compile(MoveTo + @"
public static class Probe
{
    public static void Run() => new MoveTo().Bind(new Slot[] { new Slot<float>(), new Slot<bool>() }, new InjectTable());
}");
            var exception = Assert.Throws<TargetInvocationException>(() => assembly.GetType("Probe").GetMethod("Run").Invoke(null, null));
            Assert.That(exception.InnerException.GetType().FullName, Is.EqualTo("Kodama.KodamaBuildException"));
            Assert.That(exception.InnerException.Message, Is.EqualTo("MoveTo.body: Body is not in the InjectTable"));
        }

        [Test]
        public void Default_IsUsedWhenThePortIsOmitted()
        {
            var result = NodeCompilation.Run(@"
using Kodama;
using UnityEngine;

public enum Mode { Walk, Run }

public partial class Patrol : ActionNode
{
    [Port] In<float> speed = 2.5f;
    [Port] In<long> laps = 3;
    [Port] In<double> wait = 1;
    [Port] In<Mode> mode = Mode.Run;
    [Port] In<string> animation = ""idle"";
    [Port] In<bool> loop = true;
    [Port] In<int> target;
    [Port] In<Vector3> home = new Vector3(1, 2, 3);

    protected override Status OnTick() => Status.Success;
}

public static class Probe
{
    public static object Run()
    {
        var values = new System.Collections.Generic.List<string>();
        foreach (var port in Patrol.KodamaPorts)
        {
            var slot = port.CreateDefaultSlot();
            var value = slot == null ? null : slot.GetType().GetField(""Value"").GetValue(slot);
            if (value is Vector3 v) value = v.x + "","" + v.y + "","" + v.z;
            values.Add(slot == null ? ""none"" : System.Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture));
        }
        return string.Join("" "", values);
    }
}");
            Assert.That(result, Is.EqualTo("2.5 3 1 Run idle True none 1,2,3"));
        }

        [Test]
        public void Node_CanBeNestedGenericAndInANamespace()
        {
            var result = NodeCompilation.Run(@"
using Kodama;

namespace Game.AI
{
    public static partial class Nodes
    {
        public partial class Hold<T> : ActionNode
        {
            [Port] In<T> value;
            [Port] Out<T> result;

            public void Step() => result.Set(value.Value);

            protected override Status OnTick() => Status.Success;
        }
    }
}

public static class Probe
{
    public static object Run()
    {
        var value = new Slot<string> { Value = ""a"" };
        var result = new Slot<string>();
        var node = new Game.AI.Nodes.Hold<string>();
        node.Bind(new Slot[] { value, result }, new InjectTable());
        node.Step();
        return Game.AI.Nodes.Hold<string>.KodamaPorts.Length + "" "" + result.Value;
    }
}");
            Assert.That(result, Is.EqualTo("2 a"));
        }
    }
}
