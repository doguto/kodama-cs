# エラー

## 検査されるとき

| とき | 対象 |
| --- | --- |
| 定義ファイルを保存して Unity に戻ったとき | 変えたファイルと、それを呼ぶファイル |
| C# を変えたとき・定義ファイルを消したとき | すべての定義ファイル |
| Player のビルド | すべての定義ファイル. 誤りがあればビルドが失敗 |
| `KodamaBuilder.Build` | 渡したファイル. `KodamaBuildException` を投げる |

```
Assets/Enemy.kodama.xml:12:7: <MoveTo> requires port 'goal'
```

`ファイル:行:列: 内容` の形. 1つのファイルについて出る誤りは、1度に1つ. 直すと次が出る.

tick 中に、型やキーの誤りで失敗することはない.

## XML

| メッセージ | 原因 |
| --- | --- |
| `empty document` | 中身がない |
| `expected ...`・`unterminated ...`・`unclosed element <X>`・`mismatched closing tag </X>` | XML の構文の誤り |
| `'<' in attribute value` | `&lt;` と書く |
| `unknown entity` | `&` を `&amp;` と書いていない. または番号の文字参照 |
| `unexpected text` | 要素の間に文字がある |
| `duplicate attribute 'x'` | 同じ属性が2つ |

## ツリー

| メッセージ | 原因 |
| --- | --- |
| `root element must be <Kodama>`・`expected <Tree>, got <X>`・`no <Tree> defined` | [構成](tree-definition.md#構成)の誤り |
| `<Tree id="X"> must have exactly one child node` | ノードがないか、2つ以上. `Sequence` などで囲む |
| `duplicate tree 'X', already defined in ...` | `id` の重複. 別のファイルとの重複も含む |
| `unknown tree 'X'` | `SubTree` の呼び先か、入口のツリーがない |
| `recursive SubTree 'X'` | 自分自身を呼んでいる |
| `tree 'X' has no key 'k'` | 呼び先が使っていないキーを渡している |
| `cannot pass the literal ... which the tree writes` | 呼び先が書き込むキーにリテラルを渡している. `{key}` にする |
| `'@' can only be used in SubTree arguments` | [`{@key}`](tree-definition.md#キー) を使えない場所 |
| `<Variable> must come before the node of ...` | `<Variable>` はノードより前に書く |
| `<Variable X> is declared T, but it is U in ...` | `<Variable>` の型と、ポートの型が違う |
| `<Variable X> initial_value: cannot read ...` | 初期値を型として読めない |

## ノード

| メッセージ | 原因 |
| --- | --- |
| `unknown node type 'X'` | `[KodamaNode]` の名前と違う. または C# がコンパイルできていない |
| `'X' is a script function: call it inside ...` | `ScriptFunction` を要素として書いている |
| `<X> has no attribute 'a'`・`<X> has no port 'a'` | 属性やポートの名前の誤り |
| `<X> requires 'a'`・`<X> requires port 'a'` | 必須の属性やポートがない |
| `port 'a' of <X> is an output and needs a {key}` | `Out` にリテラルを書いている |
| `port 'a' of <X>: cannot read '...' as T` | リテラルを型として読めない |
| `port 'a' of <X> is T, which cannot be written as a literal` | [リテラルを読めない型](blackboard.md#リテラル). `{key}` にする |
| `'k' is T here, but U in ...` | 同じキーを別の型で使っている |
| `<X> must have exactly one child`・`... at least one child`・`... cannot have a child` など | 子の数の誤り |
| `<Parallel> thresholds must be between 1 and the number of children` | しきい値が範囲の外 |
| `<ReactiveSequence> was removed: ...` など | BehaviorTree.CPP にあり、kodama にないノード |

## スクリプト

| メッセージ | 原因 |
| --- | --- |
| `nothing defines 'x' (declare it with <Variable> ...)` | キーの型が決まらない. [型の推論](script.md#型の推論) |
| `'x' is T, which scripts cannot use` | `Vector3` などのキーを式で使っている. ScriptFunction の引数に渡す |
| `condition must be bool, got T` | 条件が bool でない |
| `cannot assign T to 'x' (U)`・`cannot apply T to 'x' (U)` | 代入する値の型が違う |
| `cannot compare T with U`・`cannot order T and U`・`arithmetic on T and U` | 演算できない型の組み合わせ |
| `'%' needs int operands`・`'!' needs bool`・`'&&' needs bool` | 演算子に使えない型 |
| `branches have different types: T and U` | `? :` の2つの型が違う |
| `unknown script function 'F'`・`'F' is not a script function` | 名前の誤り. または `ScriptFunction` を継承していない |
| `F has no port 'a'`・`F requires argument 'a'`・`argument 'a' is given twice` | 引数の誤り |
| `an argument must be a key or a literal` | 引数に式を書いている |
| `unexpected ...`・`expected ...`・`bad number`・`unterminated string`・`empty script` | 構文の誤り |

## ツリーを作るとき

`Instantiate` が投げる `KodamaBuildException`. `KodamaRunner` では `Start` で出る.

| メッセージ | 原因 |
| --- | --- |
| `X.field: T is not in the InjectTable` | `[KodamaInject]` に渡すものがない. `Add` の型が違う場合も. [型は完全一致](custom-nodes.md#kodamainject) |
| `blackboard key 'k' is T but the tree uses it as U` | 先に `Set` した値の型が違う. `<Variable>` の int は `long`、float は `double` |

## C#

コンパイルエラーとして出る.

| ID | 内容 |
| --- | --- |
| `KODAMA001` | `partial` でない. 外側のクラスも `partial` にする |
| `KODAMA002` | `[Port]`・`[KodamaInject]` を持つクラスが `KodamaComponent` を継承していない |
| `KODAMA003` | `[KodamaNode]` のクラスが、ノードの基底クラスを継承していない |
| `KODAMA004` | ノードが abstract かジェネリック |
| `KODAMA005` | 同じアセンブリの中でのノード名の重複 |
| `KODAMA006` | `Bind` を手で書いている |
| `KODAMA007` | `[Port]` のフィールドが `In<T>`・`Out<T>` でない |
| `KODAMA008` | `[KodamaLiteralParser]` のクラスを作れない. `LiteralParser<T>` を継承し、public な引数なしのコンストラクタを持つ、abstract でもジェネリックでもないクラスにする |

別のアセンブリとのノード名の重複は、起動時に `'X' is already added` の例外になる.

## 外部エディタでの補完と検査

`Tools > Kodama > Export XML Schema` で、プロジェクト直下に `kodama.xsd` を書き出す. Rider・VS Code などで要素名と属性名の補完が効く. 一度書き出すと、ノードやポートを変えるたびに自動で更新される.

定義ファイルから相対パスで参照する.

```xml
<Kodama xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
        xsi:noNamespaceSchemaLocation="../kodama.xsd">
```
