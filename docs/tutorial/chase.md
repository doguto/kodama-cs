# Chasing the player

When the player comes close, stop patrolling and chase. When the player leaves, go back to patrolling.

## Add the player

Add `3D Object > Sphere`, name it `Player`, and set Position to `(12, 1, 0)`.

To give it to the guard, put it in the Blackboard in `Guard.cs`.

::: code-group

```csharp [Guard.cs]
using Kodama;
using UnityEngine;

[RequireComponent(typeof(KodamaRunner))]
public sealed class Guard : MonoBehaviour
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

In the Inspector, set `Player` of `Guard` to `Player`.

## Write a condition

::: code-group

```csharp [CanSee.cs]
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

A `ScriptFunction` is a condition that returns true or false. It is not written as an element, but called in expressions such as the `if` attribute.

## Switch between them

::: code-group

```xml [Guard.kodama.xml]
<Kodama>
  <Tree id="Guard">
    <KeepRunningUntilFailure>
      <ForceSuccess>
        <Fallback>
          <While if="CanSee(target: player, range: 6.0)">
            <Chase target="{player}"/>
          </While>
          <While if="!CanSee(target: player, range: 6.0)">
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

- `Fallback`: tries its children in order and finishes on the first `Success`. On `Failure` it moves to the next child
- `While`: repeats its child while the condition is true. When the condition becomes false it returns `Failure`, **halting the child even in the middle of `Running`**

Keys have no braces inside expressions. `player` is the key itself.

Press Play and move `Player` toward and away from the guard in the Scene view. The guard switches between chasing and patrolling.

## How it works

When the player comes close during a patrol:

1. The condition of the second `While` becomes false. `MoveTo` is halted partway, and `While` returns `Failure`
2. `Fallback` has no more children, so it returns `Failure`. `ForceSuccess` turns that into `Success`
3. On the next tick, `KeepRunningUntilFailure` starts over
4. The condition of the first `While` is true, so the guard chases

If you used `If` instead of `While`, the condition would be evaluated only once, on entry, and later changes would go unnoticed. **Put conditions you want to keep watching in `While`.**

::: tip
If a node needs cleanup when it is halted, such as stopping a `NavMeshAgent` or resetting an animation, write it in `OnHalt()` of the `ActionNode`.
:::
