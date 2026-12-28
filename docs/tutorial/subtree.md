# Splitting the tree

When a tree grows, split it into parts and call them with `SubTree`.

## Make parts

Parts can be in separate files. File names are up to you; calls use the `id` of `<Tree>`.

::: code-group

```xml [Guard.kodama.xml]
<Kodama>
  <Tree id="Guard">
    <Variable name="ammo" type="int" initial_value="3"/>
    <KeepRunningUntilFailure>
      <ForceSuccess>
        <Fallback>
          <While if="CanSee(target: player, range: 6.0)">
            <SubTree id="Attack" target="{player}" ammo="{ammo}"/>
          </While>
          <While if="!CanSee(target: player, range: 6.0)">
            <SubTree id="Patrol" center="0,1,0" speed="2"/>
          </While>
        </Fallback>
      </ForceSuccess>
    </KeepRunningUntilFailure>
  </Tree>
</Kodama>
```

```xml [Attack.kodama.xml]
<Kodama>
  <Tree id="Attack">
    <Variable name="ammo" type="int"/>
    <IfElse if="ammo &gt; 0">
      <Sequence>
        <Chase target="{target}" distance="3"/>
        <Shoot target="{target}"/>
        <Script code="ammo -= 1"/>
        <Sleep milliseconds="500"/>
      </Sequence>
      <Sequence>
        <Sleep milliseconds="2000"/>
        <Script code="ammo := 3"/>
      </Sequence>
    </IfElse>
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

It behaves the same as before. `Asset` of `KodamaRunner` stays `Guard.kodama.xml`, and the files it calls are found automatically.

## Arguments

Keys in the called tree are scoped to each call. `goal` in `Patrol` is not the `goal` of `Guard`. Pass only what you want to connect.

| Syntax | Meaning |
| --- | --- |
| `target="{player}"` | Connects `target` of the called tree to `player` of the caller. Reads and writes go to the same value |
| `speed="2"` | Passes a value to `speed` of the called tree |

Forgetting an argument is not an error; the key keeps the default value of its type (0 for `float`). If something does not move, check the arguments first.

`Attack` writes to `ammo`, so you cannot pass a value (`ammo="3"`). Pass a key.
