# スクリプト

[English](script.md) | 日本語

条件と代入を書く小さな式言語. 型は定義ファイルの読み込み時に検査.

## 書ける場所

| 場所 | 中身 |
| --- | --- |
| `<Script code="...">` | 代入文. `;` 区切り. 常に `Success` |
| `<If if="...">`・`<While if="...">`・`<IfElse if="...">` | 条件式 |
| `<Switch variable="{...}" case_1="...">` | `variable` のキーと各 `case_N` の値を比較 |

```xml
<Script code="retry := 0; state := 'alert'"/>
<If if="retry &lt; 3 &amp;&amp; !stunned"> ... </If>
```

- XML の属性の中なので、`<` は `&lt;`、`&` は `&amp;` と書く
- 式の中のキーには `{}` を付けない. `Switch` の `variable` には付ける

## 型

| 型 | リテラル | Blackboard の型 |
| --- | --- | --- |
| int | `3` | `long`（`int` のポートにつながるキーも可） |
| float | `0.5`・`1e-3` | `double`（`float` のポートにつながるキーも可） |
| bool | `true`・`false` | `bool` |
| string | `'alert'`・`"alert"` | `string` |

それ以外の型のキーは、演算・比較・代入に使えない. ScriptFunction の引数には渡せる.

キーの型は、ポートの型・`<Variable>`・代入する値から推論. どこからも決まらないキーはエラーになるので `<Variable>` で宣言.

## 演算子

優先順位の低い順.

| 演算子 | 備考 |
| --- | --- |
| `c ? a : b` | |
| `\|\|` | bool のみ |
| `&&` | bool のみ |
| `==` `!=` | 同じ型同士か、数値同士 |
| `<` `<=` `>` `>=` | 数値のみ |
| `+` `-` | 数値のみ |
| `*` `/` `%` | `%` は int のみ |
| `!` `-`（単項） | |

- int と float の演算は float
- int を 0 で割ると 0

## 代入

```
x := 1; y += 2
```

`:=` と `=` は同じ. 複合代入は `+=`・`-=`・`*=`・`/=`. int を float のキーに代入するのは可. 逆は不可.

## ScriptFunction の呼び出し

`名前(ポート: 値, ...)` で呼ぶ. 値はキーかリテラル. 結果は bool.

```xml
<While if="!CanSee(target: player, range: 15.0)"> ... </While>
```

- `Vector3` や `enum` のリテラルは文字列で書く（`IsNear(point: '1,0,3')`）
- 引数の型はポートの型で検査

## While の評価

`While` の条件は、読むキーの値が変わった tick だけ評価し直す. ただし、`In` の値だけでは結果が決まらない ScriptFunction（`[KodamaInject]` のオブジェクトを読むなど）を含む条件は毎 tick 評価する.
