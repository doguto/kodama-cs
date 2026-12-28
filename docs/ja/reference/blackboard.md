# ポートと Blackboard

ノード間の値の受け渡しは Blackboard（キーと値の表）経由. ノードはポートを宣言し、定義ファイルでポートとキーを結ぶ.

## ポートの宣言

```csharp
[Port] In<Transform> target;       // 必須
[Port] In<float> speed = 3.5f;     // 省略したら 3.5
[Port("arrived")] Out<bool> done;  // 定義ファイルでの名前を変える
```

| 型 | 用途 |
| --- | --- |
| `In<T>` | 読む. `speed.Value` |
| `Out<T>` | 書く. `done.Set(true)` |

- 定義ファイルでの名前は、指定しなければフィールド名
- 既定値の式は、ノードの登録時に1回評価される. 副作用のある式は書かない
- `Value` は、読むたびにそのときのキーの値を返す. 途中で変わった値も見える
- ポートの解決はツリーを作るときに完了. tick 中にキーを名前で引くことはない
- 同じキーを読むのも書くのも、`In` と `Out` を別に宣言して両方に同じキーを渡す

## リテラル

| 型 | 書き方 |
| --- | --- |
| `string` | `dock` |
| `bool` | `true`・`false`・`1`・`0` |
| 整数（`sbyte` から `ulong` まで） | `3`・`-5` |
| `float`・`double` | `3`・`-0.5`・`1e-3` |
| `Vector2`・`Vector3`・`Vector4` | `1,2,3` |
| `Quaternion` | `x,y,z,w` |
| `Color` | `r,g,b` か `r,g,b,a`（0〜1）. `a` を省くと 1 |
| `enum` | 名前. 大文字と小文字を区別 |

- 数の前後の空白・桁区切り・16進数は読めない. カンマで区切る型では、カンマの前後の空白は可
- `enum` に数値やカンマ区切りの組み合わせは書けない

### 自作の型

`LiteralParser<T>` を継承し、`[KodamaLiteralParser]` を付ける. 登録は自動.

```csharp
using System;
using Kodama;

public readonly struct Cell : IEquatable<Cell>
{
    public readonly int X, Y;
    public Cell(int x, int y) => (X, Y) = (x, y);
    public bool Equals(Cell other) => X == other.X && Y == other.Y;
}

// "3:5"
[KodamaLiteralParser]
public sealed class CellLiteralParser : LiteralParser<Cell>
{
    public override bool TryParse(string text, out Cell value)
    {
        value = default;
        var parts = text.Split(':');
        if (parts.Length != 2 || !int.TryParse(parts[0], out var x) || !int.TryParse(parts[1], out var y)) return false;
        value = new Cell(x, y);
        return true;
    }
}
```

- 1つの型に登録できるのは1つ. 組み込みの型の読み方は変えられない
- リテラルを読めない型も、`{key}` なら受け渡しできる

## キーの型

キーの型は、定義ファイルを読み込むときに決まる. C# の `Set` の型は使わない.

| 決める順 | 型 |
| --- | --- |
| 1. ポート | ポートの `T` |
| 2. `<Variable>` | 下の表 |
| 3. スクリプトの代入 | [値の型](script.md#型の推論). 下の表 |

ポートにつながらないキーの C# での型は次のとおり.

| 定義ファイル | C# |
| --- | --- |
| int | `long` |
| float | `double` |
| bool | `bool` |
| string | `string` |

- 同じキーを別の型のポートにつなぐとエラー. `In<int>` と `In<long>`、`In<float>` と `In<double>` も別の型
- `<Variable>` やスクリプトとは、int に `int`・`long`、float に `float`・`double` のポートをつなげる. そのキーの型はポートの型
- どこからも決まらないキーをスクリプトで使うとエラー

## C# からの読み書き

```csharp
runner.Blackboard.Set("player", player);
var isDone = runner.Blackboard.Get<bool>("done");
```

| | 動き |
| --- | --- |
| `Set<T>(key, value)` | 書く. キーがなければ `T` の型で作る |
| `Get<T>(key)` | 読む. キーがなければ `KeyNotFoundException` |

- `T` はキーの型と完全に一致させる. 違うと `ArgumentException`. `Set("ammo", 10)` は `int`、`Set("ammo", 10L)` は `long`
- 基底クラスやインターフェースのポートに渡すなら `Set<IWeapon>("weapon", weapon)`
- 読み書きできるのは入口のツリーのキー. `SubTree` の中のキーは、引数でつないだものだけ
- メインスレッドからのみ. 別スレッドの処理の結果は、メインスレッドに戻ってから `Set`

ツリーを作った後は、ツリーが使うキーがすべて存在する. 一度も書かれていないキーの値は、型の既定値（0・`false`・null など）.

## 初期値

ツリーを作るときの値は、次の順で決まる.

1. すでに `Set` やノードが書いた値
2. `<Variable>` の `initial_value`
3. 型の既定値

ツリーを作る前に入れた値の型がキーの型と違うと、`Instantiate` がエラーを投げる.

## 共有

個体の間で共有するデータは、共有のオブジェクトを [`[KodamaInject]`](custom-nodes.md#kodamainject) で渡す. ノードがそこを読み書きする.

1つの Blackboard を複数のツリーに渡すこともでき、同名のキーは同じ値になる. まだ書かれていないキーには、後から作ったツリーの `initial_value` が入る.

## 自作の struct

`While` の条件が読むキーに自作の struct を使うなら、`IEquatable<T>` を実装する. ないと、書き込みのたびに値の比較で GC の確保が起きる.

## セーブとロード

必要なキーを `Get` で保存し、ロード後、ツリーを作る前に `Set` で戻す. 実行中の位置は保存できず、ロード後は根から始まる. 進み具合もキーに持たせ、済んだ段階は `If` で飛ばす.

```xml
<Kodama>
  <Tree id="Tutorial">
    <Variable name="step" type="int" initial_value="0"/>
    <Sequence>
      <If if="step == 0">
        <Sequence>
          <SubTree id="TeachMove"/>
          <Script code="step := 1"/>
        </Sequence>
      </If>
      <If if="step == 1">
        <Sequence>
          <SubTree id="TeachAttack"/>
          <Script code="step := 2"/>
        </Sequence>
      </If>
    </Sequence>
  </Tree>
</Kodama>
```
