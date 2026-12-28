# スクリプト

条件と代入を書く小さな式言語. 構文と型は定義ファイルの読み込み時に検査される.

## 書ける場所

| 場所 | 中身 |
| --- | --- |
| `<Script code="...">` | 代入文. `;` 区切り |
| `<If if="...">`・`<While if="...">`・`<IfElse if="...">` | 条件. bool の式 |

```xml
<Sequence>
  <Script code="retry := 0; stunned := false"/>
  <If if="retry &lt; 3 &amp;&amp; !stunned">
    <Sleep milliseconds="100"/>
  </If>
</Sequence>
```

- XML の属性の中なので、`<` は `&lt;`、`&` は `&amp;` と書く
- 式の中のキーには `{}` を付けない
- 改行と空白は自由

## 型とリテラル

| 型 | リテラル | C# の型 |
| --- | --- | --- |
| int | `3` | `long`. `int` のポートにつながるキーは `int` |
| float | `0.5`・`.5`・`1e-3` | `double`. `float` のポートにつながるキーは `float` |
| bool | `true`・`false` | `bool` |
| string | `'alert'`・`"alert"` | `string` |

- 文字列にエスケープはない. `'` を含めるなら `"` で囲む
- それ以外の型のキーは、演算・比較・代入に使えない. ScriptFunction の引数には渡せる

キーの名前は英字か `_` で始まる英数字と `_`.

## 演算子

優先順位の低い順. 二項演算子は左結合、`? :` は右結合. 括弧も使える.

| 演算子 | 使える型 | 結果 |
| --- | --- | --- |
| `c ? a : b` | `c` は bool. `a` と `b` は同じ型か、数値同士 | `a` と `b` の型. int と float なら float |
| `\|\|` | bool | bool |
| `&&` | bool | bool |
| `==` `!=` | 同じ型同士か、数値同士 | bool |
| `<` `<=` `>` `>=` | 数値 | bool |
| `+` `-` | 数値 | int 同士なら int、それ以外は float |
| `*` `/` `%` | 数値. `%` は int のみ | 同上 |
| `!` `-`（単項） | `!` は bool、`-` は数値 | 同じ型 |

- `&&` と `||` は、左で決まれば右を評価しない
- 文字列の連結はない

### 数の計算

| 式 | 結果 |
| --- | --- |
| `7 / 2`・`-7 / 2` | `3`・`-3`. int 同士の割り算は 0 の方向に切り捨て |
| `-7 % 3` | `-1`. 符号は左の値と同じ |
| int の `x / 0`・`x % 0` | `0` |
| float の `1.0 / 0` | 無限大 |
| int の桁あふれ | 折り返す（64 bit） |

## 代入

```
x := 1; y += 2
```

| 演算子 | 内容 |
| --- | --- |
| `:=` `=` | 代入. 2つは同じ |
| `+=` `-=` `*=` `/=` | 数値のみ |

- 前から順に実行し、後の文は前の文の結果を読む
- int を float のキーに代入できる. 逆は不可
- 代入は文であり、条件の中には書けない

## 型の推論

ポートにつながらず、`<Variable>` もないキーの型は、`:=` で代入する値から決まる.

- int と float の両方を代入するキーは float. `x := 1; x += 0.5` の `x` は float
- それ以外の、違う型の代入はエラー
- `+=` などだけでは決まらない
- `:=` がなく型の決まらないキーはエラー. `<Variable>` で宣言する

## ScriptFunction の呼び出し

自作の条件は `名前(ポート: 値, ...)` で呼ぶ. 結果は bool.

```xml
<While if="!IsInRange(target: player, range: 15.0)">
  <SubTree id="Patrol"/>
</While>
```

- 引数の順は自由. 既定値のあるポートは省略できる
- 値に書けるのはキーかリテラル. `range: r * 2` のような式は不可
- `Vector3` や `enum` のリテラルは文字列で書く. `IsNear(point: '1,0,3')`

作り方は [ScriptFunction](custom-nodes.md#scriptfunction).

## 文法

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
