# Patrolling

Instead of fixed points, pick a random destination each time. The Blackboard carries the chosen point to the next node.

## A node that picks a destination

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

- `Out<Vector3>`: a port that writes a value out of the node
- `SyncActionNode`: the base class for nodes that finish at once. They cannot return `Running`

Use `ActionNode` for work that takes many frames, like `MoveTo`, and `SyncActionNode` for work that finishes immediately.

## Pass the value

::: code-group

```xml [Guard.kodama.xml]
<Kodama>
  <Tree id="Guard">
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

Braces, as in `{goal}`, make it a **Blackboard** key instead of a value. The Blackboard is a table of keys and values, one per agent.

1. `PickPatrolPoint` writes the chosen point to the key `goal`
2. `MoveTo` reads its destination from the key `goal`

Press Play, and the guard walks around at random.

::: tip
The type of a key comes from the ports, and is checked on import. If you also connect `goal` to an `In<float>` port, for example, an error appears in the Console before you press Play.
:::
