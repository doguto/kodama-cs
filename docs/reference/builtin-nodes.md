# Built-in nodes

| Kind | Nodes |
| --- | --- |
| Control | [Sequence](#sequence), [SequenceWithMemory](#sequencewithmemory), [Fallback](#fallback), [Parallel](#parallel), [ParallelAll](#parallelall), [IfElse](#ifelse), [Switch](#switch) |
| Decorator | [If](#if), [While](#while), [Repeat](#repeat), [Retry](#retry), [KeepRunningUntilFailure](#keeprunninguntilfailure), [Timeout](#timeout), [Delay](#delay), [Inverter](#inverter), [ForceSuccess](#forcesuccess-forcefailure), [ForceFailure](#forcesuccess-forcefailure) |
| Leaf | [Sleep](#sleep), [Script](#script), [AlwaysSuccess](#alwayssuccess-alwaysfailure), [AlwaysFailure](#alwayssuccess-alwaysfailure) |
| Others | [SubTree](tree-definition.md#subtree), [Variable](tree-definition.md#variable) |

- Control nodes have one or more children, decorators have exactly one, and leaves have none
- Numeric attributes accept integer literals only. Only `milliseconds` of `Sleep` accepts a key
- Attributes not in the tables are errors

The examples are excerpts. Keys used only in expressions need a [`<Variable>`](tree-definition.md#variable) at the top of the tree.

## Sequence

Runs its children in order. `Failure` as soon as one fails; `Success` if all succeed.

```xml
<Sequence>
  <MoveTo goal="{door}"/>
  <OpenDoor/>
  <MoveTo goal="{room}"/>
</Sequence>
```

The next tick continues from the `Running` child without looking at the earlier ones again. Entered again after finishing, it starts from the first child.

## SequenceWithMemory

Same as `Sequence`, but when entered again after a `Failure`, it starts from the child that failed. Use it with `Retry` to retry only the failed step.

```xml
<Retry attempts="3">
  <SequenceWithMemory>
    <MoveTo goal="{door}"/>
    <OpenDoor/>
  </SequenceWithMemory>
</Retry>
```

It goes back to the first child when all succeed or when it is halted.

## Fallback

Tries its children in order. `Success` as soon as one succeeds; `Failure` if all fail.

```xml
<Fallback>
  <OpenDoor/>
  <BreakDoor/>
</Fallback>
```

It does not go back even if the condition of an earlier child becomes true later. To switch by priority, [wrap each child in `While`](../tutorial/enemy-ai.md#step-4-chase).

## Parallel

Runs its children concurrently. Finishes when the number of successes or failures reaches its threshold, and halts the rest.

| Attribute | Default | Content |
| --- | --- | --- |
| `success_count` | Number of children | `Success` when this many children succeed |
| `failure_count` | 1 | `Failure` when this many children fail |

```xml
<Parallel success_count="1">
  <MoveTo goal="{goal}"/>
  <Sleep milliseconds="5000"/>
</Parallel>
```

- Children are ticked in the order written. If the result is decided partway, later children do not run on that tick
- Finished children do not run again until the whole node finishes
- Negative values count from the end: `-1` is the number of children, `-2` one less. `0` is the default
- If `success_count` can no longer be reached even if the rest succeed, it returns `Failure` without waiting for `failure_count`
- If both would be reached on the same tick, the earlier child decides

## ParallelAll

Runs its children concurrently and waits until all finish.

| Attribute | Default | Content |
| --- | --- | --- |
| `max_failures` | 1 | `Failure` if at least this many children fail, otherwise `Success`. Negative values work as in `Parallel` |

By default no failure is allowed. To allow one, write `2`.

## IfElse

Evaluates the condition on entry and runs the first child if true, the second if false. Returns the result of that child. Exactly two children.

| Attribute | Default | Content |
| --- | --- | --- |
| `if` | Required | [Condition](script.md) |

```xml
<IfElse if="ammo &gt; 0">
  <Attack target="{player}"/>
  <Reload/>
</IfElse>
```

## Switch

On entry, compares `variable` with `case_1` onward and runs the child of the first equal case. If none is equal, runs the last child. The number of children is the number of cases + 1.

| Attribute | Default | Content |
| --- | --- | --- |
| `variable` | Required | Key to compare, with `{}` |
| `case_1`, `case_2`… | `case_1` is required | Value to compare. A literal or `{key}` |

```xml
<Switch variable="{state}" case_1="patrol" case_2="alert">
  <SubTree id="Patrol"/>
  <SubTree id="Alert"/>
  <AlwaysFailure/>
</Switch>
```

- Case literals are read as the type of `variable`. If `state` is a string, `1` is also a string
- `variable` can be a key of int, float, bool or string
- With a number, as in `Switch2` or `Switch3`, the number of cases is checked against it
- Cases must be numbered from 1 without gaps

## If

Evaluates the condition on entry. Runs the child if true; otherwise finishes with `else` without entering the child.

| Attribute | Default | Content |
| --- | --- | --- |
| `if` | Required | [Condition](script.md) |
| `else` | `Success` | Result when false. `Success` or `Failure` |

The condition is evaluated only on entry. To keep watching it while the child runs, use `While`.

To make the condition itself decide a `Fallback` or `Sequence`, set `else="Failure"`.

```xml
<Fallback>
  <If if="hp &gt; 30" else="Failure">
    <SubTree id="Fight"/>
  </If>
  <SubTree id="Flee"/>
</Fallback>
```

## While

Repeats its child while the condition is true.

| Attribute | Default | Content |
| --- | --- | --- |
| `if` | Required | [Condition](script.md) |
| `else` | `Failure` | Result when the condition becomes false. `Success` or `Failure` |
| `loop_count` | `-1` | `Success` after the child succeeds this many times. `-1` is infinite. `0` is not allowed |

| Event | Behavior |
| --- | --- |
| The condition is false on entry | Returns `else` without entering the child |
| The condition becomes false while the child is running | Halts the child and returns `else` |
| The child succeeds | `Success` if the count is reached. Otherwise evaluates the condition and, if true, enters the child again within the same tick |
| The child fails | `Failure` |

While the condition stays true, if the child has only `Script` and `SyncActionNode` leaves, the tick never ends and Unity freezes. To repeat forever, use [`KeepRunningUntilFailure`](#keeprunninguntilfailure).

## Repeat

Repeats while its child succeeds.

| Attribute | Default | Content |
| --- | --- | --- |
| `cycles` | Required | `Success` after this many successes. Negative values are infinite |

`Failure` as soon as the child fails. The child runs at least once (`0` is the same as `1`). It is entered again within the same tick. When repeating infinitely, if the child has only `Script` and `SyncActionNode` leaves, the tick never ends and Unity freezes.

## Retry

Repeats while its child fails.

| Attribute | Default | Content |
| --- | --- | --- |
| `attempts` | Required | `Failure` after this many failures. Negative values are infinite |

`Success` as soon as the child succeeds. The child runs at least once. It is entered again within the same tick; to leave an interval, put a `Sleep` or `Delay` in the child. When repeating infinitely, if the child has only `Script` and `SyncActionNode` leaves, the tick never ends and Unity freezes.

`RetryUntilSuccessful` is an alias.

## KeepRunningUntilFailure

If its child succeeds, stays `Running` and enters it again on the next tick. `Failure` if the child fails. It never finishes with `Success`.

Use it with `ForceSuccess` at the root of a tree that runs forever.

```xml
<KeepRunningUntilFailure>
  <ForceSuccess>
    <SubTree id="Brain"/>
  </ForceSuccess>
</KeepRunningUntilFailure>
```

## Timeout

If its child does not finish in time, halts it and returns `Failure`. Otherwise returns the child's result.

| Attribute | Default | Content |
| --- | --- | --- |
| `milliseconds` | Required | Time limit. If 0 or less, `Failure` without running the child |

The time is checked before the child. If the time has passed, the result is `Failure` even if the child would have finished on that tick.

## Delay

Waits, then runs its child. Returns the child's result.

| Attribute | Default | Content |
| --- | --- | --- |
| `milliseconds` | Required | Time to wait. No wait if 0 or less |

`Running` while waiting. It waits again on every entry.

## Inverter

Turns the child's `Success` into `Failure`, and `Failure` into `Success`.

## ForceSuccess, ForceFailure

When the child finishes, returns `Success` (`Failure` for `ForceFailure`) regardless of its result. `Running` while the child is `Running`.

## Sleep

`Running` until the time passes, then `Success`. `Wait` is an alias.

| Attribute | Default | Content |
| --- | --- | --- |
| `milliseconds` | Required | Time to wait. It is an `int` port, so `{key}` also works |

Counts as an `ActionNode`. The value is read once on entry. If 0 or less, it finishes on the tick of entry.

## Script

Runs [assignments](script.md#assignment) in order and returns `Success`.

| Attribute | Default | Content |
| --- | --- | --- |
| `code` | Required | Assignments separated by `;` |

```xml
<Script code="retry := 0; state := 'alert'"/>
```

## AlwaysSuccess, AlwaysFailure

Does nothing and returns `Success` (`Failure` for `AlwaysFailure`).

## BehaviorTree.CPP attribute names

These names are also accepted.

| Node | Attribute | BehaviorTree.CPP name |
| --- | --- | --- |
| `Repeat` | `cycles` | `num_cycles` |
| `Retry` | `attempts` | `num_attempts` |
| `Timeout` | `milliseconds` | `msec` |
| `Delay` | `milliseconds` | `delay_msec` |

`else` can also be written `SUCCESS` or `FAILURE`. `ReactiveSequence`, `ReactiveFallback`, `Condition` and `Precondition` do not exist; writing them gives an error that shows what to use instead.
