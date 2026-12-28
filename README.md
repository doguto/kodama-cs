# kodama-cs

[![CI](https://github.com/doguto/kodama-cs/actions/workflows/ci.yml/badge.svg)](https://github.com/doguto/kodama-cs/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/doguto/kodama-cs)](https://github.com/doguto/kodama-cs/releases)
![Unity](https://img.shields.io/badge/unity-6000.0+-000.svg)
[![License](https://img.shields.io/github/license/doguto/kodama-cs)](LICENSE)

English | [日本語](README_ja.md)

Fast behavior tree library for Unity. The C# version of [kodama](https://github.com/doguto/kodama) (C++).

## Features

- **Fast tick:** Resumes from the running leaf, so the tick time does not grow with depth
- **Zero allocation:** No GC allocation during a tick (Mono and IL2CPP)
- **Shared trees:** Analysis and optimization run once per kind of tree, and every agent shares the result
- **Early errors:** Errors in definition files (XML) are reported with their location on import and before a build
- **No reflection:** A source generator writes the port binding and registration code
- **Graph editor:** Edit trees as a node graph, and watch them run during Play Mode

## Documentation

Visit [doguto.github.io/kodama-cs](https://doguto.github.io/kodama-cs/) for the full documentation.

- [Tutorial](https://doguto.github.io/kodama-cs/tutorial/enemy-ai)
- [Reference](https://doguto.github.io/kodama-cs/reference/execution)

## Performance

![Tick latency on a delivery robot tree](bench/results/tick_latency.svg)

On a delivery robot tree, about **25x** faster ticks (p50, IL2CPP) than Unity Behavior, and about 16x faster than NPBehave.

See [bench](bench/README.md) for the conditions and other results.

## Installation

*Requires Unity 6000.0+*

In the Package Manager, choose `Install package from git URL...` and enter:

```
https://github.com/doguto/kodama-cs.git?path=/Packages/com.doguto.kodama#v0.3.0
```

If your code is in an assembly definition, add a reference to `Kodama`.

## Basic Usage

An enemy that chases the player while in range.

First, write the nodes in C#.

```csharp
using Kodama;
using UnityEngine;

[KodamaNode("IsInRange")]
public sealed partial class IsInRange : ScriptFunction
{
    [Port] In<Transform> target;
    [Port] In<float> range;
    [KodamaInject] Transform self;

    public override bool Evaluate() => Vector3.Distance(self.position, target.Value.position) < range.Value;
}

[KodamaNode("Chase")]
public sealed partial class Chase : ActionNode
{
    [Port] In<Transform> target;
    [Port] In<float> speed = 3f;
    [KodamaInject] Transform self;

    protected override Status OnTick()
    {
        self.position = Vector3.MoveTowards(self.position, target.Value.position, speed.Value * Time.deltaTime);
        return Status.Running;
    }
}
```

Next, write the tree in XML and save it as `Assets/Enemy.kodama.xml`.

```xml
<Kodama>
  <Tree id="Enemy">
    <KeepRunningUntilFailure>
      <ForceSuccess>
        <While if="IsInRange(target: player, range: 6.0)">
          <Chase target="{player}" speed="2"/>
        </While>
      </ForceSuccess>
    </KeepRunningUntilFailure>
  </Tree>
</Kodama>
```

Finally, pass the objects the tree uses to `KodamaRunner`.

```csharp
using Kodama;
using UnityEngine;

[RequireComponent(typeof(KodamaRunner))]
public sealed class Enemy : MonoBehaviour
{
    [SerializeField] Transform player;

    void Awake()
    {
        var runner = GetComponent<KodamaRunner>();
        runner.InjectTable.Add(transform);
        runner.Blackboard.Set("player", player);
    }
}
```

Set `Asset` of `KodamaRunner` to `Enemy.kodama.xml` and `Tree Id` to `Enemy`, and the tree runs every frame.

The [tutorial](https://doguto.github.io/kodama-cs/tutorial/enemy-ai) adds patrolling and attacking to this enemy.

## License

[MIT](LICENSE)
