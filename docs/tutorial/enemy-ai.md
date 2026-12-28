# Build an enemy AI

In this tutorial you implement a simple enemy AI step by step. The enemy patrols, and when the player comes close, it chases and attacks.

Finish the [installation](./installation.md) first.

## Step 1: Set up the scene

Add these three from `3D Object`.

| Kind | Name | Position | Scale |
| --- | --- | --- | --- |
| Plane | `Floor` | `(0, 0, 0)` | `(3, 1, 3)` |
| Capsule | `Enemy` | `(0, 1, 0)` | `(1, 1, 1)` |
| Sphere | `Player` | `(12, 1, 0)` | `(1, 1, 1)` |

## Step 2: Design the tree

This is the finished tree.

```
Fallback
├── While: player in range
│   └── Sequence
│       ├── Chase             chase the player
│       ├── Attack            attack
│       └── Sleep             wait 1 second
└── While: player out of range
    └── Sequence
        ├── PickPatrolPoint   pick a patrol point
        ├── MoveTo            move to it
        └── Sleep             wait 1 second
```

`Fallback`, `While`, `Sequence` and `Sleep` are built-in nodes. You write the rest in C#: `MoveTo`, `PickPatrolPoint`, `Chase`, `Attack`, and the range check.

## Step 3: Move

Write a node that moves to a given position.

::: code-group

```csharp [MoveTo.cs]
using Kodama;
using UnityEngine;

[KodamaNode("MoveTo")]
public sealed partial class MoveTo : ActionNode
{
    [Port] In<Vector3> goal;
    [Port] In<float> speed = 2f;
    [KodamaInject] Transform self;

    protected override Status OnTick()
    {
        self.position = Vector3.MoveTowards(self.position, goal.Value, speed.Value * Time.deltaTime);
        return self.position == goal.Value ? Status.Success : Status.Running;
    }
}
```

:::

- `[KodamaNode("MoveTo")]`: lets you write `<MoveTo>` in definition files. The class must be `partial` because code is generated into it
- `[Port]`: a value received from the definition file. `speed` is `2` if omitted
- `[KodamaInject]`: an object that belongs to each agent. You pass the enemy's `Transform` later
- `OnTick()`: called every frame. Returns `Running` until it arrives, then `Success`

Trees are written in XML. Save this as `Assets/Enemy.kodama.xml`.

::: code-group

```xml [Enemy.kodama.xml]
<Kodama>
  <Tree id="Enemy">
    <MoveTo goal="3,1,0"/>
  </Tree>
</Kodama>
```

:::

Write the component for the enemy.

::: code-group

```csharp [Enemy.cs]
using Kodama;
using UnityEngine;

[RequireComponent(typeof(KodamaRunner))]
public sealed class Enemy : MonoBehaviour
{
    void Awake()
    {
        var runner = GetComponent<KodamaRunner>();
        runner.InjectTable.Add(transform);
    }
}
```

:::

`KodamaRunner` is a component that creates the tree in `Start` and runs it every frame. An object added to `InjectTable` goes into the `[KodamaInject]` fields of the same type. Add it in `Awake`, before the tree is created.

1. Add the `Enemy` component to `Enemy`. `KodamaRunner` is added with it
2. On `KodamaRunner`, set `Asset` to `Enemy.kodama.xml` and `Tree Id` to `Enemy`
3. Play

The enemy moves to `(3, 1, 0)` and stops.

## Step 4: Patrol

Add a node that picks a random patrol point.

::: code-group

```csharp [PickPatrolPoint.cs]
using Kodama;
using UnityEngine;

[KodamaNode("PickPatrolPoint")]
public sealed partial class PickPatrolPoint : SyncActionNode
{
    [Port] In<Vector3> center;
    [Port] In<float> radius = 4f;
    [Port] Out<Vector3> goal;

    public override NodeResult Tick()
    {
        var offset = Random.insideUnitCircle * radius.Value;
        goal.Set(center.Value + new Vector3(offset.x, 0, offset.y));
        return NodeResult.Success;
    }
}
```

:::

- `Out<Vector3>`: a port that writes a value
- `SyncActionNode`: the base class for nodes that finish immediately. Use `ActionNode` for nodes that take several frames, like `MoveTo`

Change the tree to repeat: pick a point, move to it, wait one second.

::: code-group

```xml{3-9} [Enemy.kodama.xml]
<Kodama>
  <Tree id="Enemy">
    <KeepRunningUntilFailure>
      <Sequence>
        <PickPatrolPoint center="0,1,0" goal="{goal}"/>
        <MoveTo goal="{goal}"/>
        <Sleep milliseconds="1000"/>
      </Sequence>
    </KeepRunningUntilFailure>
  </Tree>
</Kodama>
```

:::

- `Sequence`: runs its children from top to bottom. Stops if a child returns `Failure`
- `KeepRunningUntilFailure`: starts its child over each time it finishes with `Success`
- `{goal}`: a key of the **Blackboard**, a table of keys and values that each agent has. `MoveTo` reads the position written by `PickPatrolPoint`

Press Play, and the enemy patrols around the origin.

## Step 5: Chase

Write a condition that checks whether the player is in range, and a node that chases.

::: code-group

```csharp [IsInRange.cs]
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

```csharp [Chase.cs]
using Kodama;
using UnityEngine;

[KodamaNode("Chase")]
public sealed partial class Chase : ActionNode
{
    [Port] In<Transform> target;
    [Port] In<float> speed = 3f;
    [Port] In<float> distance = 1.5f;
    [KodamaInject] Transform self;

    protected override Status OnTick()
    {
        var goal = target.Value.position;
        if (Vector3.Distance(self.position, goal) <= distance.Value) return Status.Success;

        self.position = Vector3.MoveTowards(self.position, goal, speed.Value * Time.deltaTime);
        return Status.Running;
    }
}
```

:::

`ScriptFunction` is a condition that returns true or false. Call it in the expression of an `if` attribute.

Put the player into the Blackboard from `Enemy.cs`.

::: code-group

```csharp{7-8,13} [Enemy.cs]
using Kodama;
using UnityEngine;

[RequireComponent(typeof(KodamaRunner))]
public sealed class Enemy : MonoBehaviour
{
    [SerializeField] Transform player;

    void Awake()
    {
        var runner = GetComponent<KodamaRunner>();
        runner.InjectTable.Add(transform);
        runner.Blackboard.Set("player", player);
    }
}
```

:::

In the Inspector, set `Player` of the `Enemy` component to `Player`.

Add chasing to the tree: chase while in range, patrol while out of range.

::: code-group

```xml{4-9,15-17} [Enemy.kodama.xml]
<Kodama>
  <Tree id="Enemy">
    <KeepRunningUntilFailure>
      <ForceSuccess>
        <Fallback>
          <While if="IsInRange(target: player, range: 6.0)">
            <Chase target="{player}"/>
          </While>
          <While if="!IsInRange(target: player, range: 6.0)">
            <Sequence>
              <PickPatrolPoint center="0,1,0" goal="{goal}"/>
              <MoveTo goal="{goal}"/>
              <Sleep milliseconds="1000"/>
            </Sequence>
          </While>
        </Fallback>
      </ForceSuccess>
    </KeepRunningUntilFailure>
  </Tree>
</Kodama>
```

:::

- `While`: repeats its child while the condition is true. When it becomes false, it halts the child even if it is `Running`, and returns `Failure`
- `Fallback`: tries its children from top to bottom and finishes on the first `Success`. Moves to the next child on `Failure`
- `ForceSuccess`: returns `Success` even if its child fails. Used here so that `KeepRunningUntilFailure` does not stop

Inside an expression, write `player` without the braces.

Press Play and move `Player` in the Scene view. The enemy chases when it is close, and goes back to patrolling when it is far.

::: tip
`While` checks its condition again every time, so it switches immediately even in the middle of a move. `If` checks its condition only once, when it is entered.
:::

## Step 6: Attack

Write a node that attacks. Here it only prints a log.

::: code-group

```csharp [Attack.cs]
using Kodama;
using UnityEngine;

[KodamaNode("Attack")]
public sealed partial class Attack : SyncActionNode
{
    [Port] In<Transform> target;
    [KodamaInject] Transform self;

    public override NodeResult Tick()
    {
        self.LookAt(target.Value);
        Debug.Log("Attack");
        return NodeResult.Success;
    }
}
```

:::

After the chase, add the attack and a one-second wait.

::: code-group

```xml{7,9-11} [Enemy.kodama.xml]
<Kodama>
  <Tree id="Enemy">
    <KeepRunningUntilFailure>
      <ForceSuccess>
        <Fallback>
          <While if="IsInRange(target: player, range: 6.0)">
            <Sequence>
              <Chase target="{player}"/>
              <Attack target="{player}"/>
              <Sleep milliseconds="1000"/>
            </Sequence>
          </While>
          <While if="!IsInRange(target: player, range: 6.0)">
            <Sequence>
              <PickPatrolPoint center="0,1,0" goal="{goal}"/>
              <MoveTo goal="{goal}"/>
              <Sleep milliseconds="1000"/>
            </Sequence>
          </While>
        </Fallback>
      </ForceSuccess>
    </KeepRunningUntilFailure>
  </Tree>
</Kodama>
```

:::

`Chase` returns `Success` when the distance to the player is `distance` (default `1.5`) or less. `Sequence` then moves on to `Attack`.

Press Play and move `Player` close. The enemy catches up, and `Attack` appears in the Console about once a second.

The enemy AI is now complete.

## Step 7: Split into SubTrees

Move combat and patrol into their own trees, and call them with `SubTree`.

::: code-group

```xml{7,10} [Enemy.kodama.xml]
<Kodama>
  <Tree id="Enemy">
    <KeepRunningUntilFailure>
      <ForceSuccess>
        <Fallback>
          <While if="IsInRange(target: player, range: 6.0)">
            <SubTree id="Combat" target="{player}"/>
          </While>
          <While if="!IsInRange(target: player, range: 6.0)">
            <SubTree id="Patrol" center="0,1,0" speed="2"/>
          </While>
        </Fallback>
      </ForceSuccess>
    </KeepRunningUntilFailure>
  </Tree>
</Kodama>
```

```xml [Combat.kodama.xml]
<Kodama>
  <Tree id="Combat">
    <Sequence>
      <Chase target="{target}"/>
      <Attack target="{target}"/>
      <Sleep milliseconds="1000"/>
    </Sequence>
  </Tree>
</Kodama>
```

```xml [Patrol.kodama.xml]
<Kodama>
  <Tree id="Patrol">
    <Sequence>
      <PickPatrolPoint center="{center}" goal="{goal}"/>
      <MoveTo goal="{goal}" speed="{speed}"/>
      <Sleep milliseconds="1000"/>
    </Sequence>
  </Tree>
</Kodama>
```

:::

- `id` of `SubTree` is the `id` of the `<Tree>` to call. Files are found automatically, so the settings of `KodamaRunner` stay the same
- Blackboard keys are separate for each call of a tree. Pass what it needs as arguments
- `target="{player}"` connects a key, and `speed="2"` passes a value

It behaves the same as Step 6. Other enemies can call `Patrol` with a different `center` and `speed`.

## Step 8: Debug

### Watch the running tree

1. Right-click `Enemy.kodama.xml` and choose `Open in Kodama Graph`
2. Press Play and select `Enemy` in the Hierarchy

`Running` nodes are yellow, `Success` is green, and `Failure` is red. Double-click a `SubTree` to open it.

You can also edit the tree here. See [Graph editor](../reference/graph-editor.md).

### Fix errors in definitions

Definition files are checked when you save them. For example, if you misspell `goal` of `MoveTo` in `Patrol.kodama.xml` as `gaol`, the Console shows the file, line and column.

```
Assets/Patrol.kodama.xml:5:7: <MoveTo> has no port 'gaol'
```

All messages are listed in [Errors](../reference/errors.md).

## Next steps

- [Built-in nodes](../reference/builtin-nodes.md): the nodes you can use
- [Writing nodes](../reference/custom-nodes.md): cleaning up when halted, nodes with children
- [Script](../reference/script.md): write conditions and assignments directly in definition files
- [Running](../reference/running.md): run many enemies together
