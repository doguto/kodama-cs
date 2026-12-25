using System.Collections.Generic;
using System.Globalization;
using Kodama;
using UnityEngine;

namespace PlayerVerification
{
    // 始まると +name、終わると -name、止められると !name を残す
    [KodamaNode("Act")]
    public sealed partial class Act : ActionNode
    {
        [Port] In<string> name;
        [Port] In<int> ticks = 1;
        [Port] In<bool> result = true;
        [KodamaInject] List<string> log;
        int count;

        protected override void OnStart()
        {
            count = 0;
            log.Add("+" + name.Value);
        }

        protected override Status OnTick()
        {
            if (++count < ticks.Value) return Status.Running;
            log.Add("-" + name.Value);
            return result.Value ? Status.Success : Status.Failure;
        }

        protected override void OnHalt() => log.Add("!" + name.Value);
    }

    [KodamaNode("IsNear")]
    public sealed partial class IsNear : ScriptFunction
    {
        [Port] In<int> x;
        [Port] In<float> limit = 1.5f;

        public override bool Evaluate() => x.Value < limit.Value;
    }

    // Tree はリフレクションで Check の override を見つける
    [KodamaNode("Limit")]
    public sealed partial class Limit : DecoratorNode
    {
        [Port] In<int> checks;
        int count;

        public override NodeResult Tick()
        {
            count = 0;
            return EnterChild();
        }

        public override Status Check() => ++count < checks.Value ? Status.Running : Status.Failure;
    }

    [KodamaNode("Reverse")]
    public sealed partial class Reverse : ControlNode
    {
        int position;

        public override NodeResult Tick()
        {
            position = ChildCount - 1;
            return EnterChild(position);
        }

        public override NodeResult Next(Status child)
        {
            if (child == Status.Failure || position == 0) return (NodeResult)child;
            return EnterChild(--position);
        }
    }

    public enum Gait
    {
        Walk,
        Run,
    }

    public readonly struct GridPosition
    {
        public readonly int X;
        public readonly int Y;

        public GridPosition(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    [KodamaLiteralParser]
    public sealed class GridPositionParser : LiteralParser<GridPosition>
    {
        public override bool TryParse(string text, out GridPosition value)
        {
            value = default;
            var parts = text.Split('x');
            if (parts.Length != 2 || !int.TryParse(parts[0], out var x) || !int.TryParse(parts[1], out var y)) return false;
            value = new GridPosition(x, y);
            return true;
        }
    }

    [KodamaNode("Literals")]
    public sealed partial class Literals : SyncActionNode
    {
        [Port] In<int> int32;
        [Port] In<long> int64;
        [Port] In<float> single;
        [Port] In<double> number;
        [Port] In<bool> boolean;
        [Port] In<Vector2> vector2;
        [Port] In<Vector3> vector3;
        [Port] In<Vector4> vector4;
        [Port] In<Quaternion> quaternion;
        [Port] In<Color> color;
        [Port] In<Gait> gait;
        [Port] In<GridPosition> grid;
        [Port] Out<Vector3> result;
        [KodamaInject] List<string> log;

        public override NodeResult Tick()
        {
            var sum = int32.Value + int64.Value + single.Value + number.Value
                + vector2.Value.y + vector3.Value.z + vector4.Value.w + quaternion.Value.w + color.Value.a + grid.Value.Y;
            log.Add(sum.ToString(CultureInfo.InvariantCulture) + boolean.Value + gait.Value);
            result.Set(vector3.Value);
            return NodeResult.Success;
        }
    }
}
