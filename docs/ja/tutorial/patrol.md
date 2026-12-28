# 見回り

行き先を固定せず、毎回ランダムに選ぶ. 選んだ場所を次のノードに渡すために Blackboard を使う.

## 行き先を選ぶノード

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

- `Out<Vector3>`: ノードの外へ値を書き出すポート
- `SyncActionNode`: その場で終わるノードの基底クラス. `Running` は返せない

`MoveTo` のように何フレームもかかる仕事は `ActionNode`、一瞬で終わる仕事は `SyncActionNode` にする.

## 値を渡す

::: code-group

```xml [Guard.kodama.xml]
<Kodama>
  <Tree id="Guard">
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

`{goal}` のように波括弧で囲むと、値ではなく **Blackboard** のキーになる. Blackboard は個体ごとに1つある、キーと値の表.

1. `PickPatrolPoint` が、選んだ場所をキー `goal` に書く
2. `MoveTo` が、キー `goal` から行き先を読む

Play すると、ガードがランダムな場所を歩き回る.

::: tip
キーの型はポートから決まり、読み込み時に検査される. たとえば `goal` を `In<float>` のポートにもつなぐと、Play する前に Console にエラーが出る.
:::
