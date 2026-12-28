# Your first tree

In this tutorial you build a guard that patrols, and chases and shoots the player on sight. The first tree only walks back and forth between two points.

## Install

Unity 6000.0 or later is required.

In the Package Manager, choose `Install package from git URL...` and enter:

```
https://github.com/doguto/kodama-cs.git?path=/Packages/com.doguto.kodama#v0.3.0
```

- The part after `#` is a version tag. Without it you get the latest `main`
- If your code is in an assembly definition, add a reference to `Kodama`

## Set up the scene

1. Add `3D Object > Plane` at Position `(0, 0, 0)`
2. Add `3D Object > Capsule`, name it `Guard`, and set Position to `(0, 1, 0)`

## Write a node

Write a leaf of the tree: a node that walks to a destination.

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
- `[KodamaInject]`: an object that belongs to each agent. You pass this guard's `Transform` later
- `OnTick()`: called every frame. `Running` until it arrives, then `Success`

## Write a tree

Trees are written in XML. Save this as `Assets/Guard.kodama.xml`.

::: code-group

```xml [Guard.kodama.xml]
<Kodama>
  <Tree id="Guard">
    <Sequence>
      <MoveTo goal="3,1,0"/>
      <Sleep milliseconds="1000"/>
      <MoveTo goal="-3,1,0"/>
      <Sleep milliseconds="1000"/>
    </Sequence>
  </Tree>
</Kodama>
```

:::

`Sequence` is a built-in node that runs its children from top to bottom. `Sleep` is a built-in node that just waits.

When you save and return to Unity, the file is checked, and errors appear in the Console with their location.

## Run it

::: code-group

```csharp [Guard.cs]
using Kodama;
using UnityEngine;

[RequireComponent(typeof(KodamaRunner))]
public sealed class Guard : MonoBehaviour
{
    void Awake()
    {
        var runner = GetComponent<KodamaRunner>();
        runner.InjectTable.Add(transform);
    }
}
```

:::

An object added to `InjectTable` goes into the `[KodamaInject]` fields of the same type. `KodamaRunner` creates the tree in `Start`, so add it before that, in `Awake`.

1. Add the `Guard` component to the `Guard` GameObject. `KodamaRunner` is added with it
2. On `KodamaRunner`, set `Asset` to `Guard.kodama.xml` and `Tree Id` to `Guard`
3. Play

The guard walks right, waits one second, walks left, waits one second, and stops.

## Repeat

When all children of the `Sequence` succeed, the tree also finishes with `Success`. A finished tree does nothing.

To keep walking, wrap it in `KeepRunningUntilFailure`. Each time the child finishes with `Success`, this node starts it over on the next tick.

::: code-group

```xml [Guard.kodama.xml]
<Kodama>
  <Tree id="Guard">
    <KeepRunningUntilFailure>
      <Sequence>
        <MoveTo goal="3,1,0"/>
        <Sleep milliseconds="1000"/>
        <MoveTo goal="-3,1,0"/>
        <Sleep milliseconds="1000"/>
      </Sequence>
    </KeepRunningUntilFailure>
  </Tree>
</Kodama>
```

:::

## How to read a tree

`KodamaRunner` advances the tree once per frame. One advance is called a **tick**. A ticked node returns one of these:

| Result | Meaning |
| --- | --- |
| `Running` | Still in progress. Continues on the next tick |
| `Success` | Finished successfully |
| `Failure` | Finished with a failure |

The parent looks at the child's result and decides what to do next. `Sequence` moves to the next child on `Success`, and finishes on `Failure`.
