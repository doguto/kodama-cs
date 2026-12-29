# API

名前空間はすべて `Kodama`.

## 構築

### KodamaBuilder

```csharp
public static class KodamaBuilder
{
    public static TreeTemplate Build(KodamaTreeAsset asset, string treeId);
    public static TreeTemplate Build(IReadOnlyList<KodamaSource> sources, string treeId);
}
```

アセットから作ったものはキャッシュされ、テキストから作ったものはされない. 誤りがあれば `KodamaBuildException`.

### KodamaTreeAsset

`.kodama.xml` から作られる `ScriptableObject`. 公開しているメンバーはない.

### KodamaSource

```csharp
public sealed class KodamaSource
{
    public readonly string Name;
    public readonly string Text;
    public KodamaSource(string name, string text);
}
```

### KodamaBuildException ・ Location

```csharp
public sealed class KodamaBuildException : Exception
{
    public readonly Location? Location;
}

public readonly struct Location
{
    public readonly string File;
    public readonly int Line;    // 1 から
    public readonly int Column;  // 1 から
}
```

`Location` は、定義ファイルの場所が分からない誤りでは null.

### TreeTemplate

```csharp
public sealed class TreeTemplate
{
    public Tree Instantiate(Blackboard blackboard, InjectTable injectTable, bool ignoreTimeScale = false, bool chainActions = false);
}
```

不変. いくつでも `Instantiate` できる.

### InjectTable

```csharp
public sealed class InjectTable
{
    public InjectTable Add<T>(T value) where T : class;
}
```

`T` の型で登録する. null は `ArgumentNullException`、同じ型の2つめは `ArgumentException`.

## 実行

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

[実行](running.md#コードから作る)

### Blackboard

```csharp
public sealed class Blackboard
{
    public void Set<T>(string key, T value);
    public T Get<T>(string key);
}
```

[C# からの読み書き](blackboard.md#c-からの読み書き)

### KodamaRunner

```csharp
public sealed class KodamaRunner : MonoBehaviour
{
    public readonly InjectTable InjectTable;
    public readonly Blackboard Blackboard;
    public Tree Tree { get; }
}
```

`Asset`・`Tree Id`・`Ignore Time Scale`・`Chain Actions` はインスペクターでのみ設定する. コードから指定するなら `KodamaBuilder` を使う.

### KodamaTickGroup

```csharp
public sealed class KodamaTickGroup : MonoBehaviour
{
    public void Add(Tree tree);
    public void Remove(Tree tree);
}
```

入っていないツリーの `Remove` は何もしない.

### Status ・ NodeResult

```csharp
public enum Status : byte { Idle, Running, Success, Failure }
public enum NodeResult { Running, Success, Failure }
```

`Status` から `(NodeResult)status` で変換できる.

## ノード

[ノードを作る](custom-nodes.md)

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

`ActionNode` の `Tick()` と `Halt()` は上書きできない.

### Context

```csharp
public sealed class Context
{
    public double Now { get; }
}
```

### 属性

| 属性 | 付けるもの |
| --- | --- |
| `[KodamaNode(string name)]` | ノードと `ScriptFunction` のクラス |
| `[Port]`・`[Port(string name)]` | `In<T>`・`Out<T>` のフィールド |
| `[KodamaInject]` | `InjectTable` から受け取るフィールド |
| `[KodamaLiteralParser]` | `LiteralParser<T>` を継承したクラス |

### In ・ Out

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

[自作の型](blackboard.md#自作の型)

## 生成コードが使うもの

`ComponentRegistry`・`ComponentCategory`・`LiteralParserRegistry`・`PortSchema`・`PortBinder`・`InjectTable.Require` は、Source Generator が作るコードのために公開している. 直接は使わない.
