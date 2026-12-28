# 弾数を数える

追いついたら撃つ. 弾がなくなったら、2秒かけて装填する.

## 撃つノード

::: code-group

```csharp [Shoot.cs]
using Kodama;
using UnityEngine;

[KodamaNode("Shoot")]
public sealed partial class Shoot : SyncActionNode
{
    [Port] In<Transform> target;
    [KodamaInject] Transform self;

    public override NodeResult Tick()
    {
        self.LookAt(target.Value);
        Debug.Log("Bang!");
        return NodeResult.Success;
    }
}
```

:::

## スクリプト

弾数を減らすためだけのノードは要らない. `Script` に代入を、`if` に条件を直接書ける.

::: code-group

```xml [Guard.kodama.xml]
<Kodama>
  <Tree id="Guard">
    <Variable name="ammo" type="int" initial_value="3"/>
    <KeepRunningUntilFailure>
      <ForceSuccess>
        <Fallback>
          <While if="CanSee(target: player, range: 6.0)">
            <IfElse if="ammo &gt; 0">
              <Sequence>
                <Chase target="{player}" distance="3"/>
                <Shoot target="{player}"/>
                <Script code="ammo -= 1"/>
                <Sleep milliseconds="500"/>
              </Sequence>
              <Sequence>
                <Sleep milliseconds="2000"/>
                <Script code="ammo := 3"/>
              </Sequence>
            </IfElse>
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

- `<Variable>`: キーの型と初期値を宣言
- `IfElse`: 条件が真なら1つめ、偽なら2つめの子を実行
- XML の属性の中なので、`<` は `&lt;`、`&&` は `&amp;&amp;` と書く. `>` はそのままでもよいが、ここでは揃えて `&gt;`

Play して `Player` を近づけると、Console に3回 `Bang!` と出て、2秒空き、また3回出る.

## C# から読み書きする

ツリーの変数も Blackboard のキー. `Guard.cs` の `Awake` で書けば、`initial_value` より優先される.

```csharp
runner.Blackboard.Set("ammo", 10L);
```

`<Variable>` の `int` は C# では `long` になるので、`10L` と書く. 読むのは、ツリーができた後ならいつでも.

```csharp
var ammo = runner.Blackboard.Get<long>("ammo");
```
