# Ports and Blackboard

Nodes pass values through the Blackboard, a table of keys and values. Nodes declare ports, and definition files connect ports to keys.

## Declaring ports

```csharp
[Port] In<Transform> target;       // required
[Port] In<float> speed = 3.5f;     // 3.5 if omitted
[Port("arrived")] Out<bool> done;  // changes the name in definition files
```

| Type | Use |
| --- | --- |
| `In<T>` | Read. `speed.Value` |
| `Out<T>` | Write. `done.Set(true)` |

- The name in definition files is the field name unless specified
- The default value expression is evaluated once, when the node is registered. It must not have side effects
- `Value` returns the current value of the key every time you read it, so you see changes made in the meantime
- Ports are resolved when the tree is created. No key is looked up by name during a tick
- To both read and write a key, declare an `In` and an `Out` and give both the same key

## Literals

| Type | Syntax |
| --- | --- |
| `string` | `dock` |
| `bool` | `true`, `false`, `1`, `0` |
| Integers (`sbyte` to `ulong`) | `3`, `-5` |
| `float`, `double` | `3`, `-0.5`, `1e-3` |
| `Vector2`, `Vector3`, `Vector4` | `1,2,3` |
| `Quaternion` | `x,y,z,w` |
| `Color` | `r,g,b` or `r,g,b,a` (0 to 1). `a` is 1 if omitted |
| `enum` | Name, case-sensitive |

- Numbers cannot have surrounding spaces, digit separators or hexadecimal notation. Comma-separated types allow spaces around the commas
- `enum` does not accept numbers or comma-separated combinations

### Your own types

Derive from `LiteralParser<T>` and add `[KodamaLiteralParser]`. It is registered automatically.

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

- Only one parser per type. The syntax of built-in types cannot be changed
- Types without a literal syntax can still be passed with `{key}`

## Types of keys

The type of a key is decided when the definition file is loaded. The type passed to `Set` in C# is not used.

| Decided by, in this order | Type |
| --- | --- |
| 1. Ports | `T` of the port |
| 2. `<Variable>` | Table below |
| 3. Assignments in scripts | [Type of the value](script.md#type-inference), table below |

Keys not connected to a port have these types in C#:

| Definition file | C# |
| --- | --- |
| int | `long` |
| float | `double` |
| bool | `bool` |
| string | `string` |

- Connecting the same key to ports of different types is an error. `In<int>` and `In<long>` are different, as are `In<float>` and `In<double>`
- An int in `<Variable>` or a script can be connected to an `int` or `long` port, and a float to a `float` or `double` port. The key then has the type of the port
- Using a key whose type is not decided anywhere in a script is an error

## Reading and writing from C# {#from-csharp}

```csharp
runner.Blackboard.Set("player", player);
var isDone = runner.Blackboard.Get<bool>("done");
```

| | Behavior |
| --- | --- |
| `Set<T>(key, value)` | Writes. Creates the key with type `T` if it does not exist |
| `Get<T>(key)` | Reads. `KeyNotFoundException` if the key does not exist |

- `T` must match the type of the key exactly, or `ArgumentException` is thrown. `Set("ammo", 10)` is `int`; `Set("ammo", 10L)` is `long`
- For a port of a base class or interface, write `Set<IWeapon>("weapon", weapon)`
- You can access the keys of the entry tree. Keys inside a `SubTree` are accessible only if connected by an argument
- Main thread only. Return to the main thread before calling `Set` with results from other threads

After the tree is created, every key it uses exists. A key that was never written has the default value of its type (0, `false`, null and so on).

## Initial values

The value when the tree is created is the first of these:

1. A value already written with `Set` or by a node
2. `initial_value` of `<Variable>`
3. The default value of the type

If a value set before creating the tree has a different type from the key, `Instantiate` throws an error.

## Sharing

To share data between agents, pass a shared object with [`[KodamaInject]`](custom-nodes.md#kodamainject) and let nodes read and write it.

You can also give one Blackboard to several trees; keys of the same name then have the same value. A key not yet written gets the `initial_value` of the tree created last.

## Your own structs

If a key read by a `While` condition holds your own struct, implement `IEquatable<T>`. Without it, comparing values allocates on every write.

## Saving and loading

Save the keys you need with `Get`, and restore them with `Set` after loading, before creating the tree. The running position cannot be saved; after loading, the tree starts from the root. Keep progress in a key too, and skip finished steps with `If`.

```xml
<Kodama>
  <Tree id="Tutorial">
    <Variable name="step" type="int" initial_value="0"/>
    <Sequence>
      <If if="step == 0">
        <Sequence>
          <SubTree id="TeachMove"/>
          <Script code="step := 1"/>
        </Sequence>
      </If>
      <If if="step == 1">
        <Sequence>
          <SubTree id="TeachAttack"/>
          <Script code="step := 2"/>
        </Sequence>
      </If>
    </Sequence>
  </Tree>
</Kodama>
```
