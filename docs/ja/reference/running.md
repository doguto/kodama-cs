# 実行

| 方法 | 用途 |
| --- | --- |
| [`KodamaRunner`](#kodamarunner) | GameObject ごとに1本. コンポーネントを付けるだけ |
| [`KodamaTickGroup`](#kodamatickgroup) | 多数の個体. 1つの `Update` でまとめて tick |
| [`Tree.Tick()` を自分で呼ぶ](#コードから作る) | tick の間隔や順番を自分で決めたいとき |

## KodamaRunner

| インスペクター | 内容 |
| --- | --- |
| `Asset` | 定義ファイル |
| `Tree Id` | 入口のツリーの id |
| `Ignore Time Scale` | `Sleep`・`Timeout` などの時間を `Time.timeScale` に関係なく進める |
| `Chain Actions` | [`ActionNode` が終わった tick のうちに次の `ActionNode` を始める](execution.md#chain-actions) |

| Unity のイベント | 動き |
| --- | --- |
| `Start` | ツリーを作る |
| `Update` | 1回 tick |
| `OnDisable` | 実行中のノードを中断 |
| `OnEnable` | 最初から始め直す. Blackboard の値は残る |

- `InjectTable` と `Blackboard` の初期値は、`Start` より前（`Awake` など）に入れる
- `runner.Tree` は、ツリーを作るまで null
- 終わったツリーは止まったまま. `runner.Tree.Reset()` で最初から

## 繰り返し

ずっと動かすツリーは、`KeepRunningUntilFailure` と `ForceSuccess` で囲む. 結果に関係なく、次の tick で最初から始まる.

```xml
<KeepRunningUntilFailure>
  <ForceSuccess>
    <SubTree id="Brain"/>
  </ForceSuccess>
</KeepRunningUntilFailure>
```

## コードから作る

`KodamaBuilder.Build` でツリーの種類ごとに `TreeTemplate` を作り、`Instantiate` で個体ごとの `Tree` を作る.

```csharp
using Kodama;
using UnityEngine;

public sealed class Enemy : MonoBehaviour
{
    [SerializeField] KodamaTreeAsset asset;
    Kodama.Tree tree;

    void Start()
    {
        var template = KodamaBuilder.Build(asset, "Enemy");
        tree = template.Instantiate(new Blackboard(), new InjectTable().Add(transform));
    }

    void Update()
    {
        if (tree.Tick() != Status.Running) tree.Reset();
    }

    void OnDestroy() => tree.Halt();
}
```

- 解析と最適化は、アセットとツリーの id ごとに `Build` の初回だけ. 2回目からは同じ `TreeTemplate` が返る. 重ければロード中に呼んでおく
- アセットの取り方は問わない. 直接の参照・Resources・Addressables のどれでもよい
- `Tree` は `UnityEngine.Tree` と名前が重なるので、`Kodama.Tree` と書く

| `Tree` のメンバー | 動き |
| --- | --- |
| `Status Tick()` | 1回分進める. 終わったあとは `Idle` |
| `void Reset()` | 最初から始め直す. 実行中なら中断してから. Blackboard の値は残る |
| `void Halt()` | 実行中のノードを中断して止める. 再開するには `Reset()` |
| `bool IsRunning` | 終わっていなければ true. 作った直後と `Reset()` の直後も true |

オブジェクトプールで使い回すなら、戻すときに `Halt()`、出すときに Blackboard の値を入れ直して `Reset()`. `<Variable>` の初期値には自動で戻らない.

## KodamaTickGroup

`Instantiate` で作ったツリーを `Add` すると、毎フレーム、足した順に tick する.

```csharp
using System.Collections.Generic;
using Kodama;
using UnityEngine;

[RequireComponent(typeof(KodamaTickGroup))]
public sealed class EnemySpawner : MonoBehaviour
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
        template = KodamaBuilder.Build(asset, "Enemy");
    }

    public Transform Spawn(Vector3 position)
    {
        var enemy = Instantiate(prefab, position, Quaternion.identity);
        var blackboard = new Blackboard();
        blackboard.Set("player", player);

        var tree = template.Instantiate(blackboard, new InjectTable().Add(enemy));
        trees.Add(enemy, tree);
        group.Add(tree);
        return enemy;
    }

    public void Despawn(Transform enemy)
    {
        trees.Remove(enemy, out var tree);
        group.Remove(tree);
        tree.Halt();
        Destroy(enemy.gameObject);
    }
}
```

- `Remove` は中断しない. GameObject を破棄するときは、外して `Halt()` してから
- Prefab に `KodamaRunner` は付けない. `KodamaRunner` のツリーを `Add` すると、1フレームに2回進む
- tick 中に足したツリーは次のフレームから動く. 外したツリーはそのフレームから動かない
- 1つのツリーが例外を投げても、残りのツリーは続ける

## アセット以外の XML

ダウンロードしたものや StreamingAssets のものは、テキストで `Build` に渡す.

```csharp
var template = KodamaBuilder.Build(new[] { new KodamaSource("enemy.xml", text) }, "Enemy");
```

- SubTree で呼ぶツリーのファイルもすべて渡す. 足りないツリーは、すべて並べてエラーになる
- 呼ぶたびに作り直すので、`TreeTemplate` は自分で持っておく
- `KodamaSource` の1つめの引数は、エラーに出す名前

## Play 中の変更

Play 中に定義ファイルを保存すると、次の `Build` から新しい内容になる. すでに作った `TreeTemplate` と `Tree` は変わらない.
