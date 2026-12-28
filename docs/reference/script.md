# Script

A small expression language for conditions and assignments. Syntax and types are checked when the definition file is loaded.

## Where to write it

| Place | Content |
| --- | --- |
| `<Script code="...">` | Assignments, separated by `;` |
| `<If if="...">`, `<While if="...">`, `<IfElse if="...">` | Condition. A bool expression |

```xml
<Sequence>
  <Script code="retry := 0; stunned := false"/>
  <If if="retry &lt; 3 &amp;&amp; !stunned">
    <Sleep milliseconds="100"/>
  </If>
</Sequence>
```

- This is inside an XML attribute, so write `<` as `&lt;` and `&` as `&amp;`
- Keys in expressions have no `{}`
- Line breaks and spaces are free

## Types and literals

| Type | Literal | C# type |
| --- | --- | --- |
| int | `3` | `long`. Keys connected to an `int` port are `int` |
| float | `0.5`, `.5`, `1e-3` | `double`. Keys connected to a `float` port are `float` |
| bool | `true`, `false` | `bool` |
| string | `'alert'`, `"alert"` | `string` |

- Strings have no escapes. To include `'`, quote with `"`
- Keys of other types cannot be used in operations, comparisons or assignments, but can be passed to a ScriptFunction

Key names start with a letter or `_` and contain letters, digits and `_`.

## Operators

From lowest to highest precedence. Binary operators are left-associative and `? :` is right-associative. Parentheses are available.

| Operator | Types | Result |
| --- | --- | --- |
| `c ? a : b` | `c` is bool. `a` and `b` have the same type or are both numbers | Type of `a` and `b`. float for int and float |
| `\|\|` | bool | bool |
| `&&` | bool | bool |
| `==` `!=` | Same type, or both numbers | bool |
| `<` `<=` `>` `>=` | Numbers | bool |
| `+` `-` | Numbers | int if both are int, otherwise float |
| `*` `/` `%` | Numbers. `%` is int only | Same as above |
| `!` `-` (unary) | bool for `!`, numbers for `-` | Same type |

- `&&` and `||` do not evaluate the right side if the left side decides the result
- There is no string concatenation

### Arithmetic

| Expression | Result |
| --- | --- |
| `7 / 2`, `-7 / 2` | `3`, `-3`. Division of ints truncates toward 0 |
| `-7 % 3` | `-1`. The sign follows the left value |
| `x / 0`, `x % 0` of ints | `0` |
| `1.0 / 0` of floats | Infinity |
| int overflow | Wraps around (64 bit) |

## Assignment

```
x := 1; y += 2
```

| Operator | Content |
| --- | --- |
| `:=` `=` | Assign. The two are the same |
| `+=` `-=` `*=` `/=` | Numbers only |

- Statements run in order, and later ones read the results of earlier ones
- An int can be assigned to a float key, but not the reverse
- An assignment is a statement and cannot be written in a condition

## Type inference

A key with no port and no `<Variable>` gets its type from the values assigned with `:=`.

- A key assigned both int and float is float. In `x := 1; x += 0.5`, `x` is float
- Assigning any other mix of types is an error
- `+=` and the like alone do not decide a type
- A key without `:=` whose type is not decided is an error. Declare it with `<Variable>`

## Calling a ScriptFunction

Call your own conditions as `Name(port: value, ...)`. The result is bool.

```xml
<While if="!IsInRange(target: player, range: 15.0)">
  <SubTree id="Patrol"/>
</While>
```

- Arguments can be in any order. Ports with a default can be omitted
- A value is a key or a literal. Expressions such as `range: r * 2` are not allowed
- Write `Vector3` and `enum` literals as strings: `IsNear(point: '1,0,3')`

To write one, see [ScriptFunction](custom-nodes.md#scriptfunction).

## Grammar

```text
code       = statement { ";" statement } [ ";" ]
statement  = name ( ":=" | "=" | "+=" | "-=" | "*=" | "/=" ) expression
expression = or [ "?" expression ":" expression ]
or         = and { "||" and }
and        = equality { "&&" equality }
equality   = comparison { ( "==" | "!=" ) comparison }
comparison = sum { ( "<" | "<=" | ">" | ">=" ) sum }
sum        = product { ( "+" | "-" ) product }
product    = unary { ( "*" | "/" | "%" ) unary }
unary      = ( "-" | "!" ) unary | primary
primary    = literal | name | call | "(" expression ")"
call       = name "(" [ argument { "," argument } ] ")"
argument   = name ":" ( name | [ "-" ] number | string | "true" | "false" )
```
