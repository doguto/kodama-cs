# Running

English | [日本語](running_ja.md)

| Method | Use |
| --- | --- |
| `KodamaRunner` | One tree per GameObject. Just add the component |
| `KodamaTickGroup` | Many agents, ticked together from one `Update` |
| Calling `Tree.Tick()` yourself | To control the tick interval or order |

## KodamaRunner

| Inspector | Content |
| --- | --- |
| `Asset` | Definition file |
| `Tree Id` | Id of the entry tree |
| `Ignore Time Scale` | Time for `Sleep`, `Timeout`, etc. advances regardless of `Time.timeScale` |

- The tree is created in `Start` and ticked every frame. Fill `InjectTable` and the initial values of `Blackboard` before that (in `Awake`, for example)
- Disabling it halts the running nodes. Enabling it again starts from the beginning. Blackboard values are kept
- A finished tree stays stopped. `runner.Tree.Reset()` starts it over

## Repeating

Wrap a tree that should run forever in `KeepRunningUntilFailure` and `ForceSuccess`.

```xml
<Tree id="Main">
  <KeepRunningUntilFailure>
    <ForceSuccess>
      ...
    </ForceSuccess>
  </KeepRunningUntilFailure>
</Tree>
```

`Repeat`, `Retry` and `While` re-enter the child within the same tick. If the child consists only of leaves that finish at once (`Script`, SyncActionNode, etc.) and the count is infinite, the tick never ends.

## Creating from code

`KodamaBuilder.Build` creates a `TreeTemplate` per kind of tree, and `Instantiate` creates a `Tree` per agent.

```csharp
using Kodama;
using UnityEngine;

public sealed class Guard : MonoBehaviour
{
    [SerializeField] KodamaTreeAsset asset;
    Kodama.Tree tree;

    void Start()
    {
        var template = KodamaBuilder.Build(asset, "Guard");
        tree = template.Instantiate(new Blackboard(), new InjectTable().Add(transform));
    }

    void Update()
    {
        if (tree.Tick() != Status.Running) tree.Reset();
    }

    void OnDestroy() => tree.Halt();
}
```

- Analysis and optimization happen only in the first `Build`. Later calls return the same `TreeTemplate`. If it is heavy, call it while loading
- `Tree` collides with `UnityEngine.Tree`, so write `Kodama.Tree`

| Method | Behavior |
| --- | --- |
| `Tick()` | Advances once. Returns `Running`, `Success` or `Failure`, and `Idle` after the tree has finished |
| `Reset()` | Restarts from the beginning. Halts first if running |
| `Halt()` | Halts running nodes (ActionNode's `OnHalt()`) and stops |

## KodamaTickGroup

`Add` a tree created with `Instantiate`, and it is ticked every frame in the order added.

```csharp
group.Add(tree);

// Before destroying the GameObject
group.Remove(tree);
tree.Halt();
```

- `Remove` does not halt. Also call `Halt` to stop the tree
- A tree added during a tick runs from the next frame

## XML that is not an asset

Pass downloaded files and the like to `Build` as text.

```csharp
var template = KodamaBuilder.Build(new[] { new KodamaSource("enemy.xml", text) }, "Enemy");
```

- Also pass every file whose trees are called with SubTree
- It rebuilds on every call, so keep the `TreeTemplate` yourself

## One ActionNode per tick

At most one ActionNode has `OnTick()` called per tick. When an ActionNode returns `Success` and execution moves to the next ActionNode, the next one starts on the next tick. This keeps the work per tick even.

SyncActionNode, `Script`, `AlwaysSuccess` and `AlwaysFailure` are not counted. Children of `Parallel` and `ParallelAll` are counted per child.

## Exceptions

Exceptions thrown by nodes propagate out of `Tick()` as is. With `KodamaRunner` and `KodamaTickGroup` they appear in the Console, and other trees keep running. The tree that threw is also ticked from the same place on the next frame, so to stop it, catch the exception in the node and return `Failure`.
