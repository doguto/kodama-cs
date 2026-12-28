# Spawning many

`KodamaRunner` has an `Update` per GameObject. To run many agents, tick them together from one `Update` with `KodamaTickGroup`.

## Prepare a prefab

1. Drag `Guard` to the Project window to make a prefab, and delete the one in the scene
2. Remove the `Guard` and `KodamaRunner` components from the prefab

## Spawn and despawn

::: code-group

```csharp [GuardSpawner.cs]
using System.Collections.Generic;
using Kodama;
using UnityEngine;

[RequireComponent(typeof(KodamaTickGroup))]
public sealed class GuardSpawner : MonoBehaviour
{
    [SerializeField] KodamaTreeAsset asset;
    [SerializeField] Transform prefab;
    [SerializeField] Transform player;

    readonly Dictionary<Transform, Kodama.Tree> trees = new Dictionary<Transform, Kodama.Tree>();
    KodamaTickGroup group;
    TreeTemplate template;

    void Awake()
    {
        group = GetComponent<KodamaTickGroup>();
        template = KodamaBuilder.Build(asset, "Guard");
    }

    void Start()
    {
        for (var i = 0; i < 100; i++)
        {
            Spawn(new Vector3(Random.Range(-20, 20), 1, Random.Range(-20, 20)));
        }
    }

    public Transform Spawn(Vector3 position)
    {
        var guard = Instantiate(prefab, position, Quaternion.identity);
        var blackboard = new Blackboard();
        blackboard.Set("player", player);

        var tree = template.Instantiate(blackboard, new InjectTable().Add(guard));
        trees.Add(guard, tree);
        group.Add(tree);
        return guard;
    }

    public void Despawn(Transform guard)
    {
        trees.Remove(guard, out var tree);
        group.Remove(tree);
        tree.Halt();
        Destroy(guard.gameObject);
    }
}
```

:::

Add `GuardSpawner` to an empty GameObject, set `Asset`, `Prefab` and `Player`, and press Play.

- `KodamaBuilder.Build`: analyzes and optimizes the definition file. All the heavy work is here, and every agent shares the resulting `TreeTemplate`
- `template.Instantiate`: creates the tree of one agent. Each agent needs its own `Blackboard` and `InjectTable`
- `Despawn`: removes the tree from the group and calls `Halt` before destroying, so that it does not keep touching a destroyed GameObject

## Read next

- [Execution model](../reference/execution.md): what happens within a tick, and in what order
- [Built-in nodes](../reference/builtin-nodes.md)
- [Writing nodes](../reference/custom-nodes.md): including nodes with children
