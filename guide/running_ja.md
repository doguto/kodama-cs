# 実行

[English](running.md) | 日本語

| 方法 | 用途 |
| --- | --- |
| `KodamaRunner` | GameObject ごとに1本. コンポーネントを付けるだけ |
| `KodamaTickGroup` | 多数の個体. 1つの `Update` でまとめて tick |
| `Tree.Tick()` を自分で呼ぶ | tick の間隔や順番を自分で決めたいとき |

## KodamaRunner

| インスペクター | 内容 |
| --- | --- |
| `Asset` | 定義ファイル |
| `Tree Id` | 入口のツリーの id |
| `Ignore Time Scale` | `Sleep`・`Timeout` などの時間を `Time.timeScale` に関係なく進める |

- ツリーは `Start` で作られ、毎フレーム tick される. `InjectTable` と `Blackboard` の初期値は、それより前（`Awake` など）に入れる
- 無効にすると実行中のノードを中断. 有効に戻すと最初から始まる. Blackboard の値は残る
- 終わったツリーは止まったまま. `runner.Tree.Reset()` で最初から

## 繰り返し

ずっと動かすツリーは、`KeepRunningUntilFailure` と `ForceSuccess` で囲む.

```xml
<Tree id="Main">
  <KeepRunningUntilFailure>
    <ForceSuccess>
      ...
    </ForceSuccess>
  </KeepRunningUntilFailure>
</Tree>
```

`Repeat`・`Retry`・`While` は同じ tick の中で子に入り直す. 子がすぐ終わる葉（`Script`・SyncActionNode など）だけだと、回数が無限のときに tick が終わらなくなるので注意.

## コードから作る

`KodamaBuilder.Build` でツリーの種類ごとに `TreeTemplate` を作り、`Instantiate` で個体ごとの `Tree` を作る.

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

- 解析と最適化は `Build` の初回だけ. 2回目からは同じ `TreeTemplate` が返る. 重ければロード中に呼んでおく
- `Tree` は `UnityEngine.Tree` と名前が重なるので、`Kodama.Tree` と書く

| メソッド | 動き |
| --- | --- |
| `Tick()` | 1回分進める. `Running`・`Success`・`Failure` を返す. 終わったあとは `Idle` |
| `Reset()` | 最初から始め直す. 実行中なら中断してから |
| `Halt()` | 実行中のノードを中断（ActionNode の `OnHalt()`）して止める |

## KodamaTickGroup

`Instantiate` で作ったツリーを `Add` すると、毎フレーム、足した順に tick する.

```csharp
group.Add(tree);

// GameObject を破棄する前に
group.Remove(tree);
tree.Halt();
```

- `Remove` は中断しない. 止めるなら `Halt` も呼ぶ
- tick 中に足したツリーは、次のフレームから動く

## アセット以外の XML

ダウンロードしたものなどは、テキストで `Build` に渡す.

```csharp
var template = KodamaBuilder.Build(new[] { new KodamaSource("enemy.xml", text) }, "Enemy");
```

- SubTree で呼ぶツリーのファイルもすべて渡す
- 呼ぶたびに作り直すので、`TreeTemplate` は自分で持っておく

## 1 tick に ActionNode は1つ

`OnTick()` を呼ばれる ActionNode は 1 tick に1つまで. ActionNode が `Success` を返して次の ActionNode に進む場合、次の ActionNode は次の tick に開始. tick ごとの仕事量を揃えるため.

SyncActionNode と、`Script`・`AlwaysSuccess`・`AlwaysFailure` は数えない. `Parallel`・`ParallelAll` の子は子ごとに数える.

## 例外

ノードが投げた例外は `Tick()` の外へそのまま伝播. `KodamaRunner`・`KodamaTickGroup` では Console に出て、ほかのツリーは動き続ける. 例外を投げたツリーも次のフレームに同じ所から tick されるので、止めるならノードの中で捕まえて `Failure` を返す.
