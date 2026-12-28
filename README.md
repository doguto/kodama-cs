# kodama-cs

English | [日本語](README_ja.md)

**Behavior tree library for Unity**

The C# / Unity version of [kodama](https://github.com/doguto/kodama) (C++).

![Tick latency on a delivery robot tree](bench/results/tick_latency.svg)

On a delivery robot tree, about **25x** faster ticks (p50, IL2CPP) than Unity Behavior, and about 16x faster than NPBehave.

Details: [bench/README.md](bench/README.md)

## Concept

- Resumes from the running leaf, so the tick time does not grow with depth
- No GC allocation during a tick (Mono and IL2CPP)
- Analysis and optimization run once per kind of tree, and every agent shares the result
- Errors in tree definition files (XML) are reported with their location on import and before a build
- No reflection: a source generator writes the port binding and registration code

## Requirements

- Unity 6000.0 or later

## Install

In the Package Manager, choose `Install package from git URL...` and enter:

```
https://github.com/doguto/kodama-cs.git?path=/Packages/com.doguto.kodama
```

If your code is in an assembly definition, add a reference to `Kodama`.

## Usage

### Nodes

Put `[KodamaNode]` on a `partial` class to use it in tree definition files. `[Port]` is a value connected in the definition file, and `[KodamaInject]` is an object given to each agent.

```csharp
using Kodama;
using UnityEngine;
using UnityEngine.AI;

// A condition called in expressions. It must not have side effects
[KodamaNode("CanSee")]
public sealed partial class CanSee : ScriptFunction
{
    [Port] In<Transform> target;
    [Port] In<float> range;
    [KodamaInject] Transform self;

    public override bool Evaluate() => Vector3.Distance(self.position, target.Value.position) < range.Value;
}

[KodamaNode("MoveTo")]
public sealed partial class MoveTo : ActionNode
{
    [Port] In<Vector3> goal;
    [Port] In<float> speed = 3.5f;  // 3.5 if omitted
    [KodamaInject] NavMeshAgent agent;

    // Once on entry
    protected override void OnStart()
    {
        agent.speed = speed.Value;
        agent.SetDestination(goal.Value);
    }

    protected override Status OnTick()
        => agent.pathPending || agent.remainingDistance > agent.stoppingDistance ? Status.Running : Status.Success;

    // When interrupted while Running
    protected override void OnHalt()
    {
        if (agent.isOnNavMesh) agent.ResetPath();
    }
}

[KodamaNode("Chase")]
public sealed partial class Chase : ActionNode
{
    [Port] In<Transform> target;
    [KodamaInject] NavMeshAgent agent;

    protected override Status OnTick()
    {
        agent.SetDestination(target.Value.position);
        return Status.Running;
    }

    protected override void OnHalt()
    {
        if (agent.isOnNavMesh) agent.ResetPath();
    }
}

// A leaf that finishes at once. It never returns Running, so it runs in the same tick as the leaves around it
[KodamaNode("PickPatrolPoint")]
public sealed partial class PickPatrolPoint : SyncActionNode
{
    [Port] Out<Vector3> goal;
    [KodamaInject] Transform self;

    public override NodeResult Tick()
    {
        var offset = Random.insideUnitCircle * 10;
        goal.Set(self.position + new Vector3(offset.x, 0, offset.y));
        return NodeResult.Success;
    }
}
```

Only one `ActionNode` advances per tick. To write a node with children, derive from `DecoratorNode` or `ControlNode` ([examples](https://doguto.github.io/kodama-cs/reference/custom-nodes#decoratornode-controlnode)).

### Tree definition file

Put `Enemy.kodama.xml` under `Assets/`. Errors appear in the Console as `file:line:column` and also stop a player build.

```xml
<Kodama>
  <Tree id="Enemy">
    <KeepRunningUntilFailure>
      <ForceSuccess>
        <Fallback>
          <While if="CanSee(target: player, range: 15.0)">
            <Chase target="{player}"/>
          </While>
          <While if="!CanSee(target: player, range: 15.0)">
            <SubTree id="Patrol" speed="2.0"/>
          </While>
        </Fallback>
      </ForceSuccess>
    </KeepRunningUntilFailure>
  </Tree>

  <Tree id="Patrol">
    <Sequence>
      <PickPatrolPoint goal="{goal}"/>
      <Timeout milliseconds="8000">
        <MoveTo goal="{goal}" speed="{speed}"/>
      </Timeout>
      <Sleep milliseconds="1000"/>
    </Sequence>
  </Tree>
</Kodama>
```

`SubTree` can refer to a tree in another file. Tree ids must be unique across the project.

### Running

Add a `KodamaRunner` to the GameObject, and set `Asset` to the definition file and `Tree Id` to `Enemy`. The tree is created in `Start` and ticked every frame.

```csharp
using Kodama;
using UnityEngine;
using UnityEngine.AI;

public sealed class Enemy : MonoBehaviour
{
    [SerializeField] KodamaRunner runner;
    [SerializeField] Transform player;

    // The runner creates the tree in Start, so pass these in Awake
    void Awake()
    {
        runner.InjectTable.Add(GetComponent<NavMeshAgent>()).Add(transform);
        runner.Blackboard.Set("player", player);
    }
}
```

For many agents, `KodamaTickGroup` ticks all of them from a single `Update`.

```csharp
using Kodama;
using UnityEngine;
using UnityEngine.AI;

public sealed class EnemySpawner : MonoBehaviour
{
    [SerializeField] KodamaTreeAsset asset;
    [SerializeField] KodamaTickGroup group;
    [SerializeField] NavMeshAgent prefab;
    [SerializeField] Transform player;
    TreeTemplate template;

    // Checking and optimizing the definition all happen here. Later calls return the same template
    void Awake() => template = KodamaBuilder.Build(asset, "Enemy");

    public Kodama.Tree Spawn(Vector3 position)
    {
        var agent = Instantiate(prefab, position, Quaternion.identity);
        var blackboard = new Blackboard();
        blackboard.Set("player", player);
        var tree = template.Instantiate(blackboard, new InjectTable().Add(agent).Add(agent.transform));
        group.Add(tree);
        return tree;
    }

    // Call this before destroying the GameObject
    public void Despawn(Kodama.Tree tree)
    {
        group.Remove(tree);
        tree.Halt();
    }
}
```

### Script

Conditions and assignments are written in a small expression language.

```xml
<Kodama>
  <Tree id="Combat">
    <!-- declare variables whose type cannot be inferred, e.g. ones set from outside -->
    <Variable name="ammo" type="int"/>
    <Variable name="stunned" type="bool"/>

    <Sequence>
      <Script code="shots := 0"/>
      <While if="!stunned &amp;&amp; shots &lt; 3">
        <If if="ammo &gt; 0" else="Failure">
          <Script code="ammo -= 1; shots += 1"/>
        </If>
      </While>
    </Sequence>
  </Tree>
</Kodama>
```

An `int` used only in scripts is a `long` in C# (`blackboard.Set("ammo", 10L)`).

### Editor

- `Tools > Kodama > Graph Editor`: edits `.kodama.xml` as a node graph. During Play Mode, it shows the state of the selected GameObject's tree in color
- `Tools > Kodama > Export XML Schema`: writes `kodama.xsd`, which gives external editors completion and validation

## Benchmark

`bench/` contains a comparison benchmark against Unity Behavior, NPBehave, Fluid Behavior Tree, Bonsai and Active Logic.

```bash
python bench/libraries.py
bench/bench.sh
```

## Development

```
Packages/com.doguto.kodama/   UPM package
Sandbox/                      Unity project for tests (refers to the package with file:)
bench/                        comparison benchmark
src/Kodama.SourceGenerator/   source generator
test/                         source generator tests
docs/                         documentation site (VitePress)
tools/                        checks for generated files and IL2CPP
```

- Unity tests: open `Sandbox/` in Unity 6000.0 and use the Test Runner
- Source generator tests: `dotnet test kodama-cs.sln`
- After changing the source generator (`src/`), rebuild the DLL with `python tools/generator.py` and commit it together
- After adding files to the package without opening Unity, create the .meta files with `python tools/meta.py`
- Preview the documentation: `npm install && npm run dev` in `docs/`
- Check on IL2CPP: `python tools/player.py <path to Unity.exe>` (Windows)

CI runs the source generator tests and checks the DLL and .meta files. Unity tests run on [GameCI](https://game.ci/docs/github/activation) only when the secrets `UNITY_LICENSE` (the content of the `.ulf` file), `UNITY_EMAIL` and `UNITY_PASSWORD` are set.

## Documentation

- [Tutorial](https://doguto.github.io/kodama-cs/tutorial/installation)
- [Reference](https://doguto.github.io/kodama-cs/reference/execution)
- [Design and internals](docs/design_ja.md) (Japanese)

## License

[MIT](LICENSE)
