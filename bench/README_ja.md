# ベンチマーク

kodama-cs の 1 tick の時間・GC の確保・個体を作る時間を、Unity の Player ビルド（Mono・IL2CPP）で測る.

## 実行

```
python bench/run.py <Unity.exe のパス> --affinity 0xFFF
```

Mono と IL2CPP の Player をビルドし、エンジンごとに別のプロセスで測って、`results/results.csv` と表にした `results/summary.md` を書く（Windows 用）. `--affinity` は使う論理コアのマスクで、P コアと E コアが混ざる CPU では P コアだけにする.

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
