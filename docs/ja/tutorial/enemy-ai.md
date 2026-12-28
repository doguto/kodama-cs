# 敵AIを作る

簡単な敵AIを1つ、段階的に実装する. 敵はふだん巡回し、プレイヤーが近づくと追跡して攻撃する.

先に[インストール](./installation.md)を済ませておく.

## Step 1: シーンを用意する

`3D Object` から次の3つを置く.

| 種類 | 名前 | Position | Scale |
| --- | --- | --- | --- |
| Plane | `Floor` | `(0, 0, 0)` | `(3, 1, 3)` |
| Capsule | `Enemy` | `(0, 1, 0)` | `(1, 1, 1)` |
| Sphere | `Player` | `(12, 1, 0)` | `(1, 1, 1)` |

## Step 2: ツリーを設計する

完成形は次のツリー.

```
Fallback
├── While: プレイヤーが範囲内
│   └── Sequence
│       ├── Chase             プレイヤーを追跡
│       ├── Attack            攻撃
│       └── Sleep             1秒待つ
└── While: プレイヤーが範囲外
    └── Sequence
        ├── PickPatrolPoint   巡回先を選ぶ
        ├── MoveTo            巡回先へ移動
        └── Sleep             1秒待つ
```

`Fallback`・`While`・`Sequence`・`Sleep` は組み込みノード. 残りの `MoveTo`・`PickPatrolPoint`・`Chase`・`Attack` と、範囲の判定を C# で書く.

## Step 3: 移動する

指定した位置へ移動するノードを書く.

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

- `[KodamaNode("MoveTo")]`: 定義ファイルから `<MoveTo>` と書けるようになる. コードを生成するので、クラスは `partial` にする
- `[Port]`: 定義ファイルから受け取る値. `speed` は省略すると `2`
- `[KodamaInject]`: 個体ごとのオブジェクト. 敵の `Transform` を後で渡す
- `OnTick()`: 毎フレーム呼ばれる. 着くまでは `Running`、着いたら `Success` を返す

ツリーは XML で書く. `Assets/Enemy.kodama.xml` として保存する.

::: code-group

```xml [Enemy.kodama.xml]
<Kodama>
  <Tree id="Enemy">
    <MoveTo goal="3,1,0"/>
  </Tree>
</Kodama>
```

:::

敵に付けるコンポーネントを書く.

::: code-group

```csharp [Enemy.cs]
using Kodama;
using UnityEngine;

[RequireComponent(typeof(KodamaRunner))]
public sealed class Enemy : MonoBehaviour
{
    void Awake()
    {
        var runner = GetComponent<KodamaRunner>();
        runner.InjectTable.Add(transform);
    }
}
```

:::

`KodamaRunner` は `Start` でツリーを作り、毎フレーム実行するコンポーネント. `InjectTable` に足したオブジェクトは、型の合う `[KodamaInject]` のフィールドに入る. ツリーができる前の `Awake` で足しておく.

1. `Enemy` に `Enemy` コンポーネントを付ける. `KodamaRunner` も一緒に付く
2. `KodamaRunner` の `Asset` に `Enemy.kodama.xml`、`Tree Id` に `Enemy` を指定
3. Play

敵が `(3, 1, 0)` まで移動して止まる.

## Step 4: 巡回する

巡回先をランダムに選ぶノードを足す.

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

- `Out<Vector3>`: 値を書き出すポート
- `SyncActionNode`: その場で終わるノードの基底クラス. `MoveTo` のように何フレームもかかるものは `ActionNode` にする

ツリーを、巡回先を選ぶ → 移動する → 1秒待つ、の繰り返しに変える.

::: code-group

```xml{3-9} [Enemy.kodama.xml]
<Kodama>
  <Tree id="Enemy">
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

- `Sequence`: 子を上から順に実行する. 子が `Failure` を返したらそこで終わる
- `KeepRunningUntilFailure`: 子が `Success` で終わるたびに、最初からやり直す
- `{goal}`: **Blackboard** のキー. Blackboard は個体ごとに持つキーと値の表で、`PickPatrolPoint` が書いた位置を `MoveTo` が読む

Play すると、敵が原点の周りを巡回する.

## Step 5: 追跡する

プレイヤーが範囲内にいるかの条件と、追跡するノードを書く.

::: code-group

```csharp [IsInRange.cs]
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

```csharp [Chase.cs]
using Kodama;
using UnityEngine;

[KodamaNode("Chase")]
public sealed partial class Chase : ActionNode
{
    [Port] In<Transform> target;
    [Port] In<float> speed = 3f;
    [Port] In<float> distance = 1.5f;
    [KodamaInject] Transform self;

    protected override Status OnTick()
    {
        var goal = target.Value.position;
        if (Vector3.Distance(self.position, goal) <= distance.Value) return Status.Success;

        self.position = Vector3.MoveTowards(self.position, goal, speed.Value * Time.deltaTime);
        return Status.Running;
    }
}
```

:::

`ScriptFunction` は真偽値を返す条件. `if` 属性の式の中で呼ぶ.

プレイヤーは `Enemy.cs` から Blackboard に入れる.

::: code-group

```csharp{7-8,13} [Enemy.cs]
using Kodama;
using UnityEngine;

[RequireComponent(typeof(KodamaRunner))]
public sealed class Enemy : MonoBehaviour
{
    [SerializeField] Transform player;

    void Awake()
    {
        var runner = GetComponent<KodamaRunner>();
        runner.InjectTable.Add(transform);
        runner.Blackboard.Set("player", player);
    }
}
```

:::

インスペクターで、`Enemy` コンポーネントの `Player` に `Player` を指定する.

ツリーに追跡を足し、範囲内なら追跡、範囲外なら巡回に切り替える.

::: code-group

```xml{4-9,15-17} [Enemy.kodama.xml]
<Kodama>
  <Tree id="Enemy">
    <KeepRunningUntilFailure>
      <ForceSuccess>
        <Fallback>
          <While if="IsInRange(target: player, range: 6.0)">
            <Chase target="{player}"/>
          </While>
          <While if="!IsInRange(target: player, range: 6.0)">
            <Sequence>
              <PickPatrolPoint center="0,1,0" goal="{goal}"/>
              <MoveTo goal="{goal}"/>
              <Sleep milliseconds="1000"/>
            </Sequence>
          </While>
        </Fallback>
      </ForceSuccess>
    </KeepRunningUntilFailure>
  </Tree>
</Kodama>
```

:::

- `While`: 条件が真の間、子を繰り返す. 偽になると、子が `Running` でも中断して `Failure` を返す
- `Fallback`: 子を上から順に試し、`Success` した子で終わる. `Failure` なら次の子へ進む
- `ForceSuccess`: 子が `Failure` でも `Success` を返す. `KeepRunningUntilFailure` を止めないために使う

`{player}` の波括弧は、式の中では付けない.

Play して、Scene ビューで `Player` を敵に近づけると追跡し、離すと巡回に戻る.

::: tip
`While` は条件を毎回見直すので、移動の途中でもすぐに切り替わる. `If` が条件を見るのは、入ったときの1回だけ.
:::

## Step 6: 攻撃する

攻撃するノードを書く. ここではログを出すだけにする.

::: code-group

```csharp [Attack.cs]
using Kodama;
using UnityEngine;

[KodamaNode("Attack")]
public sealed partial class Attack : SyncActionNode
{
    [Port] In<Transform> target;
    [KodamaInject] Transform self;

    public override NodeResult Tick()
    {
        self.LookAt(target.Value);
        Debug.Log("Attack");
        return NodeResult.Success;
    }
}
```

:::

追跡の後に、攻撃と1秒の待ちを足す.

::: code-group

```xml{7,9-11} [Enemy.kodama.xml]
<Kodama>
  <Tree id="Enemy">
    <KeepRunningUntilFailure>
      <ForceSuccess>
        <Fallback>
          <While if="IsInRange(target: player, range: 6.0)">
            <Sequence>
              <Chase target="{player}"/>
              <Attack target="{player}"/>
              <Sleep milliseconds="1000"/>
            </Sequence>
          </While>
          <While if="!IsInRange(target: player, range: 6.0)">
            <Sequence>
              <PickPatrolPoint center="0,1,0" goal="{goal}"/>
              <MoveTo goal="{goal}"/>
              <Sleep milliseconds="1000"/>
            </Sequence>
          </While>
        </Fallback>
      </ForceSuccess>
    </KeepRunningUntilFailure>
  </Tree>
</Kodama>
```

:::

`Chase` は、プレイヤーまでの距離が `distance`（既定値 `1.5`）以下になると `Success` を返す. そこで `Sequence` が `Attack` に進む.

Play して `Player` を近づけると、敵が追いつき、約1秒ごとに Console に `Attack` と出る.

これで敵AIは完成.

## Step 7: SubTree に分割する

戦闘と巡回を別のツリーに分け、`SubTree` で呼ぶ.

::: code-group

```xml{7,10} [Enemy.kodama.xml]
<Kodama>
  <Tree id="Enemy">
    <KeepRunningUntilFailure>
      <ForceSuccess>
        <Fallback>
          <While if="IsInRange(target: player, range: 6.0)">
            <SubTree id="Combat" target="{player}"/>
          </While>
          <While if="!IsInRange(target: player, range: 6.0)">
            <SubTree id="Patrol" center="0,1,0" speed="2"/>
          </While>
        </Fallback>
      </ForceSuccess>
    </KeepRunningUntilFailure>
  </Tree>
</Kodama>
```

```xml [Combat.kodama.xml]
<Kodama>
  <Tree id="Combat">
    <Sequence>
      <Chase target="{target}"/>
      <Attack target="{target}"/>
      <Sleep milliseconds="1000"/>
    </Sequence>
  </Tree>
</Kodama>
```

```xml [Patrol.kodama.xml]
<Kodama>
  <Tree id="Patrol">
    <Sequence>
      <PickPatrolPoint center="{center}" goal="{goal}"/>
      <MoveTo goal="{goal}" speed="{speed}"/>
      <Sleep milliseconds="1000"/>
    </Sequence>
  </Tree>
</Kodama>
```

:::

- `SubTree` の `id` は、呼ぶ `<Tree>` の `id`. ファイルは自動で見つかるので、`KodamaRunner` の設定はそのままでよい
- Blackboard のキーは、ツリーの呼び出しごとに独立している. 必要なものは引数で渡す
- `target="{player}"` はキーをつなぎ、`speed="2"` は値を渡す

動きは Step 6 と同じ. `Patrol` は `center` と `speed` を変えて、ほかの敵からも呼べる.

## Step 8: デバッグする

### 実行中のツリーを見る

1. `Enemy.kodama.xml` を右クリックし、`Open in Kodama Graph`
2. Play して、Hierarchy で `Enemy` を選ぶ

`Running` のノードが黄、`Success` が緑、`Failure` が赤で表示される. `SubTree` はダブルクリックで中が開く.

ツリーの編集もここでできる. 操作は[グラフエディタ](../reference/graph-editor.md)を参照.

### 定義の誤りを直す

定義ファイルは保存時に検査される. たとえば `Patrol.kodama.xml` の `MoveTo` の `goal` を `gaol` と書き間違えると、Console にファイル・行・列付きで出る.

```
Assets/Patrol.kodama.xml:5:7: <MoveTo> has no port 'gaol'
```

メッセージの一覧は[エラー](../reference/errors.md)を参照.

## 次のステップ

- [組み込みノード](../reference/builtin-nodes.md): 使えるノードの一覧
- [ノードを作る](../reference/custom-nodes.md): 中断時の後始末、子を持つノード
- [スクリプト](../reference/script.md): 条件や代入を定義ファイルに直接書く
- [実行](../reference/running.md): 多数の敵をまとめて動かす
