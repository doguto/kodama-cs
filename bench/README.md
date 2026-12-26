# Benchmark

English | [日本語](README_ja.md)

Comparison benchmark between kodama-cs and other BT libraries for Unity

Each library runs trees with the same behavior, and the time per tick is compared in a Unity Player. Leaves do minimal work, so the cost of the library itself is measured. The cases are the same as in the [C++ version](https://github.com/doguto/kodama/tree/main/bench). Results: [`results/summary.md`](results/summary.md) (headings in Japanese), raw data: [`results/results.csv`](results/results.csv).

| Library | Version | License | How the tree is built |
| --- | --- | --- | --- |
| kodama | this repository | | XML ([`Assets/Kodama/`](Assets/Kodama/)) |
| [Active Logic](https://github.com/active-logic/activelogic-cs) | `6adccbc` | AGPL-3.0 | code ([`Assets/ActiveLogic/`](Assets/ActiveLogic/)) |
| [Bonsai Behaviour Tree](https://github.com/luis-l/BonsaiBehaviourTree) | `6aa41f3` | MIT | code ([`Assets/Bonsai/`](Assets/Bonsai/)) |
| [Fluid Behavior Tree](https://github.com/ashblue/fluid-behavior-tree) | `2781317` | MIT | code ([`Assets/FluidBehaviorTree/`](Assets/FluidBehaviorTree/)) |
| [NPBehave](https://github.com/meniku/NPBehave) | `a1bc967` | MIT | code ([`Assets/NPBehave/`](Assets/NPBehave/)) |
| [Unity Behavior](https://docs.unity3d.com/Packages/com.unity.behavior@1.0/manual/index.html) | 1.0.17 | Unity Companion License | code ([`Assets/UnityBehavior/`](Assets/UnityBehavior/)) |

## Environment

OS: Windows 11
CPU: Intel Core i7-13700H (pinned to P-cores, boost disabled)
Unity: 6000.0.72f1 (Release build, default stripping level)

Median of 10 runs, with each library in its own process. See [Running](#running) for how it is measured. Charts are shown for IL2CPP, then Mono. Numbers in the text are for IL2CPP.

The Windows clock advances in steps of 100 ns, so the scenarios tick 32 agents in the same state in a row and divide by 32. The behavior is identical in every run, so for p50 and p99 the same tick is first averaged across the 10 runs after dropping the top and bottom quarters. Interrupts, and GC that happens on a different tick each run, are therefore left out; GC allocation is measured separately in bytes per tick. p99 comes out smaller than in the C++ version, which times every tick separately.

## Cases

| Kind | Measures |
| --- | --- |
| [Operations](#operations) | Time per tick of small trees that isolate one operation |
| [Scenarios](#scenarios) | Distribution of tick times of robot trees |
| [Agents](#agents) | Time to create an agent and to run many agents (not in the C++ version) |

### Operations

#### Single leaf

One tick of a tree with a single leaf (`Noop`): the minimum cost of a tick.

Active Logic takes 5.5 ns, kodama 12 ns, Fluid 59 ns, Bonsai 71 ns, Unity Behavior 437 ns and NPBehave 985 ns. Active Logic is the fastest because it has no node objects: the tree is itself a C# expression (so it cannot be changed from a definition file or an editor).

![leaf, IL2CPP](results/charts/il2cpp/leaf.svg)
![leaf, Mono](results/charts/mono/leaf.svg)

#### Wide

| id | Content |
| --- | --- |
| `Sequence<N>` | N Noops under a Sequence (depth 1) |

Time until the Sequence finishes (one full pass).

With optimization on, kodama groups the run of Noops into one `SyncSequence`. At N=1024, a pass takes 3.0 μs in kodama (about 3 ns per leaf), 3.7 μs in Active Logic, 15.0 μs in NPBehave, 23.4 μs in Fluid, 102 μs in Bonsai and 310 μs in Unity Behavior.

![wide sequence, IL2CPP](results/charts/il2cpp/wide_sequence.svg)
![wide sequence, Mono](results/charts/mono/wide_sequence.svg)

#### Depth

| id | Content | kodama | Other libraries |
| --- | --- | --- | --- |
| `Sequence<N>` | N nested Sequences; the leaf at the tip keeps returning Running | `Sequence` | Sequence (resumes from the Running child) |
| `Check<N>` | N levels, each checking a condition; the leaf at the tip keeps returning Running | `While` at each level | A node with a condition at each level |

Time per tick. To measure the execution model (strands) rather than the optimizer, the kodama numbers are with optimization off (with it on, single-child Sequences are folded and `Sequence<N>` becomes a single leaf).

- `Sequence<N>`: kodama resumes from the tip of the running path, so it stays at about 11 ns regardless of depth. Bonsai (31 ns) and NPBehave (191 ns) are also constant. The others walk down from the root every tick, so the cost grows with depth (at depth 200: Active Logic 1.0 μs, Unity Behavior 4.2 μs, Fluid 4.3 μs)
- `Check<N>`: kodama and Bonsai check a condition only when a value it reads has changed, so they stay at 11 ns and 32 ns regardless of depth. The others evaluate every level's condition every tick, so the cost grows with depth (at depth 200: Active Logic 182 ns, Fluid 3.0 μs, NPBehave 13.9 μs, Unity Behavior 77 μs)

![depth sequence, IL2CPP](results/charts/il2cpp/depth_sequence.svg)
![depth sequence, Mono](results/charts/mono/depth_sequence.svg)
![depth check, IL2CPP](results/charts/il2cpp/depth_check.svg)
![depth check, Mono](results/charts/mono/depth_check.svg)

#### Script

| id | Content |
| --- | --- |
| `Sequence<N>` | N Scripts (`x += 1`) under a Sequence |

Time for one full pass. To show the effect of build-time optimization, kodama is measured with optimization on and off. With it on, adjacent Scripts are merged into one. In the other libraries the same work is a C# leaf, which favors them since no script is interpreted.

At N=256, kodama takes 1.6 μs with optimization and 4.2 μs without (2.7x). Active Logic takes 950 ns, NPBehave 4.6 μs, Fluid 5.8 μs, Bonsai 25.9 μs and Unity Behavior 84 μs.

![script sequence, IL2CPP](results/charts/il2cpp/script_sequence.svg)
![script sequence, Mono](results/charts/mono/script_sequence.svg)

#### SubTree

| id | Content |
| --- | --- |
| `Nest<N>` | SubTrees nested N levels, passing key `x` as an argument at each level. The leaf at the tip reads `x` and keeps returning Running |

Time per tick. Not all of the other libraries have subtrees that take arguments, so only kodama is measured.

kodama expands SubTrees at build time and resolves keys to slots, so it stays at about 13 ns regardless of depth, with or without optimization.

![subtree nest, IL2CPP](results/charts/il2cpp/subtree_nest.svg)
![subtree nest, Mono](results/charts/mono/subtree_nest.svg)

### Scenarios

Six robot trees are run to measure the distribution of tick times (p50, p99). After 2,000 warm-up ticks, the delivery robot is measured for 20,000 ticks and the others for 200,000. The trees are copied from the C++ version ([`Assets/Kodama/Resources/`](Assets/Kodama/Resources/)).

| Scenario | Tree | Nodes | Description |
| --- | --- | ---: | --- |
| [Delivery robot](#delivery-robot) | `Delivery` | 15 | Picks up items from a conveyor and carries them to a shelf. Charges when the battery runs low |
| [Ball shooter](#ball-shooter) | `Shooter` | 6 | Waits for a ball to be loaded, aims at the lit target and shoots |
| [Line-trace relay](#line-trace-relay) | `Relay` | 17 | Grasps a baton at the start and carries it through 3 signalled checkpoints to the goal |
| [Ball collector](#ball-collector) | `Collector` | 42 | Visits 4 zones and carries any ball to the goal. Charges when the battery runs low |
| [Color sorter](#color-sorter) | `Sorter` | 203 | Takes blocks from two feeders and sorts them into bins by color |
| [Team match](#team-match) | `Match` | 72 | Follows the referee's phases: an autonomous route, collecting and shooting, parking |

Nodes are counted with SubTrees expanded (excluding the two outer nodes that repeat the whole tree).

kodama is fastest in all six, in both p50 and p99 (on Mono as well). GC allocation per tick is 0 in all six for kodama, Fluid and Unity Behavior.

#### Delivery robot

Uses SubTree (argument remapping), `Timeout`, `Retry`, `Script` and output ports. The only condition monitored throughout is the battery.

![delivery, IL2CPP](results/charts/il2cpp/delivery.svg)
![delivery, Mono](results/charts/mono/delivery.svg)

p50 is 16 ns for kodama, 31 ns for Bonsai, 124 ns for Active Logic, 134 ns for Fluid, 283 ns for NPBehave and 449 ns for Unity Behavior (29x). p99 is lowest for kodama at 91 ns, followed by Fluid at 216 ns.

#### Ball shooter

Monitors the emergency stop throughout.

```xml
<While if="!emergency">
  <Sequence>
    <WaitFor signal="{loaded}"/>
    <DetectTarget target="{target}"/>
    <Aim target="{target}"/>
    <Shoot/>
  </Sequence>
</While>
```

![shooter, IL2CPP](results/charts/il2cpp/shooter.svg)
![shooter, Mono](results/charts/mono/shooter.svg)

p50 is 16 ns for kodama, 39 ns for Bonsai, 64 ns for Active Logic, 78 ns for Fluid, 302 ns for NPBehave and 402 ns for Unity Behavior (26x). p99 is lowest for kodama at 45 ns, followed by Active Logic at 92 ns.

#### Line-trace relay

Monitors the match time throughout.

![relay, IL2CPP](results/charts/il2cpp/relay.svg)
![relay, Mono](results/charts/mono/relay.svg)

p50 is 15 ns for kodama, 38 ns for Bonsai, 103 ns for Fluid, 139 ns for Active Logic, 298 ns for NPBehave and 423 ns for Unity Behavior (29x). p99 is lowest for kodama at 104 ns, followed by Active Logic at 276 ns.

#### Ball collector

Monitors the battery throughout.

![collector, IL2CPP](results/charts/il2cpp/collector.svg)
![collector, Mono](results/charts/mono/collector.svg)

p50 is 16 ns for kodama, 39 ns for Bonsai, 135 ns for Fluid, 171 ns for Active Logic, 299 ns for NPBehave and 446 ns for Unity Behavior (29x). p99 is lowest for kodama at 119 ns, followed by Fluid at 351 ns.

#### Color sorter

Uses 18 SubTrees, `Switch5`, `ParallelAll`, `Fallback` + `If` and nested `While`s.

![sorter, IL2CPP](results/charts/il2cpp/sorter.svg)
![sorter, Mono](results/charts/mono/sorter.svg)

p50 is 30 ns for kodama, 60 ns for Bonsai, 225 ns for Fluid, 275 ns for Active Logic, 408 ns for NPBehave and 687 ns for Unity Behavior. kodama and Bonsai do not check conditions every tick, so ticks where nothing changes are cheap. Ticks where a value changed are expensive in Bonsai: p99 is 278 ns for kodama and 2.1 μs for Bonsai.

#### Team match

Chooses the referee's phase with `Switch3` and monitors the emergency stop throughout.

![match, IL2CPP](results/charts/il2cpp/match.svg)
![match, Mono](results/charts/mono/match.svg)

p50 is 17 ns for kodama, 41 ns for Bonsai, 216 ns for Fluid, 281 ns for Active Logic, 468 ns for NPBehave and 869 ns for Unity Behavior. p99 is 156 ns for kodama and 3.0 μs for Bonsai. GC allocation per tick is 113 bytes for Bonsai and 136 bytes for NPBehave.

### Agents

#### Creating an agent

Time to create one delivery robot tree.

![instantiate, IL2CPP](results/charts/il2cpp/instantiate.svg)
![instantiate, Mono](results/charts/mono/instantiate.svg)

Active Logic takes 0.8 μs, Fluid 5.7 μs, NPBehave 8.2 μs, kodama 8.5 μs, Bonsai 210 μs and Unity Behavior 270 μs. kodama allocates 2.6 KB; Active Logic allocates the least, 0.4 KB.

#### Many agents

p50 time to tick N delivery robots once each per frame. Their starts are spread over 240 frames.

![crowd, IL2CPP](results/charts/il2cpp/crowd.svg)
![crowd, Mono](results/charts/mono/crowd.svg)

With 10,000 agents, kodama takes 0.88 ms, Fluid 2.0 ms, Bonsai 2.1 ms, Active Logic 2.5 ms, Unity Behavior 7.1 ms and NPBehave 41 ms.

## Differences between libraries

- kodama advances only one Action per tick (same as the C++ version). In the other libraries, when a leaf finishes, the next one starts within the same tick, so the work per tick is not exactly equal in the scenarios and in the many-agents case
- kodama evaluates a `While` condition only on ticks where a value it reads has changed. To do so it compares values when a key read by a condition is written, but writing sensor values is not included in the measured time, so that cost does not appear in the numbers
- Values read and written by leaves and conditions are on the Blackboard in kodama and in plain fields in the other libraries (which favors them). Unity Behavior alone also uses its Blackboard, except in the five scenarios other than the delivery robot
- Active Logic has no way to notify a node that it was interrupted. We added handling that restarts nodes that were not called on the previous tick. Cases that vary the count or depth are written with loops and recursion. `Timeout` builds a log string every tick even in Release, so `status.log` is turned off
- Bonsai advances only one node per `Update`, so one tick here runs until the root finishes or a leaf returns Running. The built-in `TimeLimit` does not run its child, so a fixed version is used. `Retry` is our own. Its allocations include subscribing to and unsubscribing from conditions (C# events written for this benchmark)
- Fluid has no condition re-evaluation, `Retry` or `Timeout`, so they are our own
- For NPBehave, one update of the `Clock` is one tick, and conditions are checked every tick with an interval of 0. Leaves advance before conditions are checked (conditions come first in the others). `Retry` is our own. With many agents, all of them share one `Clock`, as in its standard usage
- Unity Behavior graphs are normally made in the editor; here the same runtime graph is built in code using internal types. The built-in repeat advances only once per frame, so it is replaced with one that does the same by tick number. The next pass starts within the tick in which the root finished (from the next tick in the others). `Retry` is our own
- In the XML of the five scenarios other than the delivery robot, only nodes and subtrees whose names clash are renamed from the C++ version (`Grasp` → `CloseGripper`, `Charge` → `ChargeBattery`, `Collect` and `Recharge` → `CollectorCollect` and so on)

### Checking the behavior

Scores after 200,000 ticks (for the delivery robot, the number of deliveries). kodama matches the C++ version in all six. Differences from the other libraries come from the differences in behavior above.

| | kodama | kodama (no optimization) | Active Logic | Bonsai | Fluid | NPBehave | Unity Behavior | kodama (C++) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `delivery` | 1,363 | 1,363 | 1,191 | 1,191 | 1,191 | 1,191 | 1,191 | 1,363 |
| `shooter` | 5,049 | 5,049 | 5,049 | 5,049 | 5,049 | 5,049 | 5,049 | 5,049 |
| `relay` | 1,036 | 1,036 | 1,171 | 1,171 | 1,171 | 1,171 | 1,240 | 1,036 |
| `collector` | 1,687 | 1,687 | 1,711 | 1,711 | 1,711 | 1,711 | 1,686 | 1,687 |
| `sorter` | 2,640 | 2,640 | 2,740 | 2,677 | 2,677 | 2,369 | 2,746 | 2,640 |
| `match` | 2,127 | 2,127 | 2,217 | 2,195 | 2,195 | 2,195 | 2,235 | 2,127 |

## Running

Run these in Git Bash on Windows.

```
python bench/libraries.py
bench/bench.sh
```

- `libraries.py`: fetches the source of the libraries to compare (except Unity Behavior; they are not included in the repository). Without it, only kodama and Unity Behavior are measured. Active Logic is AGPL-3.0, so do not distribute the fetched source or the Players built with it
- `bench.sh`: builds Mono and IL2CPP Players, runs them, and writes `results/results.csv`, `results/summary.md` and the charts (which require matplotlib). Pass names such as `kodama` to measure only those engines again

| Option / variable | Meaning |
| --- | --- |
| `--runs N` | How many times each Player is restarted and measured (default 10) |
| `--no-build` | Use the Players built before |
| `--force` | Measure even if other processes are using the CPU or the machine is on battery |
| `UNITY` | Path to `Unity.exe` (default: the standard Unity Hub location) |
| `AFFINITY` | Mask of the logical cores the Player may use (default `0xFDF`). On CPUs that mix P-cores and E-cores, select only the P-cores |
| `CORE` | Logical core the measuring thread is pinned to (default 4). Leave the other half of the same physical core out of `AFFINITY` |

To reduce measurement error:

- The power plan is switched to one with boost disabled while measuring. If it was not restored because the script was killed, running `bench.sh` again restores it
- Each round measures every engine once, in a different order, and the median of all rounds is used
- A fixed computation is timed before and after each measurement, and the measurement is repeated if it became slower. After 5 attempts the last value is kept and counted in `unstable measurements`

### Comparing two versions

```
bench/bench.sh compare <Bench.exe before> <Bench.exe after>
```

Measures the two Players alternately and prints the ratio of the times with a 95% confidence interval. Rows whose interval does not contain 1 are marked with `*`. The first Player is measured twice per round to show how much the same Player differs from itself (`A/A difference`); treat smaller differences as noise.
