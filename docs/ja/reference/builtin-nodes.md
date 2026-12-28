# 組み込みノード

| 種類 | ノード |
| --- | --- |
| 制御 | [Sequence](#sequence)・[SequenceWithMemory](#sequencewithmemory)・[Fallback](#fallback)・[Parallel](#parallel)・[ParallelAll](#parallelall)・[IfElse](#ifelse)・[Switch](#switch) |
| デコレータ | [If](#if)・[While](#while)・[Repeat](#repeat)・[Retry](#retry)・[KeepRunningUntilFailure](#keeprunninguntilfailure)・[Timeout](#timeout)・[Delay](#delay)・[Inverter](#inverter)・[ForceSuccess](#forcesuccess-・-forcefailure)・[ForceFailure](#forcesuccess-・-forcefailure) |
| 葉 | [Sleep](#sleep)・[Script](#script)・[AlwaysSuccess](#alwayssuccess-・-alwaysfailure)・[AlwaysFailure](#alwayssuccess-・-alwaysfailure) |
| その他 | [SubTree](tree-definition.md#subtree)・[Variable](tree-definition.md#variable) |

- 制御ノードの子は1つ以上、デコレータの子はちょうど1つ、葉に子は書けない
- 数の属性は整数リテラルのみ. キーを書けるのは `Sleep` の `milliseconds` だけ
- 表にない属性を書くとエラー

例は抜粋. 式だけで使うキーは、ツリーの先頭に [`<Variable>`](tree-definition.md#variable) が要る.

## Sequence

子を順に実行する. `Failure` が出たらそこで `Failure`. すべて `Success` なら `Success`.

```xml
<Sequence>
  <MoveTo goal="{door}"/>
  <OpenDoor/>
  <MoveTo goal="{room}"/>
</Sequence>
```

次の tick では `Running` の子から続け、前の子は見直さない. 終わったあとにまた入ると、最初の子から.

## SequenceWithMemory

`Sequence` と同じ. ただし、`Failure` のあとにまた入ると、失敗した子から始める. `Retry` で、終わった手順をやり直さずに失敗した所だけ試し直すときに使う.

```xml
<Retry attempts="3">
  <SequenceWithMemory>
    <MoveTo goal="{door}"/>
    <OpenDoor/>
  </SequenceWithMemory>
</Retry>
```

すべて `Success` になるか、実行中に中断されると、最初の子に戻る.

## Fallback

子を順に試す. `Success` が出たらそこで `Success`. すべて `Failure` なら `Failure`.

```xml
<Fallback>
  <OpenDoor/>
  <BreakDoor/>
</Fallback>
```

前の子の条件が後から真になっても戻らない. 優先順位で切り替えるには、[それぞれを `While` で囲む](../tutorial/enemy-ai.md#step-4-追跡する).

## Parallel

子を同時に進める. 成功か失敗の数がしきい値に達したら終わり、残りの子は中断.

| 属性 | 既定 | 内容 |
| --- | --- | --- |
| `success_count` | 子の数 | この数の子が `Success` なら `Success` |
| `failure_count` | 1 | この数の子が `Failure` なら `Failure` |

```xml
<Parallel success_count="1">
  <MoveTo goal="{goal}"/>
  <Sleep milliseconds="5000"/>
</Parallel>
```

- 子は書いた順に tick する. 途中で決まれば、後ろの子はその tick では実行しない
- 終わった子は、全体が終わるまで実行し直さない
- 負の値は後ろから数える. `-1` は子の数、`-2` はその1つ前. `0` は既定値
- 残りがすべて成功しても `success_count` に届かなくなったら、`failure_count` を待たずに `Failure`
- 同じ tick で両方に達したら、先の子の結果で決まる

## ParallelAll

子を同時に進め、すべて終わるまで待つ.

| 属性 | 既定 | 内容 |
| --- | --- | --- |
| `max_failures` | 1 | `Failure` の数がこれ以上なら `Failure`. それ以外は `Success`. 負の値は `Parallel` と同じ |

失敗を許さないのが既定. 1つまで許すなら `2`.

## IfElse

入ったときに条件を評価し、真なら1つめ、偽なら2つめの子を実行. 結果は実行した子の結果. 子は2つ.

| 属性 | 既定 | 内容 |
| --- | --- | --- |
| `if` | 必須 | [条件](script.md) |

```xml
<IfElse if="ammo &gt; 0">
  <Attack target="{player}"/>
  <Reload/>
</IfElse>
```

## Switch

入ったときに `variable` を `case_1` から順に比べ、最初に等しいものの子を実行. どれとも等しくなければ最後の子. 子は case の数 + 1.

| 属性 | 既定 | 内容 |
| --- | --- | --- |
| `variable` | 必須 | 比べるキー. `{}` を付ける |
| `case_1`・`case_2`… | `case_1` は必須 | 比べる値. リテラルか `{key}` |

```xml
<Switch variable="{state}" case_1="patrol" case_2="alert">
  <SubTree id="Patrol"/>
  <SubTree id="Alert"/>
  <AlwaysFailure/>
</Switch>
```

- case のリテラルは `variable` の型で読む. `state` が string なら `1` も文字列
- `variable` にできるのは int・float・bool・string のキー
- `Switch2`・`Switch3` のように数を付けると、case の数がその数であることを検査する
- case の番号は 1 から続ける

## If

入ったときに条件を評価し、真なら子を実行. 偽なら子に入らず `else` の結果で終わる.

| 属性 | 既定 | 内容 |
| --- | --- | --- |
| `if` | 必須 | [条件](script.md) |
| `else` | `Success` | 偽のときの結果. `Success` か `Failure` |

条件を見るのは入ったときだけ. 子の実行中も見張るなら `While`.

条件そのものを `Fallback` や `Sequence` の判断に使うなら、`else="Failure"` にする.

```xml
<Fallback>
  <If if="hp &gt; 30" else="Failure">
    <SubTree id="Fight"/>
  </If>
  <SubTree id="Flee"/>
</Fallback>
```

## While

条件が真の間、子を繰り返す.

| 属性 | 既定 | 内容 |
| --- | --- | --- |
| `if` | 必須 | [条件](script.md) |
| `else` | `Failure` | 条件が偽になったときの結果. `Success` か `Failure` |
| `loop_count` | `-1` | 子がこの回数 `Success` したら `Success`. `-1` は無限. `0` は不可 |

| 起きたこと | 動き |
| --- | --- |
| 入ったときに条件が偽 | 子に入らず `else` |
| 子の実行中に条件が偽になった | 子を中断して `else` |
| 子が `Success` | 回数に達していれば `Success`. それ以外は条件を評価し、真なら同じ tick で入り直す |
| 子が `Failure` | `Failure` |

条件が真のままで、子が `Script` や `SyncActionNode` だけだと、tick が終わらず Unity が固まる. ずっと繰り返すなら [`KeepRunningUntilFailure`](#keeprunninguntilfailure) を使う.

## Repeat

子が `Success` する間、繰り返す.

| 属性 | 既定 | 内容 |
| --- | --- | --- |
| `cycles` | 必須 | この回数 `Success` したら `Success`. 負の値は無限 |

子が `Failure` なら、そこで `Failure`. 子は少なくとも1回実行する（`0` は `1` と同じ）. 入り直しは同じ tick. 無限に繰り返すとき、子が `Script` や `SyncActionNode` だけだと、tick が終わらず Unity が固まる.

## Retry

子が `Failure` する間、繰り返す.

| 属性 | 既定 | 内容 |
| --- | --- | --- |
| `attempts` | 必須 | この回数 `Failure` したら `Failure`. 負の値は無限 |

子が `Success` なら、そこで `Success`. 子は少なくとも1回実行する. 入り直しは同じ tick. 間を空けるなら、子の中に `Sleep` や `Delay` を置く. 無限に繰り返すとき、子が `Script` や `SyncActionNode` だけだと、tick が終わらず Unity が固まる.

`RetryUntilSuccessful` は別名.

## KeepRunningUntilFailure

子が `Success` なら `Running` で留まり、次の tick で入り直す. 子が `Failure` なら `Failure`. `Success` で終わることはない.

ずっと動かすツリーの根に、`ForceSuccess` と組み合わせて使う.

```xml
<KeepRunningUntilFailure>
  <ForceSuccess>
    <SubTree id="Brain"/>
  </ForceSuccess>
</KeepRunningUntilFailure>
```

## Timeout

時間内に子が終わらなければ、子を中断して `Failure`. 終われば子の結果.

| 属性 | 既定 | 内容 |
| --- | --- | --- |
| `milliseconds` | 必須 | 制限時間. 0 以下なら子を実行せず `Failure` |

時間は子より先に調べる. 時間を過ぎた tick で子が終わるはずだったとしても、`Failure` になる.

## Delay

時間が経ってから子を実行. 結果は子の結果.

| 属性 | 既定 | 内容 |
| --- | --- | --- |
| `milliseconds` | 必須 | 待つ時間. 0 以下なら待たない |

待っている間は `Running`. 入るたびに待ち直す.

## Inverter

子の `Success` を `Failure` に、`Failure` を `Success` にする.

## ForceSuccess ・ ForceFailure

子が終わったら、結果に関係なく `Success`（`ForceFailure` は `Failure`）. 子が `Running` の間は `Running`.

## Sleep

時間が経つまで `Running`、その後 `Success`. `Wait` は別名.

| 属性 | 既定 | 内容 |
| --- | --- | --- |
| `milliseconds` | 必須 | 待つ時間. `int` のポートなので `{key}` も書ける |

`ActionNode` として数える. 値を読むのは入ったときの1回. 0 以下なら、入った tick で終わる.

## Script

[代入文](script.md#代入)を順に実行し、`Success`.

| 属性 | 既定 | 内容 |
| --- | --- | --- |
| `code` | 必須 | `;` で区切った代入文 |

```xml
<Script code="retry := 0; state := 'alert'"/>
```

## AlwaysSuccess ・ AlwaysFailure

何もせず、`Success`（`AlwaysFailure` は `Failure`）.

## BehaviorTree.CPP の属性名

次の名前でも書ける.

| ノード | 属性 | BehaviorTree.CPP の名前 |
| --- | --- | --- |
| `Repeat` | `cycles` | `num_cycles` |
| `Retry` | `attempts` | `num_attempts` |
| `Timeout` | `milliseconds` | `msec` |
| `Delay` | `milliseconds` | `delay_msec` |

`else` は `SUCCESS`・`FAILURE` とも書ける. `ReactiveSequence`・`ReactiveFallback`・`Condition`・`Precondition` はなく、書くと代わりの書き方を示すエラーになる.
