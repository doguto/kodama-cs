# Error detection

English | [日本語](checking_ja.md)

## Checks of definition files

Files are checked at the following times, and errors appear in the Console with their location.

| When | Target |
| --- | --- |
| Returning to Unity after saving a definition file | The changed file and the files that call it |
| After changing C# | All definition files |
| Player build | All definition files. The build fails on errors |

```
Assets/Enemy.kodama.xml:12:7: <MoveTo> requires port 'goal'
```

Main checks:

- XML syntax, unknown elements and attributes
- Number of children (one for a decorator, one or more for a control node, etc.)
- Port names, required ports, whether literals parse as the port type
- Key type mismatches (between ports, `<Variable>` and scripts)
- Script syntax and types
- Unknown SubTree ids, nonexistent keys, recursion

One error is reported per file at a time. The next one appears after fixing it.

## When creating a tree

`KodamaBuilder.Build` runs the same checks and throws `KodamaBuildException` on errors. `Instantiate` throws it when:

- An object for `[KodamaInject]` is not in the `InjectTable`
- A value in the given Blackboard has a different type from the tree's key

A tick never fails due to a type or key error.

## C# of nodes

Reported as compile errors.

| ID | Content |
| --- | --- |
| `KODAMA001` | Not `partial` |
| `KODAMA002` | A class with `[Port]` or `[KodamaInject]` does not derive from `KodamaComponent` |
| `KODAMA003` | A `[KodamaNode]` class does not derive from a node base class |
| `KODAMA004` | The node is abstract or generic |
| `KODAMA005` | Duplicate node name |
| `KODAMA006` | `Bind` is written by hand |
| `KODAMA007` | A `[Port]` field is not `In<T>` or `Out<T>` |
| `KODAMA008` | A `[KodamaLiteralParser]` class cannot be created |

## Completion and validation in external editors

`Tools > Kodama > Export XML Schema` writes `kodama.xsd` to the project root. Rider, VS Code, etc. can then complete element and attribute names. Once exported, it is updated automatically whenever nodes or ports change.

Refer to it from definition files by relative path.

```xml
<Kodama xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
        xsi:noNamespaceSchemaLocation="../kodama.xsd">
```
