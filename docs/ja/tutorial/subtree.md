# ツリーを分ける

大きくなったツリーは、部品に分けて `SubTree` で呼ぶ.

## 部品にする

ファイルも分けられる. ファイル名は自由で、呼ぶときに使うのは `<Tree>` の `id`.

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

動きは分ける前と同じ. `KodamaRunner` の `Asset` は `Guard.kodama.xml` のままでよく、呼び先のファイルは自動で見つかる.

## 引数

呼び先のキーは、呼び出しごとに閉じている. `Patrol` の中の `goal` は、`Guard` の `goal` とは別のもの. つなぎたいものだけを引数で渡す.

| 書き方 | 意味 |
| --- | --- |
| `target="{player}"` | 呼び先の `target` を、呼ぶ側の `player` につなぐ. 読み書きとも同じ値になる |
| `speed="2"` | 呼び先の `speed` に値を渡す |

渡し忘れてもエラーにはならず、そのキーは型の既定値（`float` なら 0）のままになる. 動かないときは、まず引数を見る.

`ammo` は `Attack` が書き換えるので、値（`ammo="3"`）は渡せない. キーを渡す.
