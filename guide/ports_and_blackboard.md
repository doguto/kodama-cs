# Ports and Blackboard

English | [日本語](ports_and_blackboard_ja.md)

Nodes pass values through the Blackboard (a table of keys and values). Nodes declare ports, and definition files bind ports to keys.

## Declaring ports

```csharp
[Port] In<Transform> target;       // required
[Port] In<float> speed = 3.5f;     // 3.5 if omitted
[Port("arrived")] Out<bool> done;  // changes the name in definition files
```

- `In<T>`: read. `speed.Value`
- `Out<T>`: write. `done.Set(true)`
- The name in definition files is the field name unless specified
- Ports are resolved when the tree is created. No key lookup by name during a tick

## In definition files

```xml
<Approach speed="0.8" target="{player}" arrived="{done}"/>
```

| Syntax | Meaning |
| --- | --- |
| `speed="0.8"` | Literal |
| `target="{player}"` | Blackboard key `player` |

- `Out` requires `{key}`
- Using the same key for ports of different types is an error
- Undeclared port names and omitted ports without a default are also errors

## Literals

| Type | Syntax |
| --- | --- |
| `string` | `dock` |
| `bool` | `true`, `false`, `1`, `0` |
| Integers, `float`, `double` | `3`, `-0.5`, `1e-3` |
| `Vector2`, `Vector3`, `Vector4` | `1,2,3` |
| `Quaternion` | `x,y,z,w` |
| `Color` | `r,g,b` or `r,g,b,a` (0 to 1) |
| `enum` | Name, case-sensitive |

For other types, derive from `LiteralParser<T>` and add `[KodamaLiteralParser]`.

```csharp
using System;
using Kodama;

public readonly struct Cell : IEquatable<Cell>
{
    public readonly int X, Y;
    public Cell(int x, int y) => (X, Y) = (x, y);
    public bool Equals(Cell other) => X == other.X && Y == other.Y;
}

// "3:5"
[KodamaLiteralParser]
public sealed class CellLiteralParser : LiteralParser<Cell>
{
    public override bool TryParse(string text, out Cell value)
    {
        value = default;
        var parts = text.Split(':');
        if (parts.Length != 2 || !int.TryParse(parts[0], out var x) || !int.TryParse(parts[1], out var y)) return false;
        value = new Cell(x, y);
        return true;
    }
}
```

Types without a literal syntax can still be passed via `{key}`.

## Blackboard

Read and write values from outside the tree.

```csharp
runner.Blackboard.Set("player", player);
var isDone = runner.Blackboard.Get<bool>("done");
```

- Values `Set` before the tree is created become initial values
- The type must match the key's type; reading or writing with another type is an error. `Get` of a missing key is also an error
- Keys typed only by `<Variable>` or scripts map as `int` → `long`, `float` → `double`, `bool` → `bool`, `string` → `string`. Keys also connected to a port have the port's type
- Main thread only. For results from other threads, return to the main thread before calling `Set`
- To share data between agents, pass a shared object with `[KodamaInject]`

If a `While` condition reads a key of your own struct type, implement `IEquatable<T>`. Without it, every write allocates GC memory.

For save data, `Get` the keys you need and `Set` them back after loading. The execution position cannot be saved; the tree starts from the root after loading.
