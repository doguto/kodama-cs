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

## Halting

Nodes are halted when:

- the condition of a `While` above becomes false, a `Timeout` above expires, or a `Check()` above returns a result
- a `Parallel` finishes because of its other children
- `Tree.Halt()` or `Tree.Reset()` is called, or `KodamaRunner` is disabled

Halting goes from the leaf toward the root. An `ActionNode` gets `OnHalt()` if it has returned `Running`. It is not called when the node finished by returning `Success` or `Failure` itself.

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
