# 最適化

`Build` は、ツリーを同じ動きの速い形に書き換える. 書き方を工夫しなくてよいように、次のことが自動で行われる.

| 対象 | 書き換え |
| --- | --- |
| `SubTree` | 呼び先を展開 |
| 同じ種類の入れ子の `Sequence`・`SequenceWithMemory`・`Fallback` | 1つにまとめる |
| 子が1つの `Sequence`・`SequenceWithMemory`・`Fallback`・`Parallel`・`ParallelAll` | 子だけを残す |
| `Sequence`・`SequenceWithMemory` の中で隣り合う `Script` | 1つにまとめる |
| `Sequence`・`Fallback` の中で続く、すぐ終わる葉 | まとめて実行 |
| リテラルだけの式 | 先に計算 |
| 真偽が決まっている `If`・`IfElse`・`While`・`Switch` の case | 決まった側だけを残す |
| 重なった `Inverter`・`ForceSuccess`・`ForceFailure` | 1つにまとめる |
| 1回だけの `Repeat`・`Retry`、待たない `Delay` | 子だけを残す |
| `AlwaysSuccess`・`AlwaysFailure`、時間が 0 以下の `Timeout` | 結果を定数にし、届かないノードを消す |

自作のノードの順番や回数は変わらない. `ScriptFunction` だけは、結果に影響しなければ呼ばれないことがある.

リテラルを渡した `SubTree` にも効く. `<SubTree id="Fight" can_shoot="false"/>` なら、`Fight` の中の `If if="can_shoot"` は構築時に消える.

消えたノードは、[グラフエディタの Play 中の表示](graph-editor.md#play-中の表示)で薄く出る.

## 速さに効く書き方

- 種類ごとに1つの `TreeTemplate` を使い回す. `KodamaTreeAsset` から `Build` すれば自動
- 多数の個体は `KodamaTickGroup` で動かす
- すぐ終わる仕事は `ActionNode` ではなく `SyncActionNode` にする
- `While` の条件は、できればキーと[ポートの値だけで決まる `ScriptFunction`](custom-nodes.md#評価を省く条件) で書く. 値が変わらない tick では評価されない

比較は[ベンチマーク](https://github.com/doguto/kodama-cs/blob/main/bench/README_ja.md).
