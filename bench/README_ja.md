# ベンチマーク

kodama-cs と Unity 用の BT ライブラリの、1 tick の時間・GC の確保・個体を作る時間を、Unity の Player ビルド（Mono・IL2CPP）で測る.

| 表記 | ライブラリ | 版 | ライセンス |
| --- | --- | --- | --- |
| `kodama` | このリポジトリ | | |
| `npbehave` | [NPBehave](https://github.com/meniku/NPBehave) | `a1bc967` | MIT |
| `fluid` | [Fluid Behavior Tree](https://github.com/ashblue/fluid-behavior-tree) | `2781317` | MIT |
| `bonsai` | [Bonsai Behaviour Tree](https://github.com/luis-l/BonsaiBehaviourTree) | `6aa41f3` | MIT |
| `active_logic` | [Active Logic](https://github.com/active-logic/activelogic-cs) | `6adccbc` | AGPL-3.0 |
| `unity_behavior` | [Unity Behavior](https://docs.unity3d.com/Packages/com.unity.behavior@1.0/manual/index.html) | 1.0.17 | Unity Companion License |

Unity Behavior のほかはソースをリポジトリに含めず、`libraries.py` で取得する. Active Logic は AGPL-3.0 なので、取得したソースもビルドした Player も配らないこと.

## 実行

```
python bench/libraries.py
python bench/run.py <Unity.exe のパス> --affinity 0xFFF
```

Mono と IL2CPP の Player をビルドし、エンジンごとに別のプロセスで測って、`results/results.csv` と表にした `results/summary.md` を書く（Windows 用）. `--affinity` は使う論理コアのマスクで、P コアと E コアが混ざる CPU では P コアだけにする.

`libraries.py` を実行しなければ、kodama と Unity Behavior だけを測る.

| 引数 | |
| --- | --- |
| `kodama` など | そのエンジンだけを測り直し、ほかの結果は残す |
| `--no-build` | 前にビルドした Player を使う |

## ケース

C++ 版の [`bench/`](https://github.com/doguto/kodama/tree/main/bench) と同じケースに、個体を作るケースと多数の個体を動かすケースを足したもの.

| ケース | ツリー | 測るもの |
| --- | --- | --- |
| `leaf` | すぐ終わる葉 1 個 | 1 周の時間 |
| `wide` | `Sequence` の下にすぐ終わる葉を n 個 | 1 周の時間 |
| `script` | `Sequence` の下に `x += 1` を n 個 | 1 周の時間 |
| `depth` | `Sequence` を n 段. 先端の葉が Running を返し続ける | 1 tick の時間 |
| `check` | 条件を毎 tick 確かめる `While` を n 段. 先端は同じ | 1 tick の時間 |
| `subtree` | `SubTree` を n 段. 引数を渡し、先端の葉がそれを読む | 1 tick の時間 |
| `delivery` | 配達ロボット（[`Delivery.kodama.xml`](Assets/Kodama/Resources/Delivery.kodama.xml)） | 1 tick の時間の平均・p50・p99・p99.9 |
| `shooter`・`relay`・`collector`・`sorter`・`match` | ロボコンのロボット（[`Assets/Kodama/Resources/`](Assets/Kodama/Resources/) の同じ名前の XML） | `delivery` と同じ |
| `instantiate` | 配達ロボットを 1 体作る | 時間と確保量 |
| `crowd` | 配達ロボット n 体. 開始を 240 フレームに散らす | 1 フレームの時間の平均・p50・p99 |

`kodama_unoptimized` は、ビルド時の最適化を切ったもの. 最適化ありでは `Sequence` の入れ子が畳まれるなど、ツリーの形が変わる.

## 計測方法

- 設定: Release ビルド、Stripping は既定値. 1 つのエンジンを 3 回起動して測り、その中央値を取る
- `leaf`〜`subtree`: 100 tick 動かしてから、約 0.1 秒を 5 回測った中央値
- `delivery`: Windows の時計は 100 ns 刻みで 1 tick ずつは測れないため、同じ状態の 32 体を続けて tick し、32 で割る. 2,000 tick 動かしてから 20,000 tick を測る
- ロボコン: C++ 版と同じ模擬ロボット（[`RobotSimulator`](Assets/Bench/Scenarios/RobotSimulator.cs)）を、どのライブラリも同じものを使って動かす. 競技場を進める処理とセンサの書き込みは時間に含めない. 2,000 tick 動かしてから 20 万 tick を測る. `delivery` と同じく 32 体をまとめて測るので、p99・p99.9 は 1 tick ずつ測る C++ 版より小さく出る
- GC の確保: Player では回数を数えられないため、GC を止めてヒープの使用量の差を見る
- 時間: 1 フレームの中で何万 tick も回すので、`Time.timeScale` を 0 にして `Timeout` が切れないようにする
- 動作の確認: C++ 版と同じ 20 万 tick を動かし、配達した数が C++ 版と同じ 1,363 になることを確かめる（`summary.md` の「配達した数・得点」）. ロボコンは得点を C++ 版と比べる（下の「得点」）

## 結果

すべての数値は [`results/summary.md`](results/summary.md)、元のデータは [`results/results.csv`](results/results.csv). 単位は書いていなければ ns.

環境: Unity 6000.0.72f1・Windows 11・Core i7-13700H（P コアに固定）

### IL2CPP

#### 単一処理系（ns）

| ケース | kodama | kodama_unoptimized | active_logic | bonsai | fluid | npbehave | unity_behavior |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `leaf` | 14.8 | 14.9 | 2.5 | 33.1 | 29.2 | 536 | 207 |
| `wide` 1 | 14.9 | 28.7 | 3.5 | 78.0 | 43.1 | 550 | 344 |
| `wide` 16 | 83.8 | 224 | 49.0 | 791 | 217 | 627 | 2,490 |
| `wide` 256 | 1,055 | 3,331 | 459 | 12,026 | 2,909 | 2,246 | 36,813 |
| `wide` 1024 | 4,216 | 14,943 | 1,746 | 48,226 | 11,498 | 8,267 | 150,615 |
| `depth` 1 | 6.6 | 6.4 | 7.6 | 13.9 | 29.0 | 87.5 | 92.1 |
| `depth` 16 | 6.7 | 6.8 | 37.4 | 13.8 | 183 | 89.0 | 224 |
| `depth` 64 | 6.7 | 6.6 | 157 | 13.7 | 677 | 87.7 | 662 |
| `depth` 200 | 6.7 | 6.6 | 462 | 13.9 | 2,276 | 88.5 | 1,895 |
| `check` 1 | 8.9 | 8.9 | 3.9 | 13.9 | 26.3 | 119 | 161 |
| `check` 16 | 62.0 | 61.8 | 10.6 | 13.6 | 157 | 635 | 1,458 |
| `check` 64 | 234 | 236 | 34.7 | 13.6 | 520 | 2,267 | 7,621 |
| `check` 200 | 736 | 757 | 83.2 | 13.8 | 1,747 | 7,248 | 36,796 |
| `script` 1 | 20.9 | 34.2 | 2.7 | 77.2 | 42.1 | 567 | 360 |
| `script` 16 | 64.8 | 315 | 43.4 | 788 | 214 | 635 | 2,682 |
| `script` 64 | 219 | 1,208 | 124 | 3,140 | 755 | 980 | 10,009 |
| `script` 256 | 820 | 5,274 | 452 | 11,934 | 2,830 | 2,228 | 39,524 |
| `subtree` 1 | 7.7 | 7.4 | - | - | - | - | - |
| `subtree` 16 | 7.7 | 7.5 | - | - | - | - | - |
| `subtree` 64 | 7.6 | 7.5 | - | - | - | - | - |
| `subtree` 200 | 7.7 | 7.6 | - | - | - | - | - |

#### シナリオの p50（ns / tick）

| ケース | kodama | kodama_unoptimized | active_logic | bonsai | fluid | npbehave | unity_behavior |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `delivery` | 12.5 | 12.5 | 65.6 | 15.6 | 65.6 | 141 | 209 |
| `shooter` | 12.5 | 12.5 | 31.2 | 18.8 | 40.6 | 150 | 188 |
| `relay` | 12.5 | 12.5 | 62.5 | 18.8 | 53.1 | 147 | 197 |
| `collector` | 12.5 | 12.5 | 81.2 | 18.8 | 65.6 | 147 | 206 |
| `sorter` | 43.8 | 43.8 | 125 | 31.2 | 119 | 206 | 334 |
| `match` | 37.5 | 37.5 | 128 | 21.9 | 119 | 244 | 431 |

#### シナリオの平均（ns / tick）

| ケース | kodama | kodama_unoptimized | active_logic | bonsai | fluid | npbehave | unity_behavior |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `delivery` | 14.3 | 14.3 | 99.0 | 23.5 | 61.4 | 161 | 223 |
| `shooter` | 16.4 | 15.6 | 31.1 | 51.3 | 45.5 | 231 | 252 |
| `relay` | 14.5 | 16.2 | 57.5 | 43.4 | 51.5 | 200 | 226 |
| `collector` | 16.5 | 17.3 | 79.9 | 35.0 | 70.9 | 170 | 231 |
| `sorter` | 48.3 | 48.7 | 123 | 100 | 149 | 283 | 542 |
| `match` | 55.0 | 55.8 | 118 | 252 | 126 | 478 | 1,248 |

#### シナリオの p99.9（ns / tick）

| ケース | kodama | kodama_unoptimized | active_logic | bonsai | fluid | npbehave | unity_behavior |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `delivery` | 96.9 | 103 | 3,725 | 531 | 209 | 3,641 | 1,581 |
| `shooter` | 59.4 | 59.4 | 62.5 | 2,778 | 147 | 3,991 | 1,588 |
| `relay` | 93.8 | 122 | 188 | 2,791 | 194 | 3,794 | 1,234 |
| `collector` | 144 | 150 | 222 | 516 | 300 | 3,803 | 2,022 |
| `sorter` | 306 | 319 | 400 | 3,197 | 791 | 5,653 | 8,100 |
| `match` | 234 | 250 | 366 | 6,738 | 484 | 6,906 | 9,572 |

#### シナリオの確保（byte / tick）

| ケース | kodama | kodama_unoptimized | active_logic | bonsai | fluid | npbehave | unity_behavior |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `delivery` | 0 | 0 | 20.6 | 2.8 | 0 | 11.9 | 0 |
| `shooter` | 0 | 0 | 0 | 19.5 | 0 | 46.0 | 0 |
| `relay` | 0 | 0 | 0 | 17.9 | 0 | 20.6 | 0 |
| `collector` | 0 | 0 | 0 | 2.8 | 0 | 16.6 | 0 |
| `sorter` | 0 | 0 | 0 | 34.7 | 0 | 44.8 | 0 |
| `match` | 0 | 0 | 0 | 113 | 0 | 136 | 0 |

#### 個体を作る・多数を動かす

| ケース | kodama | kodama_unoptimized | active_logic | bonsai | fluid | npbehave | unity_behavior |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `instantiate`（µs） | 3.8 | 4.0 | 0.4 | 102 | 2.9 | 4.3 | 128 |
| `instantiate` の確保（byte） | 2,593 | 2,568 | 467 | 6,099 | 3,572 | 4,960 | 10,179 |
| `crowd` 100 体（µs / フレーム） | 2.1 | 2.1 | 10.5 | 3.3 | 6.3 | 10.0 | 23.1 |
| `crowd` 1,000 体（µs / フレーム） | 33.1 | 29.3 | 106 | 55.2 | 79.5 | 196 | 257 |
| `crowd` 10,000 体（µs / フレーム） | 518 | 521 | 1,240 | 1,041 | 1,513 | 20,381 | 4,484 |

### Mono

#### 単一処理系（ns）

| ケース | kodama | kodama_unoptimized | active_logic | bonsai | fluid | npbehave | unity_behavior |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `leaf` | 20.1 | 20.0 | 3.8 | 42.5 | 47.4 | 876 | 324 |
| `wide` 1 | 20.0 | 42.9 | 4.0 | 103 | 56.4 | 893 | 545 |
| `wide` 16 | 163 | 400 | 29.5 | 1,109 | 264 | 1,134 | 3,958 |
| `wide` 256 | 2,324 | 6,078 | 447 | 16,831 | 3,430 | 9,410 | 56,265 |
| `wide` 1024 | 9,351 | 24,872 | 1,762 | 67,364 | 13,798 | 37,201 | 224,753 |
| `depth` 1 | 13.0 | 13.0 | 5.9 | 20.4 | 23.5 | 205 | 137 |
| `depth` 16 | 13.0 | 13.0 | 36.0 | 19.3 | 152 | 210 | 323 |
| `depth` 64 | 13.0 | 13.0 | 132 | 19.4 | 580 | 208 | 938 |
| `depth` 200 | 13.0 | 13.0 | 440 | 19.3 | 2,437 | 209 | 2,654 |
| `check` 1 | 14.9 | 15.1 | 5.3 | 19.4 | 23.4 | 262 | 252 |
| `check` 16 | 62.4 | 63.2 | 33.3 | 19.3 | 180 | 1,077 | 2,280 |
| `check` 64 | 224 | 237 | 133 | 19.4 | 681 | 3,666 | 11,503 |
| `check` 200 | 673 | 716 | 451 | 19.4 | 2,581 | 10,972 | 57,195 |
| `script` 1 | 22.2 | 47.3 | 3.9 | 101 | 55.8 | 885 | 559 |
| `script` 16 | 51.5 | 460 | 31.3 | 1,144 | 268 | 1,123 | 4,032 |
| `script` 64 | 167 | 1,772 | 118 | 4,238 | 897 | 2,039 | 15,058 |
| `script` 256 | 592 | 7,704 | 447 | 17,400 | 3,382 | 9,370 | 59,172 |
| `subtree` 1 | 13.2 | 13.2 | - | - | - | - | - |
| `subtree` 16 | 13.2 | 13.2 | - | - | - | - | - |
| `subtree` 64 | 13.2 | 13.2 | - | - | - | - | - |
| `subtree` 200 | 13.2 | 13.2 | - | - | - | - | - |

#### シナリオの p50（ns / tick）

| ケース | kodama | kodama_unoptimized | active_logic | bonsai | fluid | npbehave | unity_behavior |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `delivery` | 15.6 | 15.6 | 96.9 | 21.9 | 59.4 | 272 | 309 |
| `shooter` | 15.6 | 15.6 | 37.5 | 21.9 | 37.5 | 291 | 275 |
| `relay` | 15.6 | 18.8 | 71.9 | 21.9 | 50.0 | 291 | 284 |
| `collector` | 18.8 | 18.8 | 106 | 21.9 | 62.5 | 288 | 297 |
| `sorter` | 40.6 | 40.6 | 144 | 31.2 | 119 | 369 | 475 |
| `match` | 43.8 | 46.9 | 162 | 25.0 | 125 | 431 | 600 |

#### シナリオの平均（ns / tick）

| ケース | kodama | kodama_unoptimized | active_logic | bonsai | fluid | npbehave | unity_behavior |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `delivery` | 20.0 | 19.7 | 201 | 33.2 | 59.5 | 306 | 324 |
| `shooter` | 23.4 | 23.2 | 39.8 | 67.6 | 43.5 | 425 | 372 |
| `relay` | 23.0 | 23.6 | 69.8 | 56.4 | 51.8 | 366 | 334 |
| `collector` | 23.1 | 24.4 | 107 | 43.2 | 65.0 | 329 | 335 |
| `sorter` | 53.6 | 54.0 | 144 | 131 | 155 | 498 | 759 |
| `match` | 77.1 | 78.2 | 139 | 336 | 136 | 807 | 1,832 |

#### シナリオの p99.9（ns / tick）

| ケース | kodama | kodama_unoptimized | active_logic | bonsai | fluid | npbehave | unity_behavior |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `delivery` | 147 | 150 | 6,125 | 756 | 212 | 4,041 | 2,534 |
| `shooter` | 100 | 103 | 150 | 5,494 | 147 | 8,528 | 2,600 |
| `relay` | 156 | 166 | 219 | 5,409 | 234 | 7,319 | 1,906 |
| `collector` | 222 | 234 | 369 | 716 | 284 | 3,997 | 3,191 |
| `sorter` | 422 | 428 | 575 | 4,188 | 912 | 11,128 | 11,153 |
| `match` | 369 | 369 | 466 | 9,819 | 566 | 12,534 | 13,856 |

#### シナリオの確保（byte / tick）

| ケース | kodama | kodama_unoptimized | active_logic | bonsai | fluid | npbehave | unity_behavior |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `delivery` | 0 | 0 | 18.1 | 2.4 | 0 | 10.5 | 0 |
| `shooter` | 0 | 0 | 0 | 17.0 | 0 | 40.2 | 0 |
| `relay` | 0 | 0 | 0 | 15.7 | 0 | 18.0 | 0 |
| `collector` | 0 | 0 | 0 | 2.5 | 0 | 14.6 | 0 |
| `sorter` | 0 | 0 | 0 | 30.2 | 0 | 39.2 | 0 |
| `match` | 0 | 0 | 0 | 98.6 | 0 | 119 | 0 |

#### 個体を作る・多数を動かす

| ケース | kodama | kodama_unoptimized | active_logic | bonsai | fluid | npbehave | unity_behavior |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `instantiate`（µs） | 4.0 | 3.9 | 0.5 | 97.6 | 3.4 | 4.4 | 199 |
| `instantiate` の確保（byte） | 2,241 | 2,257 | 291 | 4,858 | 2,802 | 4,166 | 9,605 |
| `crowd` 100 体（µs / フレーム） | 3.2 | 3.3 | 20.5 | 4.3 | 7.9 | 14.0 | 33.9 |
| `crowd` 1,000 体（µs / フレーム） | 36.7 | 37.5 | 210 | 61.5 | 88.3 | 258 | 359 |
| `crowd` 10,000 体（µs / フレーム） | 519 | 557 | 2,740 | 1,096 | 1,354 | 14,670 | 5,170 |

### 読み取れること

- シナリオ 6 種の平均と、多数の個体を動かすケースは、Mono でも IL2CPP でも kodama が最も速い. 毎 tick の確保は 0（Fluid・Unity Behavior も 0）
- `sorter` と `match` の p50 は Bonsai のほうが速い. 条件を毎 tick 確かめないので、何も変わらない tick が軽い. 値が変わった tick は重く、平均と p99.9 は kodama のほうが小さい
- 深さ（`depth`）には影響されない. 実行中の葉から再開するため
- Active Logic は `leaf`・`wide`・`script`・`check` と `instantiate` で kodama より速い. ノードのオブジェクトを持たず、ツリーがそのまま C# の式になるため. 定義ファイルやエディタでツリーを変えることはできない
- `instantiate` は Fluid（IL2CPP で約 0.8 倍）にも負ける. 1 体あたり約 4 µs なので、多数を同じフレームに作るときだけ効く
- Bonsai は `check` を何段重ねても変わらず、段が多いと kodama より速い. 条件を毎 tick 確かめず、値が変わったと知らされたときだけ確かめるため

## 比較の注意点

- **配達ロボットの動きは kodama だけ少し違う.** kodama は 1 tick に 1 つの Action しか進めない（C++ 版と同じ）が、ほかは葉が終わると同じ tick のうちに次の葉へ進む. そのため、20 万 tick で配達した数は kodama が 1,363、ほかはすべて 1,191 になる. `delivery` と `crowd` の 1 tick の仕事量はそろっていない
- 葉と条件が読み書きする値は、kodama と Unity Behavior ではそれぞれの Blackboard、ほかではただのフィールドに置く. ロボコンのシナリオでは、Unity Behavior もフィールドに置く. ほかのライブラリに有利な側にしている
- ロボコンの XML は C++ 版の写し. 1 つのプロジェクトで名前が重なるノードと部分ツリーだけ改名した（`Grasp` → `CloseGripper`、`Charge` → `ChargeBattery`、`Collect`・`Recharge` → `CollectorCollect` など）
- Bonsai の確保には、条件の購読と解除（このベンチで書いた C# のイベント）の分も入っている
- `subtree` は kodama だけ. 引数を渡せる部分ツリーがそろわないため
- `depth` は最適化で `Sequence` の入れ子が畳まれるので、`kodama_unoptimized` も見ること
- 標準にないノードは自作した. Fluid は条件の再評価・`Retry`・`Timeout`、NPBehave・Bonsai・Unity Behavior は `Retry`

ライブラリごとの扱い:

| ライブラリ | |
| --- | --- |
| NPBehave | `Clock` の 1 回の更新を 1 tick とする. 条件は間隔 0 で毎 tick 確かめる. `crowd` では標準の使い方どおり、1 つの `Clock` を全員で共有する |
| Bonsai | 1 回の `Update` でノードを 1 つしか進めないので、根が終わるか葉が Running を返すまでを 1 tick とする. 標準の `TimeLimit` は子を実行しないため、直したものを使う |
| Active Logic | 個数や深さを変えるケースはループと再帰で書く. Release でも `Timeout` が毎 tick ログの文字列を作るので、`status.log` を切る |
| Unity Behavior | ふつうはエディタのグラフで作るが、internal の型を使って同じ実行時のグラフをコードで組み立てる. 標準の繰り返しは 1 フレームに 1 回しか進まないため、tick の番号で同じことをするものに替える |

### 得点

ロボコンのシナリオで、同じように動いたかを確かめるための値（20 万 tick. Mono と IL2CPP で同じ）.

| | kodama | kodama_unoptimized | active_logic | bonsai | fluid | npbehave | unity_behavior | C++ 版 kodama |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `shooter` | 5,049 | 5,049 | 5,049 | 5,049 | 5,049 | 5,049 | 5,049 | 5,049 |
| `relay` | 1,036 | 1,036 | 1,171 | 1,171 | 1,171 | 1,171 | 1,240 | 1,036 |
| `collector` | 1,687 | 1,687 | 1,711 | 1,711 | 1,711 | 1,711 | 1,686 | 1,687 |
| `sorter` | 2,640 | 2,640 | 2,740 | 2,677 | 2,677 | 2,369 | 2,746 | 2,640 |
| `match` | 2,127 | 2,127 | 2,217 | 2,195 | 2,195 | 2,195 | 2,235 | 2,127 |

kodama は 5 種とも C++ 版と一致する. ほかのライブラリとの差は、次の動きの違いによる.

- kodama は 1 tick に 1 つの Action しか進めない
- Active Logic には中断を知らせる仕組みがなく、中断されたゴールを取り消せない. C++ 版の BrainTree と同じ扱いで、得点も BrainTree と一致する
- NPBehave は、葉を進めてから条件を確かめる. ほかは条件が先
- Unity Behavior は、根が終わった tick のうちに次の周を始める. ほかは次の tick から
