# ポートと Blackboard

[English](ports_and_blackboard.md) | 日本語

ノード間の値の受け渡しは Blackboard（キーと値の表）経由. ノードはポートを宣言し、定義ファイルでポートとキーを結ぶ.

## ポートの宣言

```csharp
[Port] In<Transform> target;       // 必須
[Port] In<float> speed = 3.5f;     // 省略したら 3.5
[Port("arrived")] Out<bool> done;  // 定義ファイルでの名前を変える
```

- `In<T>`: 読み取り. `speed.Value`
- `Out<T>`: 書き込み. `done.Set(true)`
- 定義ファイルでの名前は、指定しなければフィールド名
- ポートの解決はツリーを作るときに完了. tick 中にキーを名前で引くことはない

## 定義ファイルでの指定

```xml
<Approach speed="0.8" target="{player}" arrived="{done}"/>
```

| 書き方 | 意味 |
| --- | --- |
| `speed="0.8"` | リテラル |
| `target="{player}"` | Blackboard のキー `player` |

- `Out` には `{key}` が必須
- 同じキーを別の型のポートで使うとエラー
- 宣言にないポート名、既定値のないポートの省略もエラー

## リテラル

| 型 | 書き方 |
| --- | --- |
| `string` | `dock` |
| `bool` | `true`・`false`・`1`・`0` |
| 整数・`float`・`double` | `3`・`-0.5`・`1e-3` |
| `Vector2`・`Vector3`・`Vector4` | `1,2,3` |
| `Quaternion` | `x,y,z,w` |
| `Color` | `r,g,b` か `r,g,b,a`（0〜1） |
| `enum` | 名前. 大文字と小文字を区別 |

それ以外の型は `LiteralParser<T>` を継承し、`[KodamaLiteralParser]` を付ける.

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

リテラルを読めない型も `{key}` なら受け渡し可能.

## Blackboard

ツリーの外から値を読み書きする.

```csharp
runner.Blackboard.Set("player", player);
var isDone = runner.Blackboard.Get<bool>("done");
```

- ツリーを作る前に `Set` すれば初期値になる
- 型はキーの型と一致させる. 違う型で読み書きするとエラー. ないキーの `Get` もエラー
- `<Variable>` やスクリプトだけで型が決まるキーは、`int` → `long`、`float` → `double`、`bool` → `bool`、`string` → `string`. ポートにもつながるキーはポートの型
- 触れるのはメインスレッドのみ. 別スレッドの処理の結果は、メインスレッドに戻ってから `Set`
- 個体の間で共有するデータは、共有のオブジェクトを `[KodamaInject]` で渡す

自作の struct を `While` の条件が読むキーに使うなら、`IEquatable<T>` を実装する. ないと、書き込みのたびに GC の確保が起きる.

セーブには、必要なキーを `Get` で保存し、ロード後に `Set` で戻す. ツリーの実行位置は保存できず、ロード後は根から始まる.
