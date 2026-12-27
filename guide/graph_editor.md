# Graph editor

English | [日本語](graph_editor_ja.md)

A window for editing `.kodama.xml` as a node graph. It still saves to XML, and files written by hand can be opened too. Text other than what you changed is kept as is, including whitespace and comments.

Open it with `Tools > Kodama > Graph Editor`, or right-click a definition file and choose `Open in Kodama Graph`.

## Layout

| Place | Content |
| --- | --- |
| Left | Nodes you can add (built-ins, your own, and trees callable with `SubTree`) |
| Center | The graph. Flows from top to bottom; children run from left to right |
| Right | List of `<Variable>` |
| Top | File selection, and tabs for the trees in the file |

Nodes are arranged automatically, and their positions are not saved.

## Editing

| Operation | How |
| --- | --- |
| Add a node | Drag it from the list, or pull an edge to an empty area and search |
| Reorder siblings | Drag horizontally |
| Change the root | Right-click, `Set as Root` |
| Switch between value and key | `{}` on the port field |
| Reset a port to omitted | Right-click the port field, `Clear` |
| Open the tree a SubTree calls | Double-click. `◀` goes back |
| Open the location in the XML | Right-click, `Open in Text Editor` |
| Save | `Ctrl+S` (`Cmd+S` on macOS) |

- Copy, paste, duplicate and delete include the children
- You cannot save while unconnected nodes remain
- Nodes and fields with errors turn red; hover to see the reason. You can save even with errors

## During Play Mode

Select a GameObject with `KodamaRunner` or `KodamaTickGroup` in the Hierarchy to see the state of its tree in color.

| Color | State |
| --- | --- |
| Yellow | `Running` |
| Green | `Success` |
| Red | `Failure` |
| Dimmed | Node removed by optimization |

- If there are several trees, choose one with the button at the top
- If the same tree is called several times with `SubTree`, choose which call to view with the button at the top
- Editing and saving during Play Mode does not change running trees. Trees created afterwards use the new content
