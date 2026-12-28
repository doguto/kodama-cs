# Counting ammo

Shoot after catching up. When out of ammo, take two seconds to reload.

## A node that shoots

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

## Script

You do not need a node just to decrease the ammo. Write assignments directly in `Script`, and conditions in `if`.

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

- `<Variable>`: declares the type and initial value of a key
- `IfElse`: runs the first child if the condition is true, the second if false
- This is inside an XML attribute, so write `<` as `&lt;` and `&&` as `&amp;&amp;`. `>` works as is, but is written `&gt;` here to match

Press Play and move `Player` close. `Bang!` appears three times in the Console, then a two-second pause, then three more.

## Read and write from C#

Variables of the tree are also Blackboard keys. A value written in `Awake` of `Guard.cs` takes precedence over `initial_value`.

```csharp
runner.Blackboard.Set("ammo", 10L);
```

An `int` declared with `<Variable>` is a `long` in C#, so write `10L`. You can read it at any time after the tree is created.

```csharp
var ammo = runner.Blackboard.Get<long>("ammo");
```
