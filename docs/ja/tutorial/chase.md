# 見つけたら追いかける

プレイヤーが近づいたら見回りをやめ、追いかける. 離れたら見回りに戻る.

## プレイヤーを置く

`3D Object > Sphere` を置き、名前を `Player` にする. Position は `(12, 1, 0)`.

ガードに渡すため、`Guard.cs` で Blackboard に入れる.

::: code-group

```csharp [Guard.cs]
using Kodama;
using UnityEngine;

[RequireComponent(typeof(KodamaRunner))]
public sealed class Guard : MonoBehaviour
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

インスペクターで `Guard` の `Player` に `Player` を指定する.

## 条件を書く

::: code-group

```csharp [CanSee.cs]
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

`ScriptFunction` は真偽値を返す条件. 要素としてではなく、`if` 属性などの式の中で呼ぶ.

## 切り替える

::: code-group

```xml [Guard.kodama.xml]
<Kodama>
  <Tree id="Guard">
    <KeepRunningUntilFailure>
      <ForceSuccess>
        <Fallback>
          <While if="CanSee(target: player, range: 6.0)">
            <Chase target="{player}"/>
          </While>
          <While if="!CanSee(target: player, range: 6.0)">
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

- `Fallback`: 子を順に試し、`Success` した子で終わる. `Failure` なら次の子へ
- `While`: 条件が真の間、子を繰り返す. 偽になると、**子が `Running` の途中でも中断して** `Failure`

式の中ではキーに波括弧を付けない. `player` がそのままキーになる.

Play して、Scene ビューで `Player` をガードに近づけたり離したりすると、追跡と見回りが切り替わる.

## どう動いているか

見回り中にプレイヤーが近づいたとき.

1. 2つめの `While` の条件が偽になる. 歩いている途中の `MoveTo` は中断され、`While` は `Failure`
2. `Fallback` は次の子がないので `Failure`. `ForceSuccess` がそれを `Success` に変える
3. 次の tick で `KeepRunningUntilFailure` が最初からやり直す
4. 1つめの `While` の条件が真なので、追いかける

`While` で囲まずに `If` で始めると、条件を見るのは入ったときの1回だけ. 途中で変わっても気づかない. **見張り続けたい条件は `While`** に書く.

::: tip
中断されたときに後始末が必要なら、`ActionNode` の `OnHalt()` に書く. `NavMeshAgent` を止める、アニメーションを戻すなど.
:::
