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

## 1 tick に ActionNode は1つ

1 tick に `OnTick()` を呼ばれる `ActionNode` は1つまで. `ActionNode` が終わって次の `ActionNode` に進んだときは、次の tick に始まる. 1 tick の仕事量を抑えるため.

```xml
<Sequence>
  <Script code="n := 0"/>
  <MoveTo goal="1,0,0"/>
  <Script code="n := 1"/>
  <MoveTo goal="2,0,0"/>
</Sequence>
```

| tick | 実行されるもの |
| --- | --- |
| 1 | `n := 0`、1つめの `MoveTo` |
| … | 1つめの `MoveTo` |
| N（1つめが `Success`） | 1つめの `MoveTo`、`n := 1` |
| N + 1 | 2つめの `MoveTo` |

| 数えるもの | 数えないもの |
| --- | --- |
| `ActionNode` を継承したノード | `SyncActionNode` を継承したノード |
| `Sleep`・`Wait` | `Script`・`AlwaysSuccess`・`AlwaysFailure` |
| `Parallel`・`ParallelAll` | ほかの制御ノードとデコレータ、条件 |

`Parallel`・`ParallelAll` は、自身が1つと数えられる. 中の子は子ごとに別に数え、子1つにつき 1 tick に1つまで.

### Chain Actions

`KodamaRunner` の `Chain Actions` か `Instantiate` の `chainActions` を有効にすると、上の制限がなくなり、`ActionNode` が終わった tick のうちに次の `ActionNode` が始まる. `Parallel` の中と後も同じ. 弾幕や音楽との同期のように、切り替えの1フレームの遅れが積み重なると困るときに使う.

すぐ終わる `ActionNode` だけを無限に繰り返すと、`Script` と同じように tick が終わらなくなる.

## 同じ tick での繰り返し

`Repeat`・`Retry`・`While` は、子が終わると同じ tick の中で入り直す. 子に `ActionNode` があれば、上の制限でそこで tick が終わる.

::: danger
回数が無限で、子が `Script` や `SyncActionNode` だけだと、tick が終わらず Unity が固まる. ずっと繰り返すなら、次の tick まで待つ `KeepRunningUntilFailure` を使う.
:::

## 中断

ノードは、次のときに中断される.

- 上の `While` の条件が偽になった、`Timeout` の時間が過ぎた、`Check()` が終わりを返した
- `Parallel` がほかの子の結果で終わった
- `Tree.Halt()`・`Tree.Reset()` を呼んだ、`KodamaRunner` を無効にした

中断は葉から根の順に伝わる. `ActionNode` では、`Running` を返したことがある場合に `OnHalt()` が呼ばれる. 自分で `Success`・`Failure` を返して終わったときは呼ばれない.

中断のあとに次の `ActionNode` に進む場合は、同じ tick で始まる.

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
