# はじめに

[English](getting_started.md) | 日本語

## 必要なもの

- Unity 6000.0 以降

## インストール

Package Manager の `Install package from git URL...` に次の URL を入れる.

```
https://github.com/doguto/kodama-cs.git?path=/Packages/com.doguto.kodama#v0.3.0
```

- `#` の後ろはバージョンのタグ. 省略すると最新の `main`
- asmdef を使うアセンブリでは、参照に `Kodama` を足す

## 最小の例

前に進んで、少し待つツリー.

### 1. ノードを書く

```csharp
using Kodama;
using UnityEngine;

[KodamaNode("Forward")]
public sealed partial class Forward : ActionNode
{
    [Port] In<float> distance;
    [KodamaInject] Transform self;
    float moved;

    protected override void OnStart() => moved = 0;

    protected override Status OnTick()
    {
        self.position += self.forward * Time.deltaTime;
        moved += Time.deltaTime;
        return moved < distance.Value ? Status.Running : Status.Success;
    }
}
```

### 2. 定義ファイルを書く

`Assets/Walk.kodama.xml` として保存.

```xml
<Kodama>
  <Tree id="Main">
    <Sequence>
      <Forward distance="1.5"/>
      <Sleep milliseconds="500"/>
    </Sequence>
  </Tree>
</Kodama>
```

保存して Unity に戻ると検査され、誤りがあれば位置付きで Console に出る.

### 3. 動かす

```csharp
using Kodama;
using UnityEngine;

[RequireComponent(typeof(KodamaRunner))]
public sealed class Walker : MonoBehaviour
{
    // [KodamaInject] のフィールドに渡すもの. ツリーは KodamaRunner の Start で作られるので、Awake で足す
    void Awake() => GetComponent<KodamaRunner>().InjectTable.Add(transform);
}
```

1. GameObject に `Walker` を付ける（`KodamaRunner` も一緒に付く）
2. `KodamaRunner` の `Asset` に `Walk.kodama.xml`、`Tree Id` に `Main` を指定
3. Play

`KodamaRunner` が毎フレーム tick し、ツリーが終わると止まる. 繰り返すには [running_ja.md](running_ja.md#繰り返し).
