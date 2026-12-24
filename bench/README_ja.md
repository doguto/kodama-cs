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
| `delivery` | 配達ロボット（[`Delivery.kodama.xml`](Assets/Kodama/Resources/Delivery.kodama.xml)） | 1 tick の時間の平均・p50・p99 |
| `instantiate` | 配達ロボットを 1 体作る | 時間と確保量 |
| `crowd` | 配達ロボット n 体. 開始を 240 フレームに散らす | 1 フレームの時間の平均・p50・p99 |

`kodama_unoptimized` は、ビルド時の最適化を切ったもの. 最適化ありでは `Sequence` の入れ子が畳まれるなど、ツリーの形が変わる.

## 計測方法

- 設定: Release ビルド、Stripping は既定値. 1 つのエンジンを 3 回起動して測り、その中央値を取る
- `leaf`〜`subtree`: 100 tick 動かしてから、約 0.1 秒を 5 回測った中央値
- `delivery`: Windows の時計は 100 ns 刻みで 1 tick ずつは測れないため、同じ状態の 32 体を続けて tick し、32 で割る. 2,000 tick 動かしてから 20,000 tick を測る
- GC の確保: Player では回数を数えられないため、GC を止めてヒープの使用量の差を見る
- 時間: 1 フレームの中で何万 tick も回すので、`Time.timeScale` を 0 にして `Timeout` が切れないようにする
- 動作の確認: C++ 版と同じ 20 万 tick を動かし、配達した数が C++ 版と同じ 1,363 になることを確かめる（`summary.md` の「配達した数」）

## 結果

すべての数値は [`results/summary.md`](results/summary.md)、元のデータは [`results/results.csv`](results/results.csv). 単位は書いていなければ ns.

環境: Unity 6000.0.72f1・Windows 11・Core i7-13700H（P コアに固定）

### IL2CPP

| ケース | kodama | active_logic | bonsai | fluid | npbehave | unity_behavior |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `leaf` | 14.2 | 2.6 | 34.8 | 29.2 | 638 | 205 |
| `wide` 256 | 1,052 | 453 | 13,041 | 3,000 | 2,215 | 37,049 |
| `script` 256 | 847 | 445 | 13,215 | 2,969 | 2,178 | 40,111 |
| `depth` 200 | 6.4 | 469 | 15.3 | 2,156 | 88.7 | 1,893 |
| `check` 16 | 60.0 | 10.9 | 15.4 | 141 | 652 | 1,479 |
| `check` 200 | 702 | 83.1 | 15.3 | 1,771 | 7,259 | 37,514 |
| `delivery` 平均 | 14.5 | 105 | 23.1 | 60.7 | 169 | 216 |
| `delivery` p99 | 87.5 | 216 | 288 | 116 | 691 | 1,244 |
| `delivery` の確保（byte / tick） | 0 | 20.6 | 2.8 | 0 | 12.0 | 0 |
| `instantiate` | 4,255 | 392 | 101,608 | 2,918 | 4,067 | 130,729 |
| `instantiate` の確保（byte） | 2,736 | 434 | 6,275 | 3,580 | 4,936 | 10,326 |
| `crowd` 1,000 体（µs / フレーム） | 33.4 | 109 | 50.1 | 79.4 | 198 | 255 |
| `crowd` 10,000 体（µs / フレーム） | 523 | 1,272 | 1,083 | 1,437 | 19,746 | 4,504 |

### Mono

| ケース | kodama | active_logic | bonsai | fluid | npbehave | unity_behavior |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `leaf` | 19.9 | 3.5 | 42.1 | 47.4 | 881 | 324 |
| `wide` 256 | 2,359 | 453 | 17,260 | 3,372 | 9,416 | 56,911 |
| `script` 256 | 659 | 447 | 17,180 | 3,380 | 9,362 | 59,005 |
| `depth` 200 | 13.0 | 439 | 19.8 | 2,420 | 210 | 2,650 |
| `check` 16 | 57.0 | 33.8 | 19.8 | 187 | 1,049 | 2,283 |
| `check` 200 | 651 | 415 | 19.7 | 2,607 | 11,039 | 56,906 |
| `delivery` 平均 | 19.3 | 210 | 33.8 | 60.9 | 305 | 319 |
| `delivery` p99 | 128 | 866 | 403 | 131 | 1,131 | 1,950 |
| `delivery` の確保（byte / tick） | 0 | 18.1 | 2.4 | 0 | 10.5 | 0 |
| `instantiate` | 3,811 | 279 | 102,145 | 2,778 | 4,399 | 228,331 |
| `instantiate` の確保（byte） | 2,249 | 324 | 4,944 | 2,974 | 4,223 | 9,413 |
| `crowd` 1,000 体（µs / フレーム） | 35.9 | 212 | 63.8 | 90.4 | 271 | 371 |
| `crowd` 10,000 体（µs / フレーム） | 570 | 2,704 | 1,116 | 1,384 | 15,084 | 5,228 |

### 読み取れること

- kodama は、配達ロボットの 1 tick と多数の個体を動かすケースで最も速い. 毎 tick の確保は 0（Fluid・Unity Behavior も 0）
- 深さ（`depth`）には影響されない. 実行中の葉から再開するため
- Active Logic は `leaf`・`wide`・`script`・`check` と `instantiate` で kodama より速い. ノードのオブジェクトを持たず、ツリーがそのまま C# の式になるため. 定義ファイルやエディタでツリーを変えることはできない
- `instantiate` は Fluid（約 0.7 倍）にも負ける. 1 体あたり約 4 µs なので、多数を同じフレームに作るときだけ効く
- Bonsai は `check` を何段重ねても変わらず、段が多いと kodama より速い. 条件を毎 tick 確かめず、値が変わったと知らされたときだけ確かめるため

## 比較の注意点

- **配達ロボットの動きは kodama だけ少し違う.** kodama は 1 tick に 1 つの Action しか進めない（C++ 版と同じ）が、ほかは葉が終わると同じ tick のうちに次の葉へ進む. そのため、20 万 tick で配達した数は kodama が 1,363、ほかはすべて 1,191 になる. `delivery` と `crowd` の 1 tick の仕事量はそろっていない
- 葉と条件が読み書きする値は、kodama と Unity Behavior ではそれぞれの Blackboard、ほかではただのフィールドに置く. ほかのライブラリに有利な側にしている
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
