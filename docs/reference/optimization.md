# Optimization

`Build` rewrites the tree into a faster form with the same behavior. These happen automatically, so you can write trees the way they read best.

| Target | Rewrite |
| --- | --- |
| `SubTree` | Expands the called tree |
| Nested `Sequence`, `SequenceWithMemory` or `Fallback` of the same kind | Merges them |
| `Sequence`, `SequenceWithMemory`, `Fallback`, `Parallel` or `ParallelAll` with one child | Keeps only the child |
| Adjacent `Script`s in `Sequence` or `SequenceWithMemory` | Merges them |
| Consecutive leaves that finish at once in `Sequence` or `Fallback` | Runs them together |
| Expressions of literals only | Computes them in advance |
| `If`, `IfElse`, `While` or `Switch` cases whose condition is already decided | Keeps only the chosen side |
| Nested `Inverter`, `ForceSuccess` and `ForceFailure` | Merges them |
| `Repeat` or `Retry` of one time, `Delay` without a wait | Keeps only the child |
| `AlwaysSuccess`, `AlwaysFailure`, `Timeout` of 0 or less | Makes the result constant and removes nodes that cannot be reached |

The order and number of runs of your own nodes do not change. Only a `ScriptFunction` may not be called if it does not affect the result.

This also applies to a `SubTree` given literals. With `<SubTree id="Fight" can_shoot="false"/>`, `If if="can_shoot"` in `Fight` disappears when the tree is built.

Removed nodes are dimmed in the [graph editor during Play Mode](graph-editor.md#during-play-mode).

## Writing for speed

- Share one `TreeTemplate` per kind of tree. `Build` with a `KodamaTreeAsset` does this for you
- Run many agents with `KodamaTickGroup`
- Use `SyncActionNode`, not `ActionNode`, for work that finishes at once
- Where possible, write `While` conditions with keys and [`ScriptFunction`s that depend only on their port values](custom-nodes.md#conditions-that-skip-evaluation). They are not evaluated on ticks where the values do not change

For comparisons, see the [benchmark](https://github.com/doguto/kodama-cs/blob/main/bench/README.md).
