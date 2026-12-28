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

## Exceptions

Exceptions thrown by nodes come out of `Tick()` as is. With `KodamaRunner` and `KodamaTickGroup` they appear in the Console, and other trees keep running.

The tree does not stop. The next tick runs the node that threw again.

To treat it as a failure, catch the exception in the node and return `Failure`.
