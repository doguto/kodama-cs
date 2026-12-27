# ノード

[English](nodes.md) | 日本語

自作できるのは5種類. `partial` クラスに `[KodamaNode("名前")]` を付けると、定義ファイルでその名前で書ける. 登録のコードは不要.

| 基底クラス | 子 | 定義ファイルでの書き方 | 用途 |
| --- | --- | --- | --- |
| `ActionNode` | なし | 要素 | 何 tick かかけて行う仕事 |
| `SyncActionNode` | なし | 要素 | すぐ終わる仕事 |
| `ScriptFunction` | なし | 式の中で呼ぶ | 条件 |
| `DecoratorNode` | 1つ | 要素 | 子1つの実行の仕方を変える |
| `ControlNode` | 1つ以上 | 要素 | 子の選び方・順番を決める |

名前はプロジェクト全体で一意.

## ActionNode

```csharp
using Kodama;
using UnityEngine;
using UnityEngine.AI;

[KodamaNode("MoveTo")]
public sealed partial class MoveTo : ActionNode
{
    [Port] In<Vector3> goal;
    [KodamaInject] NavMeshAgent agent;

    protected override void OnStart() => agent.SetDestination(goal.Value);

    protected override Status OnTick()
        => agent.pathPending || agent.remainingDistance > agent.stoppingDistance ? Status.Running : Status.Success;

    protected override void OnHalt() => agent.ResetPath();
}
```

- `OnStart()`: Running でない状態から入ったとき、`OnTick()` の前に1回
- `OnTick()`: `Running`・`Success`・`Failure` のいずれかを返す. `Running` なら次の tick にまた呼ばれる
- `OnHalt()`: `Running` の途中で `Timeout`・`While` などに中断されたとき
- `OnTick()` を呼ばれる ActionNode は 1 tick に1つまで. 詳細は [running_ja.md](running_ja.md#1-tick-に-actionnode-は1つ)

## SyncActionNode

`Running` を返さない葉. 1 tick に1つの制限を受けず、前後の葉と同じ tick で実行される.

```csharp
using Kodama;
using UnityEngine;

[KodamaNode("PickPatrolPoint")]
public sealed partial class PickPatrolPoint : SyncActionNode
{
    [Port] In<float> radius = 10f;
    [Port] Out<Vector3> goal;
    [KodamaInject] Transform self;

    public override NodeResult Tick()
    {
        var offset = Random.insideUnitCircle * radius.Value;
        goal.Set(self.position + new Vector3(offset.x, 0, offset.y));
        return NodeResult.Success;
    }
}
```

## ScriptFunction

真偽値を返す条件. ポートは `In` のみで、副作用を持たせない.

```csharp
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

要素としては書けず、`If`・`While` などの式の中で `名前(ポート: 値, ...)` として呼ぶ.

```xml
<While if="CanSee(target: player, range: 15.0)"> ... </While>
```

## [KodamaInject]

`NavMeshAgent` のような個体ごとのオブジェクトを受け取るフィールド. `InjectTable` に足したものが、ツリーを作るときに型で引かれて入る.

```csharp
runner.InjectTable
    .Add(GetComponent<NavMeshAgent>())
    .Add(transform);
```

- 型は完全一致. 基底クラスやインターフェースのフィールドに渡すなら `Add<IWeapon>(weapon)` と型を書く
- 同じ型は1つまで
- 足りなければ、ツリーを作るときにノード名・フィールド名・型の付いたエラー

## 時刻

`Context.Now` で tick の時刻（秒、`double`）を取得. 同じ tick の中では同じ値. `Timeout`・`Delay`・`Sleep` も同じ時計を使う.

```csharp
protected override void OnStart() => deadline = Context.Now + 2;
```

`Context` はコンストラクタの中では使えない.

## DecoratorNode と ControlNode

子の実行の仕方を変えるノード. 組み込み（[builtin_nodes_ja.md](builtin_nodes_ja.md)）で足りない場合のみ.

再帰呼び出しはせず、子に入るか・終わるかを戻り値で返す.

| 戻り値 | 意味 |
| --- | --- |
| `EnterChild()`（ControlNode は `EnterChild(position)`） | 子に入る. 子が終わると `Next(Status)` が呼ばれる |
| `NodeResult.Success`・`NodeResult.Failure` | 自分がその結果で終わる |
| `NodeResult.Running` | 留まり、次の tick にまた `Tick()` |

```csharp
using Kodama;

// 終わってから seconds 秒は入り直さない
[KodamaNode("Cooldown")]
public sealed partial class Cooldown : DecoratorNode
{
    [Port] In<double> seconds;
    double readyAt;

    public override NodeResult Tick() => Context.Now < readyAt ? NodeResult.Failure : EnterChild();

    public override NodeResult Next(Status child)
    {
        readyAt = Context.Now + seconds.Value;
        return (NodeResult)child;
    }
}

// 子をランダムな位置から順に試し、最初に Success した子で終わる
[KodamaNode("RandomStartFallback")]
public sealed partial class RandomStartFallback : ControlNode
{
    int position;
    int tried;

    public override NodeResult Tick()
    {
        position = UnityEngine.Random.Range(0, ChildCount);
        tried = 0;
        return EnterChild(position);
    }

    public override NodeResult Next(Status child)
    {
        if (child == Status.Success || ++tried == ChildCount) return (NodeResult)child;
        position = (position + 1) % ChildCount;
        return EnterChild(position);
    }
}
```

`Next` を上書きしなければ、子の結果がそのまま自分の結果になる.

子が `Running` の間も条件を見張るなら `Check()` を上書き. 毎 tick 子より先に呼ばれ、`Running` 以外を返すと子を中断してその Status で終わる.

```csharp
using Kodama;

[KodamaNode("StopWhen")]
public sealed partial class StopWhen : DecoratorNode
{
    [Port] In<bool> stop;

    public override NodeResult Tick() => stop.Value ? NodeResult.Failure : EnterChild();
    public override Status Check() => stop.Value ? Status.Failure : Status.Running;
}
```

- `Check()` を上書きしたノードは、`Tick()`・`Next()` で `NodeResult.Running` を返せない
- `Halt()` を上書きすると、中断されたときに状態を戻せる
