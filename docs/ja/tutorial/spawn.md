# たくさん出す

`KodamaRunner` は GameObject ごとに `Update` を持つ. 多数の個体を動かすなら、`KodamaTickGroup` で1つの `Update` からまとめて tick する.

## Prefab を用意する

1. `Guard` を Project ウィンドウにドラッグして Prefab にし、シーンのものは消す
2. Prefab から `Guard` と `KodamaRunner` のコンポーネントを外す

## 出す・消す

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

空の GameObject に `GuardSpawner` を付け、`Asset`・`Prefab`・`Player` を指定して Play.

- `KodamaBuilder.Build`: 定義ファイルの解析と最適化. 重い処理はここだけで、結果の `TreeTemplate` を全個体で使い回す
- `template.Instantiate`: 個体ごとのツリーを作る. `Blackboard` と `InjectTable` は個体ごとに用意する
- `Despawn`: 破棄した GameObject を触り続けないように、グループから外して `Halt` してから消す

## 次に読むもの

- [実行モデル](../reference/execution.md): 1 tick の中で何がどの順に起きるか
- [組み込みノード](../reference/builtin-nodes.md)
- [ノードを作る](../reference/custom-nodes.md): 子を持つノードの作り方など
