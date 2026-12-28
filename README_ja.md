# kodama-cs

[![CI](https://github.com/doguto/kodama-cs/actions/workflows/ci.yml/badge.svg)](https://github.com/doguto/kodama-cs/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/doguto/kodama-cs)](https://github.com/doguto/kodama-cs/releases)
![Unity](https://img.shields.io/badge/unity-6000.0+-000.svg)
[![License](https://img.shields.io/github/license/doguto/kodama-cs)](LICENSE)

[English](README.md) | 日本語

Unity 向けの高速な Behavior Tree ライブラリ. [kodama](https://github.com/doguto/kodama)（C++）の C# 版.

## 特徴

- **高速な tick**: 実行中の葉から再開し、深さによらず一定の tick 時間
- **ゼロアロケーション**: tick 中の GC の確保なし（Mono・IL2CPP）
- **ツリーの共有**: 解析と最適化はツリーの種類ごとに1回. 結果は全個体で共有
- **誤りの早期検出**: 定義ファイル（XML）の誤りを、読み込み時とビルド前に位置付きで検出
- **リフレクション不使用**: ポートの接続と登録は Source Generator が生成
- **グラフエディタ**: ツリーをノードグラフで編集. Play 中は実行の様子を表示

## ドキュメント

[doguto.github.io/kodama-cs](https://doguto.github.io/kodama-cs/ja/)

- [チュートリアル](https://doguto.github.io/kodama-cs/ja/tutorial/enemy-ai)
- [リファレンス](https://doguto.github.io/kodama-cs/ja/reference/execution)

## パフォーマンス

![Tick latency on a delivery robot tree](bench/results/tick_latency.svg)

配達ロボットのツリーの tick 時間（p50、IL2CPP）で、Unity Behavior の **約25倍**、NPBehave の約16倍の速さ.

計測条件とほかの結果は [bench](bench/README_ja.md) を参照.

## インストール

*Unity 6000.0 以降が必要*

Package Manager の `Install package from git URL...` に次の URL を入れる.

```
https://github.com/doguto/kodama-cs.git?path=/Packages/com.doguto.kodama#v0.3.0
```

asmdef を使うアセンブリでは、参照に `Kodama` を足す.

## 基本的な使い方

プレイヤーが範囲内にいる間、追跡する敵.

まず、ノードを C# で書く.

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

[KodamaNode("Chase")]
public sealed partial class Chase : ActionNode
{
    [Port] In<Transform> target;
    [Port] In<float> speed = 3f;
    [KodamaInject] Transform self;

    protected override Status OnTick()
    {
        self.position = Vector3.MoveTowards(self.position, target.Value.position, speed.Value * Time.deltaTime);
        return Status.Running;
    }
}
```

次に、ツリーを XML で書き、`Assets/Enemy.kodama.xml` として保存する.

```xml
<Kodama>
  <Tree id="Enemy">
    <KeepRunningUntilFailure>
      <ForceSuccess>
        <While if="IsInRange(target: player, range: 6.0)">
          <Chase target="{player}" speed="2"/>
        </While>
      </ForceSuccess>
    </KeepRunningUntilFailure>
  </Tree>
</Kodama>
```

最後に、ツリーが使うオブジェクトを `KodamaRunner` に渡す.

```csharp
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

`KodamaRunner` の `Asset` に `Enemy.kodama.xml`、`Tree Id` に `Enemy` を指定すると、毎フレーム実行される.

この敵に巡回と攻撃を足す手順は[チュートリアル](https://doguto.github.io/kodama-cs/ja/tutorial/enemy-ai)を参照.

## ライセンス

[MIT](LICENSE)
