# Nodes

English | [日本語](nodes_ja.md)

Five kinds can be user-defined. Put `[KodamaNode("Name")]` on a `partial` class to use it by that name in definition files. No registration code is needed.

| Base class | Children | In definition files | Use |
| --- | --- | --- | --- |
| `ActionNode` | None | Element | Work that takes several ticks |
| `SyncActionNode` | None | Element | Work that finishes at once |
| `ScriptFunction` | None | Called inside expressions | Conditions |
| `DecoratorNode` | One | Element | Changes how its child runs |
| `ControlNode` | One or more | Element | Chooses and orders its children |

Names must be unique across the project.

## ActionNode

```csharp
using Kodama;
using UnityEngine;
using UnityEngine.AI;

[KodamaNode("MoveTo")]
public sealed partial class MoveTo : ActionNode
{
    [Port] In<Vector3> goal;
    [KodamaInject] NavMeshAgent agent;

    protected override void OnStart() => agent.SetDestination(goal.Value);

    protected override Status OnTick()
        => agent.pathPending || agent.remainingDistance > agent.stoppingDistance ? Status.Running : Status.Success;

    protected override void OnHalt() => agent.ResetPath();
}
```

- `OnStart()`: once before `OnTick()`, when entered from a non-Running state
- `OnTick()`: returns `Running`, `Success` or `Failure`. If `Running`, called again on the next tick
- `OnHalt()`: when halted while `Running` by `Timeout`, `While`, etc.
- At most one ActionNode has `OnTick()` called per tick. Details: [running.md](running.md#one-actionnode-per-tick)

## SyncActionNode

A leaf that never returns `Running`. It is not subject to the one-per-tick limit and runs in the same tick as the leaves around it.

```csharp
using Kodama;
using UnityEngine;

[KodamaNode("PickPatrolPoint")]
public sealed partial class PickPatrolPoint : SyncActionNode
{
    [Port] In<float> radius = 10f;
    [Port] Out<Vector3> goal;
    [KodamaInject] Transform self;

    public override NodeResult Tick()
    {
        var offset = Random.insideUnitCircle * radius.Value;
        goal.Set(self.position + new Vector3(offset.x, 0, offset.y));
        return NodeResult.Success;
    }
}
```

## ScriptFunction

A condition that returns a bool. Ports are `In` only, and it must not have side effects.

```csharp
using Kodama;
using UnityEngine;

[KodamaNode("CanSee")]
public sealed partial class CanSee : ScriptFunction
{
    [Port] In<Transform> target;
    [Port] In<float> range;
    [KodamaInject] Transform self;

    public override bool Evaluate() => Vector3.Distance(self.position, target.Value.position) < range.Value;
}
```

Cannot be written as an element; called as `Name(port: value, ...)` inside expressions such as `If` and `While`.

```xml
<While if="CanSee(target: player, range: 15.0)"> ... </While>
```

## [KodamaInject]

A field that receives a per-agent object such as a `NavMeshAgent`. Objects added to the `InjectTable` are looked up by type when the tree is created.

```csharp
runner.InjectTable
    .Add(GetComponent<NavMeshAgent>())
    .Add(transform);
```

- Types must match exactly. For a field of a base class or interface type, write the type: `Add<IWeapon>(weapon)`
- At most one object per type
- A missing object is an error when the tree is created, with the node name, field name and type

## Time

`Context.Now` returns the tick time (seconds, `double`). Same value within a tick. `Timeout`, `Delay` and `Sleep` use the same clock.

```csharp
protected override void OnStart() => deadline = Context.Now + 2;
```

`Context` is not available in the constructor.

## DecoratorNode and ControlNode

Nodes that change how children run. Only when the built-ins ([builtin_nodes.md](builtin_nodes.md)) are not enough.

No recursive calls; the return value says whether to enter a child or finish.

| Return value | Meaning |
| --- | --- |
| `EnterChild()` (`EnterChild(position)` for ControlNode) | Enters a child. `Next(Status)` is called when the child finishes |
| `NodeResult.Success`, `NodeResult.Failure` | Finishes with that result |
| `NodeResult.Running` | Stays; `Tick()` is called again on the next tick |

```csharp
using Kodama;

// Cannot be entered again for the given seconds after finishing
[KodamaNode("Cooldown")]
public sealed partial class Cooldown : DecoratorNode
{
    [Port] In<double> seconds;
    double readyAt;

    public override NodeResult Tick() => Context.Now < readyAt ? NodeResult.Failure : EnterChild();

    public override NodeResult Next(Status child)
    {
        readyAt = Context.Now + seconds.Value;
        return (NodeResult)child;
    }
}

// Tries children in order from a random position and finishes with the first one that succeeds
[KodamaNode("RandomStartFallback")]
public sealed partial class RandomStartFallback : ControlNode
{
    int position;
    int tried;

    public override NodeResult Tick()
    {
        position = UnityEngine.Random.Range(0, ChildCount);
        tried = 0;
        return EnterChild(position);
    }

    public override NodeResult Next(Status child)
    {
        if (child == Status.Success || ++tried == ChildCount) return (NodeResult)child;
        position = (position + 1) % ChildCount;
        return EnterChild(position);
    }
}
```

Without overriding `Next`, the child's result becomes the node's own result.

To keep watching a condition while the child is `Running`, override `Check()`. It is called every tick before the child; returning anything other than `Running` halts the child and finishes with that Status.

```csharp
using Kodama;

[KodamaNode("StopWhen")]
public sealed partial class StopWhen : DecoratorNode
{
    [Port] In<bool> stop;

    public override NodeResult Tick() => stop.Value ? NodeResult.Failure : EnterChild();
    public override Status Check() => stop.Value ? Status.Failure : Status.Running;
}
```

- A node that overrides `Check()` cannot return `NodeResult.Running` from `Tick()` or `Next()`
- Override `Halt()` to reset state when halted
