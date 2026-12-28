# API

Everything is in the `Kodama` namespace.

## Building

### KodamaBuilder

```csharp
public static class KodamaBuilder
{
    public static TreeTemplate Build(KodamaTreeAsset asset, string treeId);
    public static TreeTemplate Build(IReadOnlyList<KodamaSource> sources, string treeId);
}
```

Templates built from an asset are cached; those built from text are not. Throws `KodamaBuildException` on errors.

### KodamaTreeAsset

The `ScriptableObject` created from a `.kodama.xml`. It has no public members.

### KodamaSource

```csharp
public sealed class KodamaSource
{
    public readonly string Name;
    public readonly string Text;
    public KodamaSource(string name, string text);
}
```

### KodamaBuildException, Location

```csharp
public sealed class KodamaBuildException : Exception
{
    public readonly Location? Location;
}

public readonly struct Location
{
    public readonly string File;
    public readonly int Line;    // from 1
    public readonly int Column;  // from 1
}
```

`Location` is null for errors with no known place in a definition file.

### TreeTemplate

```csharp
public sealed class TreeTemplate
{
    public Tree Instantiate(Blackboard blackboard, InjectTable injectTable, bool ignoreTimeScale = false, bool chainActions = false);
}
```

Immutable. `Instantiate` any number of trees from it.

### InjectTable

```csharp
public sealed class InjectTable
{
    public InjectTable Add<T>(T value) where T : class;
}
```

Registers the object as type `T`. `ArgumentNullException` for null, and `ArgumentException` for a second object of the same type.

## Running

### Tree

```csharp
public sealed class Tree
{
    public bool IsRunning { get; }
    public Status Tick();
    public void Reset();
    public void Halt();
}
```

See [Running](running.md#creating-from-code).

### Blackboard

```csharp
public sealed class Blackboard
{
    public void Set<T>(string key, T value);
    public T Get<T>(string key);
}
```

See [Reading and writing from C#](blackboard.md#from-csharp).

### KodamaRunner

```csharp
public sealed class KodamaRunner : MonoBehaviour
{
    public readonly InjectTable InjectTable;
    public readonly Blackboard Blackboard;
    public Tree Tree { get; }
}
```

`Asset`, `Tree Id`, `Ignore Time Scale` and `Chain Actions` can only be set in the Inspector. To specify them from code, use `KodamaBuilder`.

### KodamaTickGroup

```csharp
public sealed class KodamaTickGroup : MonoBehaviour
{
    public void Add(Tree tree);
    public void Remove(Tree tree);
}
```

`Remove` does nothing if the tree is not in the group.

### Status, NodeResult

```csharp
public enum Status : byte { Idle, Running, Success, Failure }
public enum NodeResult { Running, Success, Failure }
```

`(NodeResult)status` converts a `Status`.

## Nodes

See [Writing nodes](custom-nodes.md).

```csharp
public abstract class KodamaComponent
{
    protected Context Context { get; }
}

public abstract class Node : KodamaComponent
{
    public abstract NodeResult Tick();
    public virtual NodeResult Next(Status child);
    public virtual void Halt();
    public virtual Status Check();
}

public abstract class ActionNode : Node
{
    protected virtual void OnStart();
    protected abstract Status OnTick();
    protected virtual void OnHalt();
}

public abstract class SyncActionNode : Node { }

public abstract class DecoratorNode : Node
{
    protected NodeResult EnterChild();
}

public abstract class ControlNode : Node
{
    protected int ChildCount { get; }
    protected NodeResult EnterChild(int position);
}

public abstract class ScriptFunction : ScriptEvaluator<bool>
{
    public abstract bool Evaluate();
}
```

`Tick()` and `Halt()` of `ActionNode` cannot be overridden.

### Context

```csharp
public sealed class Context
{
    public double Now { get; }
}
```

### Attributes

| Attribute | Put on |
| --- | --- |
| `[KodamaNode(string name)]` | Classes of nodes and `ScriptFunction`s |
| `[Port]`, `[Port(string name)]` | Fields of `In<T>` and `Out<T>` |
| `[KodamaInject]` | Fields filled from `InjectTable` |
| `[KodamaLiteralParser]` | Classes derived from `LiteralParser<T>` |

### In, Out

```csharp
public readonly struct In<T>
{
    public T Value { get; }
}

public readonly struct Out<T>
{
    public void Set(T value);
}
```

### LiteralParser

```csharp
public abstract class LiteralParser<T>
{
    public abstract bool TryParse(string text, out T value);
}
```

See [Your own types](blackboard.md#your-own-types).

## Used by generated code

`ComponentRegistry`, `ComponentCategory`, `LiteralParserRegistry`, `PortSchema`, `PortBinder` and `InjectTable.Require` are public for the code written by the source generator. Do not use them directly.
