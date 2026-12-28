# 最初のツリー

このチュートリアルでは、見回りをし、プレイヤーを見つけたら追いかけて撃つガードを作る. 最初は、2つの地点を往復するだけのツリー.

## インストール

Unity 6000.0 以降が必要.

Package Manager の `Install package from git URL...` に次の URL を入れる.

```
https://github.com/doguto/kodama-cs.git?path=/Packages/com.doguto.kodama#v0.3.0
```

- `#` の後ろはバージョンのタグ. 省略すると最新の `main`
- asmdef を使うアセンブリでは、参照に `Kodama` を足す

## シーンを作る

1. `3D Object > Plane` を置く. Position は `(0, 0, 0)`
2. `3D Object > Capsule` を置き、名前を `Guard` にする. Position は `(0, 1, 0)`

## ノードを書く

ツリーの葉になる、「目的地まで歩く」ノードを書く.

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
- `[Port]`: 定義ファイルから受け取る値. `speed` は書かなければ `2`
- `[KodamaInject]`: 個体ごとのオブジェクト. このガードの `Transform` を後で渡す
- `OnTick()`: 毎フレーム呼ばれる. 着くまでは `Running`、着いたら `Success`

## ツリーを書く

ツリーは XML で書く. `Assets/Guard.kodama.xml` として保存.

::: code-group

```xml [Guard.kodama.xml]
<Kodama>
  <Tree id="Guard">
    <Sequence>
      <MoveTo goal="3,1,0"/>
      <Sleep milliseconds="1000"/>
      <MoveTo goal="-3,1,0"/>
      <Sleep milliseconds="1000"/>
    </Sequence>
  </Tree>
</Kodama>
```

:::

`Sequence` は子を上から順に実行する組み込みノード. `Sleep` は待つだけの組み込みノード.

保存して Unity に戻ると検査され、誤りがあれば Console に位置付きで出る.

## 動かす

::: code-group

```csharp [Guard.cs]
using Kodama;
using UnityEngine;

[RequireComponent(typeof(KodamaRunner))]
public sealed class Guard : MonoBehaviour
{
    void Awake()
    {
        var runner = GetComponent<KodamaRunner>();
        runner.InjectTable.Add(transform);
    }
}
```

:::

`InjectTable` に足したものが、型の合う `[KodamaInject]` のフィールドに入る. `KodamaRunner` は `Start` でツリーを作るので、その前の `Awake` で足す.

1. `Guard` の GameObject に `Guard` コンポーネントを付ける. `KodamaRunner` も一緒に付く
2. `KodamaRunner` の `Asset` に `Guard.kodama.xml`、`Tree Id` に `Guard` を指定
3. Play

右へ歩いて1秒待ち、左へ歩いて1秒待って、止まる.

## 繰り返す

`Sequence` の子がすべて `Success` になると、ツリーも `Success` で終わる. 終わったツリーは動かない.

ずっと往復させるには `KeepRunningUntilFailure` で囲む. 子が `Success` で終わるたびに、次の tick で最初からやり直すノード.

::: code-group

```xml [Guard.kodama.xml]
<Kodama>
  <Tree id="Guard">
    <KeepRunningUntilFailure>
      <Sequence>
        <MoveTo goal="3,1,0"/>
        <Sleep milliseconds="1000"/>
        <MoveTo goal="-3,1,0"/>
        <Sleep milliseconds="1000"/>
      </Sequence>
    </KeepRunningUntilFailure>
  </Tree>
</Kodama>
```

:::

## ツリーの読み方

`KodamaRunner` は毎フレームツリーを1回進める. この1回を **tick** と呼ぶ. tick されたノードは次のどれかを返す.

| 結果 | 意味 |
| --- | --- |
| `Running` | まだ途中. 次の tick で続きから |
| `Success` | 成功して終わった |
| `Failure` | 失敗して終わった |

親は子の結果を見て、次に何をするかを決める. `Sequence` は子が `Success` なら次の子へ進み、`Failure` ならそこで終わる.
