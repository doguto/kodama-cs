# Getting started

English | [日本語](getting_started_ja.md)

## Requirements

- Unity 6000.0 or later

## Installation

In the Package Manager, choose `Install package from git URL...` and enter:

```
https://github.com/doguto/kodama-cs.git?path=/Packages/com.doguto.kodama#v0.3.0
```

- The part after `#` is the version tag. Without it, the latest `main` is used
- If your code is in an assembly definition, add a reference to `Kodama`

## Minimal example

A tree that moves forward and then waits a moment.

### 1. Write a node

```csharp
using Kodama;
using UnityEngine;

[KodamaNode("Forward")]
public sealed partial class Forward : ActionNode
{
    [Port] In<float> distance;
    [KodamaInject] Transform self;
    float moved;

    protected override void OnStart() => moved = 0;

    protected override Status OnTick()
    {
        self.position += self.forward * Time.deltaTime;
        moved += Time.deltaTime;
        return moved < distance.Value ? Status.Running : Status.Success;
    }
}
```

### 2. Write a definition file

Save it as `Assets/Walk.kodama.xml`.

```xml
<Kodama>
  <Tree id="Main">
    <Sequence>
      <Forward distance="1.5"/>
      <Sleep milliseconds="500"/>
    </Sequence>
  </Tree>
</Kodama>
```

The file is checked when you return to Unity after saving. Errors appear in the Console with their location.

### 3. Run it

```csharp
using Kodama;
using UnityEngine;

[RequireComponent(typeof(KodamaRunner))]
public sealed class Walker : MonoBehaviour
{
    // Objects for [KodamaInject] fields. KodamaRunner creates the tree in Start, so add them in Awake
    void Awake() => GetComponent<KodamaRunner>().InjectTable.Add(transform);
}
```

1. Add `Walker` to a GameObject (`KodamaRunner` is added with it)
2. On `KodamaRunner`, set `Asset` to `Walk.kodama.xml` and `Tree Id` to `Main`
3. Enter Play Mode

`KodamaRunner` ticks the tree every frame, and the tree stops when it finishes. To repeat it: [running.md](running.md#repeating).
