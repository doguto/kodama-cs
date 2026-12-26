# ベンチマーク

[English](README.md) | 日本語

kodama-cs と他の Unity 用 BT ライブラリの比較ベンチマーク

同じ動作のツリーを各ライブラリで実行し、1 tick あたりの時間を Unity の Player で比較. 葉の処理は最小限とし、ライブラリ自体のコストを計測. ケースは [C++ 版](https://github.com/doguto/kodama/tree/main/bench)と同じもの. 数値は [`results/summary.md`](results/summary.md)、元のデータは [`results/results.csv`](results/results.csv).

| ライブラリ | 版 | ライセンス | ツリーの組み立て |
| --- | --- | --- | --- |
| kodama | このリポジトリ | | XML（[`Assets/Kodama/`](Assets/Kodama/)） |
| [Active Logic](https://github.com/active-logic/activelogic-cs) | `6adccbc` | AGPL-3.0 | コード（[`Assets/ActiveLogic/`](Assets/ActiveLogic/)） |
| [Bonsai Behaviour Tree](https://github.com/luis-l/BonsaiBehaviourTree) | `6aa41f3` | MIT | コード（[`Assets/Bonsai/`](Assets/Bonsai/)） |
| [Fluid Behavior Tree](https://github.com/ashblue/fluid-behavior-tree) | `2781317` | MIT | コード（[`Assets/FluidBehaviorTree/`](Assets/FluidBehaviorTree/)） |
| [NPBehave](https://github.com/meniku/NPBehave) | `a1bc967` | MIT | コード（[`Assets/NPBehave/`](Assets/NPBehave/)） |
| [Unity Behavior](https://docs.unity3d.com/Packages/com.unity.behavior@1.0/manual/index.html) | 1.0.17 | Unity Companion License | コード（[`Assets/UnityBehavior/`](Assets/UnityBehavior/)） |

## 計測環境

OS: Windows 11
CPU: Intel Core i7-13700H（P コアに固定、ブーストなし）
Unity: 6000.0.72f1（Release ビルド、Stripping は既定値）

ライブラリごとに別のプロセスで 10 回実行した中での中央値. 測り方は[実行](#実行)を参照. 図は IL2CPP、Mono の順. 本文の数値は IL2CPP のもの.

Windows の時計は 100 ns 刻みのため、シナリオ系は同じ状態の 32 体を続けて tick し、32 で割る. 動きは毎回同じなので、p50・p99 は、10 回の同じ tick どうしで上下 1/4 を除いて平均してから求める. 割り込みや、毎回違う tick で起きる GC の時間は入らない. GC の確保量は、1 tick あたりの byte 数として別に測る. 1 tick ずつ測る C++ 版より、p99 は小さく出る.

## 計測ケース

| 種類 | 計測対象 |
| --- | --- |
| [単一処理系](#単一処理系) | 操作を1つに絞った小さなツリーの 1 tick 時間 |
| [シナリオ系](#シナリオ系) | ロボットのツリーを実行した際の tick 時間分布 |
| [個体](#個体) | 個体を作る時間と、多数の個体を動かす時間（C++ 版にはない） |

### 単一処理系

#### 葉1個

葉（`Noop`）1個だけのツリーの 1 tick. tick 1回にかかる最小のコスト.

Active Logic 5.5 ns、kodama 12 ns、Fluid 59 ns、Bonsai 71 ns、Unity Behavior 437 ns、NPBehave 985 ns. Active Logic はノードのオブジェクトを持たず、ツリーがそのまま C# の式になるため最も速い（定義ファイルやエディタでツリーを変えることはできない）.

![leaf, IL2CPP](results/charts/il2cpp/leaf.svg)
![leaf, Mono](results/charts/mono/leaf.svg)

#### 横に並べる

| id | 内容 |
| --- | --- |
| `Sequence<N>` | Sequence の下に Noop を N 個（深さ 1） |

Sequence が最後まで終わるまで（1周）の時間.

最適化ありの kodama は、続く Noop を1つの `SyncSequence` にまとめる. N=1024 の1周は kodama 3.0 μs（葉1つあたり約 3 ns）、Active Logic 3.7 μs、NPBehave 15.0 μs、Fluid 23.4 μs、Bonsai 102 μs、Unity Behavior 310 μs.

![wide sequence, IL2CPP](results/charts/il2cpp/wide_sequence.svg)
![wide sequence, Mono](results/charts/mono/wide_sequence.svg)

#### 深さ

| id | 内容 | kodama | 他のライブラリ |
| --- | --- | --- | --- |
| `Sequence<N>` | Sequence を N 段入れ子にし、先端の葉が Running を返し続ける | `Sequence` | Sequence（Running の子から再開） |
| `Check<N>` | N 段の各段で条件を確認し、先端の葉が Running を返し続ける | 各段が `While` | 各段が条件付きのノード |

1 tick の時間. 最適化ではなく実行方式（ストランド）の効果を見るため、kodama は最適化を切った数値（最適化ありでは単一子の Sequence が畳まれ、`Sequence<N>` は葉1個になる）.

- `Sequence<N>`: kodama は実行中経路の先端から再開するため、深さによらず約 11 ns で一定. Bonsai（31 ns）・NPBehave（191 ns）も一定. ほかは毎 tick 根からたどり直すため深さに比例（深さ 200 で Active Logic 1.0 μs、Unity Behavior 4.2 μs、Fluid 4.3 μs）
- `Check<N>`: kodama と Bonsai は、条件が読む値が変わったときだけ確かめるため、深さによらず 11 ns・32 ns で一定. ほかは毎 tick 全段の条件を評価するため深さに比例（深さ 200 で Active Logic 182 ns、Fluid 3.0 μs、NPBehave 13.9 μs、Unity Behavior 77 μs）

![depth sequence, IL2CPP](results/charts/il2cpp/depth_sequence.svg)
![depth sequence, Mono](results/charts/mono/depth_sequence.svg)
![depth check, IL2CPP](results/charts/il2cpp/depth_check.svg)
![depth check, Mono](results/charts/mono/depth_check.svg)

#### Script

| id | 内容 |
| --- | --- |
| `Sequence<N>` | Sequence の下に Script（`x += 1`）を N 個 |

1周の時間. ビルド時の最適化の効果を見るため、kodama は最適化あり・なしの両方を計測. 最適化ありでは隣り合う Script を1つにまとめる. 他のライブラリは、同じ処理を C# の葉で記述（スクリプトの解釈がない分、これらに有利）.

N=256 で kodama は最適化あり 1.6 μs、なし 4.2 μs（2.7倍）. Active Logic 950 ns、NPBehave 4.6 μs、Fluid 5.8 μs、Bonsai 25.9 μs、Unity Behavior 84 μs.

![script sequence, IL2CPP](results/charts/il2cpp/script_sequence.svg)
![script sequence, Mono](results/charts/mono/script_sequence.svg)

#### SubTree

| id | 内容 |
| --- | --- |
| `Nest<N>` | SubTree を N 段入れ子にし、各段でキー `x` を引数で渡す. 先端の葉は `x` を読みながら Running を返し続ける |

1 tick の時間. 引数を渡せる部分ツリーが他のライブラリではそろわないため、kodama だけを計測.

kodama は SubTree を構築時に展開し、キーもスロットに解決するため、最適化の有無にも深さにもよらず約 13 ns で一定.

![subtree nest, IL2CPP](results/charts/il2cpp/subtree_nest.svg)
![subtree nest, Mono](results/charts/mono/subtree_nest.svg)

### シナリオ系

ロボットを想定した6種のツリーを実行し、tick 時間の分布（p50・p99）を計測. 2,000 tick 動かしてから、配達ロボットは 2 万 tick、ほかは 20 万 tick を測る. ツリーは C++ 版の写し（[`Assets/Kodama/Resources/`](Assets/Kodama/Resources/)）.

| シナリオ | ツリー | ノード数 | 内容 |
| --- | --- | ---: | --- |
| [配達ロボット](#配達ロボット) | `Delivery` | 15 | コンベアで荷物を拾って棚へ運ぶ. 電池が減ったら充電 |
| [玉入れシューター](#玉入れシューター) | `Shooter` | 6 | 装填を待ち、光っている的を狙って撃つ |
| [ライントレース配送](#ライントレース配送) | `Relay` | 17 | スタートでバトンをつかみ、信号のある3つのチェックポイントを通ってゴールへ運ぶ |
| [玉拾い](#玉拾い) | `Collector` | 42 | 4つのゾーンを回り、玉があればゴールへ運ぶ. 電池が減ったら充電 |
| [色分け](#色分け) | `Sorter` | 203 | 2つのフィーダーからブロックを受け取り、色で箱に分けて入れる |
| [総合チーム戦](#総合チーム戦) | `Match` | 72 | 審判の局面に従い、自動ルート・回収と射撃・駐車を行う |

ノード数は SubTree を展開して数えたもの（ツリー全体を繰り返す外側の2個を除く）.

6種とも、p50・p99 の両方で kodama が最も速い（Mono でも同じ）. 1 tick あたりの GC の確保は、kodama・Fluid・Unity Behavior が6種とも 0.

#### 配達ロボット

SubTree（引数リマップ）・`Timeout`・`Retry`・`Script`・出力ポートを使用. 常に監視する条件は電池のみ.

![delivery, IL2CPP](results/charts/il2cpp/delivery.svg)
![delivery, Mono](results/charts/mono/delivery.svg)

p50 は kodama 16 ns、Bonsai 31 ns、Active Logic 124 ns、Fluid 134 ns、NPBehave 283 ns、Unity Behavior 449 ns（29倍）. p99 は kodama が最も小さく 91 ns、次が Fluid の 216 ns.

#### 玉入れシューター

非常停止を常に監視.

```xml
<While if="!emergency">
  <Sequence>
    <WaitFor signal="{loaded}"/>
    <DetectTarget target="{target}"/>
    <Aim target="{target}"/>
    <Shoot/>
  </Sequence>
</While>
```

![shooter, IL2CPP](results/charts/il2cpp/shooter.svg)
![shooter, Mono](results/charts/mono/shooter.svg)

p50 は kodama 16 ns、Bonsai 39 ns、Active Logic 64 ns、Fluid 78 ns、NPBehave 302 ns、Unity Behavior 402 ns（26倍）. p99 は kodama が最も小さく 45 ns、次が Active Logic の 92 ns.

#### ライントレース配送

試合時間を常に監視.

![relay, IL2CPP](results/charts/il2cpp/relay.svg)
![relay, Mono](results/charts/mono/relay.svg)

p50 は kodama 15 ns、Bonsai 38 ns、Fluid 103 ns、Active Logic 139 ns、NPBehave 298 ns、Unity Behavior 423 ns（29倍）. p99 は kodama が最も小さく 104 ns、次が Active Logic の 276 ns.

#### 玉拾い

電池を常に監視.

![collector, IL2CPP](results/charts/il2cpp/collector.svg)
![collector, Mono](results/charts/mono/collector.svg)

p50 は kodama 16 ns、Bonsai 39 ns、Fluid 135 ns、Active Logic 171 ns、NPBehave 299 ns、Unity Behavior 446 ns（29倍）. p99 は kodama が最も小さく 119 ns、次が Fluid の 351 ns.

#### 色分け

SubTree 18個・`Switch5`・`ParallelAll`・`Fallback` + `If`・入れ子の `While` を使用.

![sorter, IL2CPP](results/charts/il2cpp/sorter.svg)
![sorter, Mono](results/charts/mono/sorter.svg)

p50 は kodama 30 ns、Bonsai 60 ns、Fluid 225 ns、Active Logic 275 ns、NPBehave 408 ns、Unity Behavior 687 ns. kodama と Bonsai は条件を毎 tick 確かめないため、何も変わらない tick が軽い. Bonsai は値が変わった tick が重く、p99 は kodama 278 ns に対し 2.1 μs.

#### 総合チーム戦

`Switch3` で審判の局面を選び、非常停止を常に監視.

![match, IL2CPP](results/charts/il2cpp/match.svg)
![match, Mono](results/charts/mono/match.svg)

p50 は kodama 17 ns、Bonsai 41 ns、Fluid 216 ns、Active Logic 281 ns、NPBehave 468 ns、Unity Behavior 869 ns. p99 は kodama 156 ns、Bonsai 3.0 μs. 1 tick の GC の確保は Bonsai 113 byte、NPBehave 136 byte.

### 個体

#### 個体を作る

配達ロボットのツリーを 1 体作る時間.

![instantiate, IL2CPP](results/charts/il2cpp/instantiate.svg)
![instantiate, Mono](results/charts/mono/instantiate.svg)

Active Logic 0.8 μs、Fluid 5.7 μs、NPBehave 8.2 μs、kodama 8.5 μs、Bonsai 210 μs、Unity Behavior 270 μs. 確保は kodama 2.6 KB、最も少ない Active Logic が 0.4 KB.

#### 多数の個体

配達ロボット N 体を 1 フレームに 1 回ずつ tick する時間の p50. 開始は 240 フレームに散らす.

![crowd, IL2CPP](results/charts/il2cpp/crowd.svg)
![crowd, Mono](results/charts/mono/crowd.svg)

10,000 体で kodama 0.88 ms、Fluid 2.0 ms、Bonsai 2.1 ms、Active Logic 2.5 ms、Unity Behavior 7.1 ms、NPBehave 41 ms.

## ライブラリ毎の違い

- kodama は 1 tick に 1 つの Action しか進めない（C++ 版と同じ）. 他のライブラリは葉が終わると同じ tick のうちに次の葉へ進むため、シナリオ系と多数の個体の 1 tick の仕事量は完全にはそろわない
- kodama は、`While` の条件が読む値が変わった tick だけ条件を評価する. そのために条件が読むキーへの書き込みで値を比べるが、センサの値の書き込みは計測時間に含めないので、その分は数値に出ない
- 葉と条件が読み書きする値は、kodama は Blackboard、他のライブラリはただのフィールドに置く（他のライブラリに有利）. Unity Behavior だけは、ロボコンの5種を除き Blackboard に置く
- Active Logic には中断を知らせる仕組みがない. 前の tick に呼ばれなかったノードは最初からやり直す処理を追加. 個数や深さを変えるケースはループと再帰で記述. Release でも `Timeout` が毎 tick ログの文字列を作るため、`status.log` を切る
- Bonsai は 1 回の `Update` でノードを 1 つしか進めないため、根が終わるか葉が Running を返すまでを 1 tick とする. 標準の `TimeLimit` は子を実行しないため、直したものを使う. `Retry` は自作. 確保には、条件の購読と解除（このベンチで書いた C# のイベント）の分も入る
- Fluid には条件の再評価・`Retry`・`Timeout` がないため自作
- NPBehave は `Clock` の 1 回の更新を 1 tick とし、条件は間隔 0 で毎 tick 確かめる. 葉を進めてから条件を確かめる（ほかは条件が先）. `Retry` は自作. 多数の個体では標準の使い方どおり、1 つの `Clock` を全員で共有
- Unity Behavior はふつうエディタのグラフで作るが、internal の型を使って同じ実行時のグラフをコードで組み立てる. 標準の繰り返しは 1 フレームに 1 回しか進まないため、tick の番号で同じことをするものに替える. 根が終わった tick のうちに次の周を始める（ほかは次の tick から）. `Retry` は自作
- ロボコンの XML は、C++ 版と名前が重なるノードと部分ツリーだけ改名（`Grasp` → `CloseGripper`、`Charge` → `ChargeBattery`、`Collect`・`Recharge` → `CollectorCollect` など）

### 動作の確認

20 万 tick 動かしたときの得点（配達ロボットは配達した数）. kodama は6種とも C++ 版と一致する. 他のライブラリとの差は、上の動きの違いによる.

| | kodama | kodama（最適化なし） | Active Logic | Bonsai | Fluid | NPBehave | Unity Behavior | kodama（C++ 版） |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `delivery` | 1,363 | 1,363 | 1,191 | 1,191 | 1,191 | 1,191 | 1,191 | 1,363 |
| `shooter` | 5,049 | 5,049 | 5,049 | 5,049 | 5,049 | 5,049 | 5,049 | 5,049 |
| `relay` | 1,036 | 1,036 | 1,171 | 1,171 | 1,171 | 1,171 | 1,240 | 1,036 |
| `collector` | 1,687 | 1,687 | 1,711 | 1,711 | 1,711 | 1,711 | 1,686 | 1,687 |
| `sorter` | 2,640 | 2,640 | 2,740 | 2,677 | 2,677 | 2,369 | 2,746 | 2,640 |
| `match` | 2,127 | 2,127 | 2,217 | 2,195 | 2,195 | 2,195 | 2,235 | 2,127 |

## 実行

Windows の Git Bash で実行する.

```
python bench/libraries.py
bench/bench.sh
```

- `libraries.py`: 比べるライブラリのソースを取得（Unity Behavior のほかは、リポジトリに含めない）. 実行しなければ kodama と Unity Behavior だけを測る. Active Logic は AGPL-3.0 なので、取得したソースもビルドした Player も配らないこと
- `bench.sh`: Mono と IL2CPP の Player をビルドして計測し、`results/results.csv`・`results/summary.md` とグラフを書く（グラフには matplotlib が必要）. `kodama` などの名前を渡すとそのエンジンだけを測り直す

| オプション・環境変数 | 内容 |
| --- | --- |
| `--runs N` | Player を起動し直して測る回数（既定は 10） |
| `--no-build` | 前にビルドした Player を使う |
| `--force` | ほかのプロセスが CPU を使っていても、電源につながっていなくても測る |
| `UNITY` | `Unity.exe` のパス（既定は Unity Hub の標準の場所） |
| `AFFINITY` | Player が使う論理コアのマスク（既定は `0xFDF`）. P コアと E コアが混ざる CPU では P コアだけにする |
| `CORE` | 計測するスレッドを固定する論理コア（既定は 4）. 同じ物理コアのもう片方は `AFFINITY` から除く |

計測の誤差を減らすため、次のようにしている.

- 計測の間だけ、ブーストを切った電源プランに変える. 強制終了で戻らなかったときは、次に `bench.sh` を実行すると戻る
- エンジンを 1 回ずつ、毎回順番を変えて測り、全回の中央値を取る
- 計測の前後に決まった計算の時間を測り、遅くなっていれば測り直す. 5 回測っても収まらなければ、最後の値を採用して `unstable measurements` に数える

### 変更前後の比較

```
bench/bench.sh compare <変更前の Bench.exe> <変更後の Bench.exe>
```

2 つの Player を交互に測り、時間の比と 95% 信頼区間を出す. 区間に 1 が入らない行に `*` が付く. 変更前の Player は 1 周に 2 回測り、同じ Player どうしの差（`A/A difference`）も出すので、それより小さい差は誤差とみなす.
