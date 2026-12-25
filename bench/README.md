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
CPU: Intel Core i7-13700H (pinned to P-cores)
Unity: 6000.0.72f1 (Release build, default stripping level)

Median of 3 runs, with each library in its own process. Charts are shown for IL2CPP, then Mono. Numbers in the text are for IL2CPP.

The Windows clock advances in steps of 100 ns, so the scenarios tick 32 agents in the same state in a row and divide by 32 (steps of about 3 ns). p99 and p99.9 therefore come out smaller than in the C++ version, which times every tick separately.

## Cases

| Kind | Measures |
| --- | --- |
| [Operations](#operations) | Time per tick of small trees that isolate one operation |
| [Scenarios](#scenarios) | Distribution of tick times of robot trees |
| [Agents](#agents) | Time to create an agent and to run many agents (not in the C++ version) |

### Operations

#### Single leaf

One tick of a tree with a single leaf (`Noop`): the minimum cost of a tick.

Active Logic takes 2.5 ns, kodama 15 ns, Fluid 29 ns, Bonsai 33 ns, Unity Behavior 207 ns and NPBehave 536 ns. Active Logic is the fastest because it has no node objects: the tree is itself a C# expression (so it cannot be changed from a definition file or an editor).

![leaf, IL2CPP](results/charts/il2cpp/leaf.svg)
![leaf, Mono](results/charts/mono/leaf.svg)

#### Wide

| id | Content |
| --- | --- |
| `Sequence<N>` | N Noops under a Sequence (depth 1) |

Time until the Sequence finishes (one full pass).

With optimization on, kodama groups the run of Noops into one `SyncSequence`. At N=1024, a pass takes 1.7 μs in Active Logic, 4.2 μs in kodama (about 4 ns per leaf), 8.3 μs in NPBehave, 11.5 μs in Fluid, 48 μs in Bonsai and 151 μs in Unity Behavior.

![wide sequence, IL2CPP](results/charts/il2cpp/wide_sequence.svg)
![wide sequence, Mono](results/charts/mono/wide_sequence.svg)

#### Depth

| id | Content | kodama | Other libraries |
| --- | --- | --- | --- |
| `Sequence<N>` | N nested Sequences; the leaf at the tip keeps returning Running | `Sequence` | Sequence (resumes from the Running child) |
| `Check<N>` | N levels, each checking a condition; the leaf at the tip keeps returning Running | `While` at each level | A node with a condition at each level |

Time per tick. To measure the execution model (strands) rather than the optimizer, the kodama numbers are with optimization off (with it on, single-child Sequences are folded and `Sequence<N>` becomes a single leaf).

- `Sequence<N>`: kodama resumes from the tip of the running path, so it stays at about 7 ns regardless of depth. Bonsai (14 ns) and NPBehave (88 ns) are also constant. The others walk down from the root every tick, so the cost grows with depth (at depth 200: Active Logic 462 ns, Unity Behavior 1.9 μs, Fluid 2.3 μs)
- `Check<N>`: every level's condition is evaluated every tick, so kodama also grows with depth (about 3.8 ns per level, 757 ns at depth 200). At depth 200: Active Logic 83 ns, Fluid 1.7 μs, NPBehave 7.2 μs, Unity Behavior 37 μs. Bonsai checks a condition only when it is notified that a value has changed, so it stays at 14 ns

![depth sequence, IL2CPP](results/charts/il2cpp/depth_sequence.svg)
![depth sequence, Mono](results/charts/mono/depth_sequence.svg)
![depth check, IL2CPP](results/charts/il2cpp/depth_check.svg)
![depth check, Mono](results/charts/mono/depth_check.svg)

#### Script

| id | Content |
| --- | --- |
| `Sequence<N>` | N Scripts (`x += 1`) under a Sequence |

Time for one full pass. To show the effect of build-time optimization, kodama is measured with optimization on and off. With it on, adjacent Scripts are merged into one. In the other libraries the same work is a C# leaf, which favors them since no script is interpreted.

At N=256, kodama takes 820 ns with optimization and 5.3 μs without (6.4x). Active Logic takes 452 ns, NPBehave 2.2 μs, Fluid 2.8 μs, Bonsai 11.9 μs and Unity Behavior 40 μs.

![script sequence, IL2CPP](results/charts/il2cpp/script_sequence.svg)
![script sequence, Mono](results/charts/mono/script_sequence.svg)

#### SubTree

| id | Content |
| --- | --- |
| `Nest<N>` | SubTrees nested N levels, passing key `x` as an argument at each level. The leaf at the tip reads `x` and keeps returning Running |

Time per tick. Not all of the other libraries have subtrees that take arguments, so only kodama is measured.

kodama expands SubTrees at build time and resolves keys to slots, so it stays at about 8 ns regardless of depth, with or without optimization.

![subtree nest, IL2CPP](results/charts/il2cpp/subtree_nest.svg)
![subtree nest, Mono](results/charts/mono/subtree_nest.svg)

### Scenarios

Six robot trees are run to measure the distribution of tick times (mean, p50, p99, p99.9). After 2,000 warm-up ticks, the delivery robot is measured for 20,000 ticks and the others for 200,000. The trees are copied from the C++ version ([`Assets/Kodama/Resources/`](Assets/Kodama/Resources/)).

| Scenario | Tree | Nodes | Description |
| --- | --- | ---: | --- |
| [Delivery robot](#delivery-robot) | `Delivery` | 15 | Picks up items from a conveyor and carries them to a shelf. Charges when the battery runs low |
| [Ball shooter](#ball-shooter) | `Shooter` | 6 | Waits for a ball to be loaded, aims at the lit target and shoots |
| [Line-trace relay](#line-trace-relay) | `Relay` | 17 | Grasps a baton at the start and carries it through 3 signalled checkpoints to the goal |
| [Ball collector](#ball-collector) | `Collector` | 42 | Visits 4 zones and carries any ball to the goal. Charges when the battery runs low |
| [Color sorter](#color-sorter) | `Sorter` | 203 | Takes blocks from two feeders and sorts them into bins by color |
| [Team match](#team-match) | `Match` | 72 | Follows the referee's phases: an autonomous route, collecting and shooting, parking |

Nodes are counted with SubTrees expanded (excluding the two outer nodes that repeat the whole tree).

kodama has the lowest mean in all six (on Mono as well). GC allocation per tick is 0 in all six for kodama, Fluid and Unity Behavior.

#### Delivery robot

Uses SubTree (argument remapping), `Timeout`, `Retry`, `Script` and output ports. The only condition checked every tick is the battery.

![delivery, IL2CPP](results/charts/il2cpp/delivery.svg)
![delivery, Mono](results/charts/mono/delivery.svg)

p50 is 13 ns for kodama, 16 ns for Bonsai, 66 ns for Active Logic and Fluid, 141 ns for NPBehave and 209 ns for Unity Behavior (17x).

#### Ball shooter

Checks the emergency stop every tick.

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

p50 is 13 ns for kodama, 19 ns for Bonsai, 31 ns for Active Logic, 41 ns for Fluid, 150 ns for NPBehave and 188 ns for Unity Behavior (15x).

#### Line-trace relay

Checks the match time every tick.

![relay, IL2CPP](results/charts/il2cpp/relay.svg)
![relay, Mono](results/charts/mono/relay.svg)

p50 is 13 ns for kodama, 19 ns for Bonsai, 53 ns for Fluid, 63 ns for Active Logic, 147 ns for NPBehave and 197 ns for Unity Behavior (16x).

#### Ball collector

Checks the battery every tick.

![collector, IL2CPP](results/charts/il2cpp/collector.svg)
![collector, Mono](results/charts/mono/collector.svg)

p50 is 13 ns for kodama, 19 ns for Bonsai, 66 ns for Fluid, 81 ns for Active Logic, 147 ns for NPBehave and 206 ns for Unity Behavior (17x).

#### Color sorter

Uses 18 SubTrees, `Switch5`, `ParallelAll`, `Fallback` + `If` and nested `While`s.

![sorter, IL2CPP](results/charts/il2cpp/sorter.svg)
![sorter, Mono](results/charts/mono/sorter.svg)

p50 is 31 ns for Bonsai, 44 ns for kodama, 119 ns for Fluid, 125 ns for Active Logic, 206 ns for NPBehave and 334 ns for Unity Behavior. Bonsai does not check conditions every tick, so ticks where nothing changes are cheap. Ticks where a value changed are expensive: p99.9 is 306 ns for kodama and 3.2 μs for Bonsai, and the mean is 48 ns against 100 ns.

#### Team match

Chooses the referee's phase with `Switch3` and checks the emergency stop every tick.

![match, IL2CPP](results/charts/il2cpp/match.svg)
![match, Mono](results/charts/mono/match.svg)

p50 is 22 ns for Bonsai, 38 ns for kodama, 119 ns for Fluid, 128 ns for Active Logic, 244 ns for NPBehave and 431 ns for Unity Behavior. p99.9 is 234 ns for kodama and 6.7 μs for Bonsai, and the mean is 55 ns against 252 ns. GC allocation per tick is 113 bytes for Bonsai and 136 bytes for NPBehave.

### Agents

#### Creating an agent

Time to create one delivery robot tree.

![instantiate, IL2CPP](results/charts/il2cpp/instantiate.svg)
![instantiate, Mono](results/charts/mono/instantiate.svg)

Active Logic takes 0.4 μs, Fluid 2.9 μs, kodama 3.8 μs, NPBehave 4.3 μs, Bonsai 102 μs and Unity Behavior 128 μs. kodama allocates 2.6 KB; Active Logic allocates the least, 0.5 KB.

#### Many agents

Mean time to tick N delivery robots once each per frame. Their starts are spread over 240 frames.

![crowd, IL2CPP](results/charts/il2cpp/crowd.svg)
![crowd, Mono](results/charts/mono/crowd.svg)

With 10,000 agents, kodama takes 0.52 ms, Bonsai 1.0 ms, Active Logic 1.2 ms, Fluid 1.5 ms, Unity Behavior 4.5 ms and NPBehave 20 ms.

## Differences between libraries

- kodama advances only one Action per tick (same as the C++ version). In the other libraries, when a leaf finishes, the next one starts within the same tick, so the work per tick is not exactly equal in the scenarios and in the many-agents case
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

```
python bench/libraries.py
python bench/run.py <path to Unity.exe> --affinity 0xFFF
python bench/plot.py
```

- `libraries.py`: fetches the source of the libraries to compare (except Unity Behavior; they are not included in the repository). Without it, only kodama and Unity Behavior are measured. Active Logic is AGPL-3.0, so do not distribute the fetched source or the Players built with it
- `run.py`: builds Mono and IL2CPP Players, runs them, and writes `results/results.csv` and `results/summary.md` (Windows only). `--affinity` is a mask of the logical cores to use; on CPUs that mix P-cores and E-cores, select only the P-cores. Pass names such as `kodama` to measure only those engines again, and `--no-build` to use the Players built before
- `plot.py`: draws the charts from `results/results.csv` (requires matplotlib)
- `instructions.py`: disassembles the IL2CPP player and counts the instructions of each kodama runtime function (Windows, needs `dumpbin`). `--save` and `--compare` show the difference before and after a change
