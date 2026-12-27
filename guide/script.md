# Script

English | [日本語](script_ja.md)

A small expression language for conditions and assignments. Types are checked when the definition file is imported.

## Where it is used

| Location | Content |
| --- | --- |
| `<Script code="...">` | Assignments, separated by `;`. Always `Success` |
| `<If if="...">`, `<While if="...">`, `<IfElse if="...">` | Condition expression |
| `<Switch variable="{...}" case_1="...">` | Compares the `variable` key with each `case_N` value |

```xml
<Script code="retry := 0; state := 'alert'"/>
<If if="retry &lt; 3 &amp;&amp; !stunned"> ... </If>
```

- Inside XML attributes, write `<` as `&lt;` and `&` as `&amp;`
- Keys in expressions are written without `{}`. `variable` of `Switch` needs them

## Types

| Type | Literal | Blackboard type |
| --- | --- | --- |
| int | `3` | `long` (keys connected to an `int` port are also allowed) |
| float | `0.5`, `1e-3` | `double` (keys connected to a `float` port are also allowed) |
| bool | `true`, `false` | `bool` |
| string | `'alert'`, `"alert"` | `string` |

Keys of other types cannot be used in operations, comparisons or assignments. They can be passed as ScriptFunction arguments.

Key types are inferred from port types, `<Variable>` and assigned values. A key whose type cannot be determined is an error; declare it with `<Variable>`.

## Operators

From lowest to highest precedence.

| Operator | Notes |
| --- | --- |
| `c ? a : b` | |
| `\|\|` | bool only |
| `&&` | bool only |
| `==` `!=` | Same types, or numbers |
| `<` `<=` `>` `>=` | Numbers only |
| `+` `-` | Numbers only |
| `*` `/` `%` | `%` is int only |
| `!` `-` (unary) | |

- Operations mixing int and float yield float
- Dividing an int by 0 yields 0

## Assignment

```
x := 1; y += 2
```

`:=` and `=` are the same. Compound assignments are `+=`, `-=`, `*=` and `/=`. Assigning an int to a float key is allowed; the reverse is not.

## Calling ScriptFunctions

Call as `Name(port: value, ...)`. Values are keys or literals. The result is a bool.

```xml
<While if="!CanSee(target: player, range: 15.0)"> ... </While>
```

- Write literals of `Vector3`, `enum`, etc. as strings (`IsNear(point: '1,0,3')`)
- Argument types are checked against the port types

## Evaluation of While

A `While` condition is re-evaluated only in ticks where a key it reads has changed. A condition containing a ScriptFunction whose result does not depend only on `In` values (one that reads a `[KodamaInject]` object, for example) is evaluated every tick.
