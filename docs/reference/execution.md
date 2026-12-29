# Execution model

What happens within a tick, and in what order.

## Flow of a tick

`Tree.Tick()` does not start from the root. It continues from the node that was `Running` on the previous tick.

1. Checks each `While`, `Timeout` and [node that overrides `Check`](custom-nodes.md#check) on the running path, starting nearest the root
2. If one of them finishes, halts everything below it and passes its result to the parent
3. If all of them continue, ticks the running leaf
4. When the leaf finishes, passes the result to the parent, which enters the next child or finishes too. This repeats until a node stays `Running` or the root finishes

Siblings before the running node, and the decisions of `Sequence`, `Fallback` and `If`, are not redone every tick. This is why the tick time does not grow with the depth of the tree.

## Status

| Value | Meaning |
| --- | --- |
| `Running` | In progress |
| `Success` | Finished successfully |
| `Failure` | Finished with a failure |
| `Idle` | Not running. Returned by `Tick()` of a tree that has finished or was stopped with `Halt()` |

After the root finishes, the tree does nothing and keeps returning `Idle` until `Reset()`.

## One ActionNode per tick

At most one `ActionNode` has `OnTick()` called per tick. When an `ActionNode` finishes and execution moves to the next `ActionNode`, the next one starts on the next tick. This limits the work per tick.

```xml
<Sequence>
  <Script code="n := 0"/>
  <MoveTo goal="1,0,0"/>
  <Script code="n := 1"/>
  <MoveTo goal="2,0,0"/>
</Sequence>
```

| Tick | What runs |
| --- | --- |
| 1 | `n := 0`, the first `MoveTo` |
| … | The first `MoveTo` |
| N (the first succeeds) | The first `MoveTo`, `n := 1` |
| N + 1 | The second `MoveTo` |

| Counted | Not counted |
| --- | --- |
| Nodes derived from `ActionNode` | Nodes derived from `SyncActionNode` |
| `Sleep`, `Wait` | `Script`, `AlwaysSuccess`, `AlwaysFailure` |
| `Parallel`, `ParallelAll` | Other control nodes, decorators and conditions |

`Parallel` and `ParallelAll` themselves count as one. Inside them, each child is counted separately: at most one per child per tick.

### Chain Actions

With `Chain Actions` on `KodamaRunner`, or `chainActions` on `Instantiate`, the limit above is lifted: the next `ActionNode` starts in the tick the previous one finished. This also applies inside and after `Parallel`. Use it when one-frame delays between actions must not add up, as in bullet patterns or music sync.

Repeating only `ActionNode`s that finish immediately, forever, then never ends the tick, just like `Script`.

## Repeating within a tick

When the child finishes, `Repeat`, `Retry` and `While` enter it again within the same tick. If the child contains an `ActionNode`, the limit above ends the tick there.

::: danger
If the count is infinite and the child has only `Script` and `SyncActionNode` leaves, the tick never ends and Unity freezes. To repeat forever, use `KeepRunningUntilFailure`, which waits for the next tick.
:::

## Halting

Nodes are halted when:

- the condition of a `While` above becomes false, a `Timeout` above expires, or a `Check()` above returns a result
- a `Parallel` finishes because of its other children
- `Tree.Halt()` or `Tree.Reset()` is called, or `KodamaRunner` is disabled

Halting goes from the leaf toward the root. An `ActionNode` gets `OnHalt()` if it has returned `Running`. It is not called when the node finished by returning `Success` or `Failure` itself.

If execution moves to another `ActionNode` after a halt, that node starts within the same tick.

## When While evaluates its condition

The condition of `While` is evaluated on entry, when the child succeeds and is about to be entered again, and while the child is running.

While the child is running, it is evaluated only on ticks where a key it reads has changed. A condition with a `ScriptFunction` whose result may depend on more than its ports is evaluated every tick. See [ScriptFunction](custom-nodes.md#scriptfunction).

On the tick of entry, it is evaluated only once.

## Time

`Sleep`, `Delay`, `Timeout` and your own nodes share `Context.Now`. It is `Time.timeAsDouble` (seconds) and does not change within a tick. With `Ignore Time Scale`, it is `Time.unscaledTimeAsDouble`.

Time is only checked during a tick, so things happen on the first tick after the time has passed.

## Exceptions

Exceptions thrown by nodes come out of `Tick()` as is. With `KodamaRunner` and `KodamaTickGroup` they appear in the Console, and other trees keep running.

The tree does not stop. The next tick runs the node that threw again.

- If `OnTick()` threw, `OnStart()` is not called again
- If `OnStart()` threw, it starts from `OnStart()`

To treat it as a failure, catch the exception in the node and return `Failure`.

## GC and threads

- Built-in nodes and expressions do not allocate on the heap during a tick
- The exception is writing a struct without `IEquatable<T>` to a key read by a `While` condition. Comparing the values boxes them
- Trees and the Blackboard are for the main thread only
