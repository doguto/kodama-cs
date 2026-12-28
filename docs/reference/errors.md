# Errors

## When files are checked

| When | What |
| --- | --- |
| You save a definition file and return to Unity | The changed files and the files that call them |
| You change C# or delete a definition file | All definition files |
| Player build | All definition files. An error fails the build |
| `KodamaBuilder.Build` | The given files. Throws `KodamaBuildException` |

```
Assets/Enemy.kodama.xml:12:7: <MoveTo> requires port 'goal'
```

The format is `file:line:column: message`. Each file reports one error at a time. Fix it to see the next.

A tick never fails because of a wrong type or key.

## XML

| Message | Cause |
| --- | --- |
| `empty document` | The file is empty |
| `expected ...`, `unterminated ...`, `unclosed element <X>`, `mismatched closing tag </X>` | XML syntax error |
| `'<' in attribute value` | Write `&lt;` |
| `unknown entity` | `&` is not written as `&amp;`, or a numeric character reference is used |
| `unexpected text` | There is text between elements |
| `duplicate attribute 'x'` | The same attribute twice |

## Trees

| Message | Cause |
| --- | --- |
| `root element must be <Kodama>`, `expected <Tree>, got <X>`, `no <Tree> defined` | Wrong [structure](tree-definition.md#structure) |
| `<Tree id="X"> must have exactly one child node` | No node, or two or more. Wrap them in `Sequence` or the like |
| `duplicate tree 'X', already defined in ...` | Duplicate `id`, including in another file |
| `unknown tree 'X'` | The tree called by `SubTree`, or the entry tree, does not exist |
| `recursive SubTree 'X'` | The tree calls itself |
| `tree 'X' has no key 'k'` | The argument is a key the called tree does not use |
| `cannot pass the literal ... which the tree writes` | A literal is passed to a key the called tree writes. Use `{key}` |
| `'@' can only be used in SubTree arguments` | [`{@key}`](tree-definition.md#keys) is not available there |
| `<Variable> must come before the node of ...` | Write `<Variable>` before the node |
| `<Variable X> is declared T, but it is U in ...` | The type of `<Variable>` and of the port differ |
| `<Variable X> initial_value: cannot read ...` | The initial value cannot be read as the type |

## Nodes

| Message | Cause |
| --- | --- |
| `unknown node type 'X'` | Does not match any name in `[KodamaNode]`, or the C# does not compile |
| `'X' is a script function: call it inside ...` | A `ScriptFunction` is written as an element |
| `<X> has no attribute 'a'`, `<X> has no port 'a'` | Wrong name of an attribute or port |
| `<X> requires 'a'`, `<X> requires port 'a'` | A required attribute or port is missing |
| `port 'a' of <X> is an output and needs a {key}` | A literal is given to an `Out` |
| `port 'a' of <X>: cannot read '...' as T` | The literal cannot be read as the type |
| `port 'a' of <X> is T, which cannot be written as a literal` | [The type has no literal syntax](blackboard.md#literals). Use `{key}` |
| `'k' is T here, but U in ...` | The same key is used with different types |
| `<X> must have exactly one child`, `... at least one child`, `... cannot have a child`, etc. | Wrong number of children |
| `<Parallel> thresholds must be between 1 and the number of children` | The threshold is out of range |
| `<ReactiveSequence> was removed: ...`, etc. | A node that exists in BehaviorTree.CPP but not in kodama |

## Scripts

| Message | Cause |
| --- | --- |
| `nothing defines 'x' (declare it with <Variable> ...)` | The type of the key is not decided. See [Type inference](script.md#type-inference) |
| `'x' is T, which scripts cannot use` | A key such as a `Vector3` is used in an expression. Pass it to a ScriptFunction |
| `condition must be bool, got T` | The condition is not bool |
| `cannot assign T to 'x' (U)`, `cannot apply T to 'x' (U)` | The assigned value has the wrong type |
| `cannot compare T with U`, `cannot order T and U`, `arithmetic on T and U` | The operator does not support these types |
| `'%' needs int operands`, `'!' needs bool`, `'&&' needs bool` | The operator does not support the type |
| `branches have different types: T and U` | The two sides of `? :` have different types |
| `unknown script function 'F'`, `'F' is not a script function` | Wrong name, or it does not derive from `ScriptFunction` |
| `F has no port 'a'`, `F requires argument 'a'`, `argument 'a' is given twice` | Wrong arguments |
| `an argument must be a key or a literal` | An expression is given as an argument |
| `unexpected ...`, `expected ...`, `bad number`, `unterminated string`, `empty script` | Syntax error |

## When creating a tree

`KodamaBuildException` thrown by `Instantiate`. With `KodamaRunner`, it appears in `Start`.

| Message | Cause |
| --- | --- |
| `X.field: T is not in the InjectTable` | Nothing to give to `[KodamaInject]`, or it was added with a different type. [Types must match exactly](custom-nodes.md#kodamainject) |
| `blackboard key 'k' is T but the tree uses it as U` | A value set earlier has the wrong type. An int in `<Variable>` is `long`, and a float is `double` |

## C#

Reported as compile errors.

| ID | Content |
| --- | --- |
| `KODAMA001` | The class is not `partial`. Outer classes must be `partial` too |
| `KODAMA002` | A class with `[Port]` or `[KodamaInject]` does not derive from `KodamaComponent` |
| `KODAMA003` | A class with `[KodamaNode]` does not derive from a node base class |
| `KODAMA004` | The node is abstract or generic |
| `KODAMA005` | Duplicate node name within an assembly |
| `KODAMA006` | `Bind` is written by hand |
| `KODAMA007` | A `[Port]` field is not `In<T>` or `Out<T>` |
| `KODAMA008` | The `[KodamaLiteralParser]` class cannot be created. It must derive from `LiteralParser<T>`, have a public parameterless constructor, and not be abstract or generic |

A node name that duplicates one in another assembly throws `'X' is already added` at startup.

## Completion and validation in external editors

`Tools > Kodama > Export XML Schema` writes `kodama.xsd` to the project folder. Rider, VS Code and others then complete element and attribute names. Once exported, it is updated automatically whenever nodes or ports change.

Refer to it from definition files with a relative path.

```xml
<Kodama xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
        xsi:noNamespaceSchemaLocation="../kodama.xsd">
```
