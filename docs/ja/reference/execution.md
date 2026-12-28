# 実行モデル

1 tick の中で何がどの順に起きるか.

## tick の流れ

`Tree.Tick()` は、根からではなく、前の tick で `Running` だったノードから続ける.

1. 実行中の経路にある `While`・`Timeout`・[`Check` を上書きしたノード](custom-nodes.md#check)を、根に近い順に確かめる
2. どれかが終わりなら、その下をすべて中断し、そのノードの結果を親に渡す
3. どれも続行なら、実行中の葉を tick する
4. 葉が終わったら結果を親に渡す. 親は、次の子に入るか、自分も終わるかを決める. これを、`Running` で留まるか、根が終わるまで続ける

実行中のノードより前にある兄弟や、`Sequence`・`Fallback`・`If` の判断は、毎 tick やり直さない. tick の時間がツリーの深さで増えないのはこのため.

## Status

| 値 | 意味 |
| --- | --- |
| `Running` | 途中 |
| `Success` | 成功して終わった |
| `Failure` | 失敗して終わった |
| `Idle` | 動いていない. 終わった、または `Halt()` したツリーの `Tick()` が返す |

根が終わると、ツリーは `Reset()` されるまで `Idle` を返し続け、何もしない.

## 中断

ノードは、次のときに中断される.

- 上の `While` の条件が偽になった、`Timeout` の時間が過ぎた、`Check()` が終わりを返した
- `Parallel` がほかの子の結果で終わった
- `Tree.Halt()`・`Tree.Reset()` を呼んだ、`KodamaRunner` を無効にした

中断は葉から根の順に伝わる. `ActionNode` では、`Running` を返したことがある場合に `OnHalt()` が呼ばれる. 自分で `Success`・`Failure` を返して終わったときは呼ばれない.

## While の条件を評価するとき

`While` の条件は、入ったとき・子が `Success` して入り直すとき・実行中に確かめるときに評価される.

実行中の確認は、条件が読むキーの値が変わった tick だけ行う. ただし、結果がポートの値だけで決まるとは言えない `ScriptFunction` を含む条件は、毎 tick 評価する. 詳細は [ScriptFunction](custom-nodes.md#scriptfunction).

入った tick では、入るときの1回だけ.

## 時刻

`Sleep`・`Delay`・`Timeout` と自作のノードは、同じ `Context.Now` を使う. 値は `Time.timeAsDouble`（秒）で、1 tick の間は変わらない. `Ignore Time Scale` を有効にすると `Time.unscaledTimeAsDouble` になる.

時間が来たかは tick のときにしか調べないので、実際に進むのは、時間を過ぎて最初の tick.

## 例外

ノードが投げた例外は、`Tick()` からそのまま出る. `KodamaRunner`・`KodamaTickGroup` で動かしていれば Console に出て、ほかのツリーは動き続ける.

ツリーは止まらず、次の tick で例外を投げたノードをもう一度実行する.

- `OnTick()` で投げた場合、`OnStart()` は呼び直さない
- `OnStart()` で投げた場合は `OnStart()` から

失敗として扱うなら、ノードの中で捕まえて `Failure` を返す.

## GC とスレッド

- 組み込みのノードと式は、tick 中にヒープを確保しない
- 例外は、`IEquatable<T>` のない struct を `While` の条件が読むキーに書いたとき. 値の比較でボックス化する
- ツリーと Blackboard はメインスレッド専用
