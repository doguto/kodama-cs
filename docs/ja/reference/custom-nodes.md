# ノードを作る

`partial` クラスに `[KodamaNode("名前")]` を付けると、定義ファイルでその名前で書ける. 登録のコードは不要.

| 基底クラス | 子 | 定義ファイルでの書き方 | 用途 |
| --- | --- | --- | --- |
| [`ActionNode`](#actionnode) | なし | 要素 | 何 tick かかけて行う仕事 |
| [`SyncActionNode`](#syncactionnode) | なし | 要素 | すぐ終わる仕事 |
| [`ScriptFunction`](#scriptfunction) | なし | 式の中で呼ぶ | 条件 |
| [`DecoratorNode`](#decoratornode-・-controlnode) | 1つ | 要素 | 子1つの実行の仕方を変える |
| [`ControlNode`](#decoratornode-・-controlnode) | 1つ以上 | 要素 | 子の選び方・順番を決める |

- 名前はプロジェクト全体で一意. 組み込みの名前は使わない
- abstract・ジェネリックのクラスには付けられない
- インスタンスは、ツリーの中の1か所につき、個体ごとに1つ. フィールドに状態を持ってよい
- コンストラクタでは、ポート・`[KodamaInject]`・`Context` はまだ使えない. 初期化は `OnStart()` などで行う

ポートの宣言は[ポートと Blackboard](blackboard.md).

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

| メソッド | 呼ばれるとき |
| --- | --- |
| `void OnStart()` | 入ったとき、最初の `OnTick()` の直前に1回 |
| `Status OnTick()` | tick ごと. `Running` を返すと次の tick にまた呼ばれる. 必須 |
| `void OnHalt()` | `Running` の途中で中断されたとき. 自分で終わったときは呼ばれない |

- 同じノードに入り直すこともあるので、状態は `OnStart()` で初期化する
- 終わったときと中断されたときの両方で後始末が要るなら、`OnTick()` と `OnHalt()` の両方に書く
- 1 tick に実行される ActionNode は1つまで. [実行モデル](execution.md#_1-tick-に-actionnode-は1つ)

## SyncActionNode

`Tick()` を上書きし、`NodeResult.Success` か `NodeResult.Failure` を返す. `Running` は返せない. 前後の葉と同じ tick で実行される.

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

`Evaluate()` で真偽値を返す条件. ポートは `In` のみ.

```csharp
using Kodama;
using UnityEngine;

[KodamaNode("IsInRange")]
public sealed partial class IsInRange : ScriptFunction
{
    [Port] In<Transform> target;
    [Port] In<float> range;
    [KodamaInject] Transform self;

    public override bool Evaluate() => Vector3.Distance(self.position, target.Value.position) < range.Value;
}
```

要素としては書けず、`If`・`While` などの[式の中で呼ぶ](script.md#scriptfunction-の呼び出し).

**副作用を持たせない.** 評価される回数とタイミングは決まっていない. `&&` の右にあれば呼ばれないことも、最適化で消えることもある.

### 評価を省く条件

`While` の実行中の確認は、結果がポートの値だけで決まる `ScriptFunction` なら、値が変わるまで省かれる. 次をすべて満たすと、コンパイル時にそう判断される.

- `Evaluate()` が使うのは、`In` の `Value`・定数・ローカル変数・組み込みの演算子・`System.Math` / `System.MathF` だけ
- クラスに、`Evaluate()` と private なフィールド以外のメンバーがない

`[KodamaInject]`・`Context`・`Transform` などの中身を読むもの（上の `IsInRange` も）は、毎 tick 評価される. どちらでも結果は同じで、違うのは速さだけ.

## [KodamaInject]

`NavMeshAgent` のような個体ごとのオブジェクトを受け取るフィールド. `InjectTable` に足したものが、ツリーを作るときに型で引かれて入る.

```csharp
runner.InjectTable
    .Add(GetComponent<NavMeshAgent>())
    .Add(transform);
```

- 型は完全一致. 基底クラスやインターフェースのフィールドに渡すなら `Add<IWeapon>(weapon)` と型を書く
- 同じ型は1つまで. 2つめは `ArgumentException`
- 渡せるのはクラスのみ. コンポーネントでなくてもよい
- 足りなければ、ツリーを作るときにノード名・フィールド名・型の付いたエラー

## 時刻

`Context.Now` で tick の時刻（秒、`double`）を読む. 組み込みの `Sleep`・`Timeout` と同じ時計.

```csharp
protected override void OnStart() => deadline = Context.Now + 2;
```

## DecoratorNode ・ ControlNode

子の実行の仕方を変えるノード. [組み込み](builtin-nodes.md)で足りない場合のみ.

子を直接は呼ばず、「子に入る」か「終わる」かを戻り値で返す.

| 戻り値 | 意味 |
| --- | --- |
| `EnterChild()`（`ControlNode` は `EnterChild(position)`） | 子に入る. 子が終わると `Next(Status)` が呼ばれる |
| `NodeResult.Success`・`NodeResult.Failure` | 自分がその結果で終わる |
| `NodeResult.Running` | 子に入らずに留まる. 次の tick にまた `Tick()` が呼ばれる |

| メソッド | 呼ばれるとき |
| --- | --- |
| `NodeResult Tick()` | 入ったとき. `NodeResult.Running` で留まった次の tick にも. 必須 |
| `NodeResult Next(Status child)` | 子が終わったとき. `child` は `Success` か `Failure`. 上書きしなければ、子の結果で終わる |
| `Status Check()` | 子の実行中、毎 tick. [下記](#check) |
| `void Halt()` | 中断されたとき. 途中の状態を戻す |

`ControlNode` の子の数は `ChildCount`. `position` は 0 から.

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

`Status` は `(NodeResult)child` で `NodeResult` にできる.

### Check

子が `Running` の間も条件を見張るなら `Check()` を上書きする. 毎 tick、子より先に呼ばれる. `Running` を返せば続行、`Success`・`Failure` を返すと、子を中断してその結果で終わる.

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

- 入った tick では呼ばれない. 入るときの条件は `Tick()` でも確かめる
- `Check()` を上書きしたノードは、`Tick()`・`Next()` で `NodeResult.Running` を返せない
