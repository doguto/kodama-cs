# Watching and fixing

## Watch in the graph

1. Right-click `Guard.kodama.xml` and choose `Open in Kodama Graph`
2. Press Play and select `Guard` in the Hierarchy

Running nodes are yellow, `Success` is green, and `Failure` is red. Double-click a `SubTree` to open it.

You can also edit the tree here. It saves to the same XML, and keeps the whitespace and comments you wrote by hand. See [Graph editor](../reference/graph-editor.md) for the operations.

## Fix errors

Misspell `goal` of `MoveTo` in `Patrol.kodama.xml` as `gaol` and save. The Console shows:

```
Assets/Patrol.kodama.xml:5:7: <MoveTo> has no port 'gaol'
```

That is file, line and column. The check finishes before you press Play, and a remaining error also stops player builds. You never have to run into that branch to notice it.

All messages are listed in [Errors](../reference/errors.md).

## Completion in your editor

`Tools > Kodama > Export XML Schema` writes `kodama.xsd` to the project folder. Refer to it from a definition file, and Rider or VS Code (with an XML extension) completes element and attribute names, including your own nodes.

```xml
<Kodama xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
        xsi:noNamespaceSchemaLocation="../kodama.xsd">
```
