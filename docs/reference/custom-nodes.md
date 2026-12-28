# Writing nodes

Put `[KodamaNode("Name")]` on a `partial` class to use it in definition files by that name. No registration code is needed.

| Base class | Children | In definition files | Use |
| --- | --- | --- | --- |
| [`ActionNode`](#actionnode) | None | Element | Work that takes several ticks |
| [`SyncActionNode`](#syncactionnode) | None | Element | Work that finishes at once |
| [`ScriptFunction`](#scriptfunction) | None | Called in expressions | Conditions |
| [`DecoratorNode`](#decoratornode-controlnode) | One | Element | Changes how one child runs |
| [`ControlNode`](#decoratornode-controlnode) | One or more | Element | Decides which children run, and in what order |

- Names must be unique across the project. Do not use the names of built-in nodes
- The class cannot be abstract or generic
- There is one instance per place in the tree per agent, so fields can hold state
- Ports, `[KodamaInject]` and `Context` are not available in the constructor. Initialize in `OnStart()` and so on

For declaring ports, see [Ports and Blackboard](blackboard.md).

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

| Method | Called |
| --- | --- |
| `void OnStart()` | Once on entry, just before the first `OnTick()` |
| `Status OnTick()` | Every tick. Called again on the next tick if it returns `Running`. Required |
| `void OnHalt()` | When halted in the middle of `Running`. Not called when the node finishes by itself |

- The same node can be entered again, so initialize state in `OnStart()`
- If cleanup is needed both on finishing and on halting, write it in both `OnTick()` and `OnHalt()`
- At most one ActionNode runs per tick. See [Execution model](execution.md#one-actionnode-per-tick)

## SyncActionNode

Override `Tick()` and return `NodeResult.Success` or `NodeResult.Failure`. It cannot return `Running`. It runs within the same tick as the leaves around it.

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

A condition that returns true or false from `Evaluate()`. Only `In` ports are allowed.

```csharp
using Kodama;
using UnityEngine;

[KodamaNode("IsInRange")]
public sealed partial class IsInRange : ScriptFunction
{
    [Port] In<Transform> target;
    [Port] In<float> range;
    [KodamaInject] Transform self;

    public override bool Evaluate() => Vector3.Distance(self.position, target.Value.position) < range.Value;
}
```

It cannot be written as an element. [Call it in expressions](script.md#calling-a-scriptfunction) of `If`, `While` and so on.

**It must not have side effects.** How often and when it is evaluated is not fixed. It may not be called on the right side of `&&`, or may be removed by optimization.

### Conditions that skip evaluation

While the child of a `While` is running, a `ScriptFunction` whose result depends only on its port values is not evaluated until they change. This is decided at compile time when all of these hold:

- `Evaluate()` uses only `Value` of `In`, constants, local variables, built-in operators and `System.Math` / `System.MathF`
- The class has no members other than `Evaluate()` and private fields

Functions that read `[KodamaInject]`, `Context` or the content of objects such as `Transform` (including `IsInRange` above) are evaluated every tick. The result is the same either way; only the speed differs.

## [KodamaInject]

A field that receives an object belonging to each agent, such as a `NavMeshAgent`. When the tree is created, it is looked up by type from what you added to `InjectTable`.

```csharp
runner.InjectTable
    .Add(GetComponent<NavMeshAgent>())
    .Add(transform);
```

- Types must match exactly. For a field of a base class or interface, write the type: `Add<IWeapon>(weapon)`
- One object per type. Adding a second throws `ArgumentException`
- Any class works, not only components
- If something is missing, creating the tree throws an error with the node name, field name and type

## Time

`Context.Now` is the time of the tick (seconds, `double`). It is the same clock as the built-in `Sleep` and `Timeout`.

```csharp
protected override void OnStart() => deadline = Context.Now + 2;
```

## DecoratorNode, ControlNode

Nodes that change how children run. Use them only when the [built-in nodes](builtin-nodes.md) are not enough.

They do not call children directly. The return value says whether to enter a child or finish.

| Return value | Meaning |
| --- | --- |
| `EnterChild()` (`EnterChild(position)` in `ControlNode`) | Enters the child. `Next(Status)` is called when it finishes |
| `NodeResult.Success`, `NodeResult.Failure` | Finishes with that result |
| `NodeResult.Running` | Stays without entering a child. `Tick()` is called again on the next tick |

| Method | Called |
| --- | --- |
| `NodeResult Tick()` | On entry, and on the tick after staying with `NodeResult.Running`. Required |
| `NodeResult Next(Status child)` | When the child finishes. `child` is `Success` or `Failure`. If not overridden, finishes with the child's result |
| `Status Check()` | Every tick while the child is running. [See below](#check) |
| `void Halt()` | When halted. Reset any partial state |

`ChildCount` is the number of children of a `ControlNode`. `position` starts from 0.

```csharp
using Kodama;

// Does not enter again for `seconds` after finishing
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

// Tries children in order from a random position and finishes on the first Success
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

`(NodeResult)child` converts a `Status` to a `NodeResult`.

### Check

Override `Check()` to keep watching a condition while the child is `Running`. It is called every tick before the child. Return `Running` to continue; return `Success` or `Failure` to halt the child and finish with that result.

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

- It is not called on the tick of entry. Also check the condition for entry in `Tick()`
- A node that overrides `Check()` cannot return `NodeResult.Running` from `Tick()` or `Next()`
