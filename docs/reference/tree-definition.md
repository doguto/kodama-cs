# Definition files

A `.kodama.xml` file under `Assets/` is a definition file. To use an ordinary `.xml`, choose `KodamaTreeImporter` as its importer in the Inspector.

## Structure

```xml
<Kodama>
  <Tree id="Main">
    <Variable name="hp" type="int" initial_value="100"/>
    <Sequence>
      <Sleep milliseconds="500"/>
      <SubTree id="Patrol"/>
    </Sequence>
  </Tree>
  <Tree id="Patrol">
    <Sleep milliseconds="1000"/>
  </Tree>
</Kodama>
```

| Element | Attributes | Content |
| --- | --- | --- |
| `<Kodama>` | None, except [the XML schema](errors.md#completion-and-validation-in-external-editors) | One or more `<Tree>` |
| `<Tree>` | `id` (required) | Zero or more `<Variable>`, then exactly one node |

- `id` must be unique across the project
- The entry tree is given by `Tree Id` of `KodamaRunner` or an argument of `KodamaBuilder.Build`
- Trees that nothing calls are checked too

## Supported XML

| Supported | Not supported |
| --- | --- |
| Elements and attributes, quoted with `"` or `'` | Text between elements |
| Comments `<!-- -->` | CDATA |
| `<?xml ...?>`, `<!DOCTYPE ...>` (skipped) | Numeric character references such as `&#10;` |
| `&lt;` `&gt;` `&amp;` `&quot;` `&apos;` | `<` in attribute values |

Element and attribute names consist of ASCII letters, digits, `_`, `-`, `.` and `:`.

## Attributes of nodes

```xml
<Approach speed="0.8" target="{player}" arrived="{done}"/>
```

| Syntax | Meaning |
| --- | --- |
| `speed="0.8"` | [Literal](blackboard.md#literals) |
| `target="{player}"` | Blackboard key `player` |

- `Out` ports require `{key}`
- `In` ports without a default, and all `Out` ports, cannot be omitted
- Undeclared port names are errors

If a key is also used in scripts, its name must start with a letter or `_` and contain only letters, digits and `_`.

## Variable

Declares the type and initial value of a key within this tree.

```xml
<Variable name="ammo" type="int"/>
<Variable name="stunned" type="bool" initial_value="false"/>
```

| Attribute | Content |
| --- | --- |
| `name` | Key. Required |
| `type` | `int`, `float`, `bool` or `string`. Required |
| `initial_value` | Value when the tree is created. If omitted, 0, `false` or null |

- Not needed for keys [whose type is determined elsewhere](blackboard.md#types-of-keys). Use it for keys written only from C#, for example
- The initial value of `bool` is `true` or `false`, not `1` or `0`
- If `Blackboard.Set` or a node has already written a value, `initial_value` is not used

## SubTree

Calls another tree. Calls are expanded when the tree is built, so they cost nothing at runtime.

```xml
<Kodama>
  <Tree id="Main">
    <SubTree id="Approach" speed="0.8" target="{player}"/>
  </Tree>
  <Tree id="Approach">
    <Chase speed="{speed}" target="{target}"/>
  </Tree>
</Kodama>
```

Keys in the called tree are scoped to each call. Pass them as arguments to connect them to the outside.

| Syntax | Meaning |
| --- | --- |
| `target="{player}"` | Connects `target` of the called tree to `player` of the caller. They become the same key for both reads and writes |
| `speed="0.8"` | Passes a literal to `speed` of the called tree. Not allowed for keys the called tree writes |
| Not specified | A private key per call |
| `_autoremap="true"` | Connects unspecified keys to the caller's keys of the same name, except keys starting with `_` |

- Passing a key that the called tree does not use is an error
- Calling itself, even through other trees, is an error
- `SubTree` cannot have children

Private keys are separate per place of call. Calling the same `Approach` from two places does not mix their values. However, values are kept when the same place is entered again. They return to `initial_value` only when the tree is created, so to initialize on every entry, use `Script`.

For keys connected by an argument, `initial_value` of the called tree's `<Variable>` is not used. The caller decides the initial value.

### @ keys

`{@key}` in an argument connects to `key` of the entry tree from any depth, without passing it through the trees in between.

```xml
<Kodama>
  <Tree id="Main">
    <SubTree id="Fight"/>
  </Tree>
  <Tree id="Fight">
    <SubTree id="Aim" target="{@player}"/>
  </Tree>
  <Tree id="Aim">
    <Attack target="{target}"/>
  </Tree>
</Kodama>
```

It can only be used in SubTree arguments. `@` in node ports or scripts is an error.

## Multiple files

SubTree can call trees in other files by `id` alone. Give `KodamaRunner` or `Build` only the entry file; the called files are collected on import.

When a called file changes, its callers are checked again.
