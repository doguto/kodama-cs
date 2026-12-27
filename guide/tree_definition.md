# Definition files

English | [日本語](tree_definition_ja.md)

A `.kodama.xml` file under `Assets/` is a definition file. To use an ordinary `.xml`, choose `KodamaTreeImporter` as its importer in the Inspector.

## Structure

```xml
<Kodama>
  <Tree id="Main">
    <Variable name="hp" type="int" initial_value="100"/>
    <Sequence>
      ...
    </Sequence>
  </Tree>
  <Tree id="Patrol">
    ...
  </Tree>
</Kodama>
```

- A `<Tree>` has zero or more `<Variable>` elements followed by one node
- The entry tree is given by `Tree Id` of `KodamaRunner` or an argument of `KodamaBuilder.Build`
- Nodes are built-ins ([builtin_nodes.md](builtin_nodes.md)) or names given with `[KodamaNode]`

## Variable

Declares the type of a key. Not needed for keys whose type is determined by ports or assignments; use it when the type cannot be inferred, such as keys written only from C#.

```xml
<Variable name="ammo" type="int"/>
<Variable name="stunned" type="bool" initial_value="false"/>
```

- `type`: `int`, `float`, `bool`, `string`
- `initial_value`: value when the tree is created. If the Blackboard already has a written value, that value takes precedence

## SubTree

Calls another tree. Expanded when the tree is built, so there is no runtime cost.

```xml
<Tree id="Main">
  <SubTree id="Approach" speed="0.8" target="{player}"/>
</Tree>
<Tree id="Approach">
  <MoveToTarget speed="{speed}" target="{target}"/>
</Tree>
```

Keys in the callee are scoped to each call. Pass them as arguments to connect them to the outside.

| Syntax | Meaning |
| --- | --- |
| `target="{player}"` | Connects the callee's `target` to the caller's `player` |
| `speed="0.8"` | Passes a literal to the callee's `speed`. Not allowed for keys the callee writes |
| Not specified | A private key per call |
| `_autoremap="true"` | Connects unspecified keys to keys of the same name. Excludes keys starting with `_` |

- Passing a key that does not exist in the callee is an error
- Recursive calls are an error

### @ keys

`{@key}` in a SubTree argument connects to `key` of the entry tree from any depth.

```xml
<Tree id="Main">
  <SubTree id="Fight"/>
</Tree>
<Tree id="Fight">
  <SubTree id="Aim" target="{@player}"/>
</Tree>
```

It can only be used in SubTree arguments.

## Multiple files

SubTree can call across files by `id` alone. Tree `id`s must be unique across the project.
