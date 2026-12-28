# Running

| Method | Use |
| --- | --- |
| [`KodamaRunner`](#kodamarunner) | One tree per GameObject. Just add the component |
| [`KodamaTickGroup`](#kodamatickgroup) | Many agents, ticked together from one `Update` |
| [Calling `Tree.Tick()` yourself](#creating-from-code) | To control the tick interval or order |

## KodamaRunner

| Inspector | Content |
| --- | --- |
| `Asset` | Definition file |
| `Tree Id` | Id of the entry tree |
| `Ignore Time Scale` | Time for `Sleep`, `Timeout` and so on advances regardless of `Time.timeScale` |

| Unity event | Behavior |
| --- | --- |
| `Start` | Creates the tree |
| `Update` | Ticks once |
| `OnDisable` | Halts the running nodes |
| `OnEnable` | Starts over. Blackboard values are kept |

- Fill `InjectTable` and the initial values of `Blackboard` before `Start`, in `Awake` for example
- `runner.Tree` is null until the tree is created
- A finished tree stays stopped. `runner.Tree.Reset()` starts it over

## Repeating

Wrap a tree that should run forever in `KeepRunningUntilFailure` and `ForceSuccess`. It starts over on the next tick regardless of the result.

```xml
<KeepRunningUntilFailure>
  <ForceSuccess>
    <SubTree id="Brain"/>
  </ForceSuccess>
</KeepRunningUntilFailure>
```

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

- Analysis and optimization happen only in the first `Build` for each asset and tree id. Later calls return the same `TreeTemplate`. If it is heavy, call it while loading
- It does not matter how you get the asset: a direct reference, Resources or Addressables
- `Tree` collides with `UnityEngine.Tree`, so write `Kodama.Tree`

| Member of `Tree` | Behavior |
| --- | --- |
| `Status Tick()` | Advances once. `Idle` after the tree has finished |
| `void Reset()` | Starts over, halting first if running. Blackboard values are kept |
| `void Halt()` | Halts the running nodes and stops. `Reset()` to start again |
| `bool IsRunning` | True unless finished. Also true right after creation and `Reset()` |

For object pooling, call `Halt()` when returning an agent, and set the Blackboard values again and call `Reset()` when taking one out. Keys do not go back to the initial values of `<Variable>` by themselves.

## KodamaTickGroup

`Add` a tree created with `Instantiate`, and it is ticked every frame in the order added.

```csharp
group.Add(tree);

// Before destroying the GameObject
group.Remove(tree);
tree.Halt();
```

- `Remove` does not halt. Also call `Halt()` to stop the tree
- A tree added during a tick runs from the next frame. A removed tree does not run from that frame on
- If one tree throws an exception, the others continue
- Do not add the tree of a `KodamaRunner`. The runner ticks it too, so it would advance twice per frame

## XML that is not an asset

Pass downloaded files or files in StreamingAssets to `Build` as text.

```csharp
var template = KodamaBuilder.Build(new[] { new KodamaSource("enemy.xml", text) }, "Enemy");
```

- Also pass every file whose trees are called with SubTree. If any are missing, the error lists all of them
- It rebuilds on every call, so keep the `TreeTemplate` yourself
- The first argument of `KodamaSource` is the name shown in errors

## Changes during Play Mode

When you save a definition file during Play Mode, the next `Build` uses the new content. `TreeTemplate`s and `Tree`s already created do not change.
