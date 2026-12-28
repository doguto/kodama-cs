# 定義ファイル

`Assets/` に置いた `.kodama.xml` が定義ファイルになる. 普通の `.xml` を使うには、インスペクターの Importer で `KodamaTreeImporter` を選ぶ.

## 構成

```xml
<Kodama>
  <Tree id="Main">
    <Variable name="hp" type="int" initial_value="100"/>
    <Sequence>
      <Sleep milliseconds="500"/>
      <SubTree id="Patrol"/>
    </Sequence>
  </Tree>
  <Tree id="Patrol">
    <Sleep milliseconds="1000"/>
  </Tree>
</Kodama>
```

| 要素 | 属性 | 中身 |
| --- | --- | --- |
| `<Kodama>` | なし. [XML スキーマの指定](errors.md#外部エディタでの補完と検査)のみ可 | `<Tree>` を1つ以上 |
| `<Tree>` | `id`（必須） | `<Variable>` を0個以上並べたあと、ノードをちょうど1つ |

- `id` はプロジェクト全体で一意
- 入口のツリーは、`KodamaRunner` の `Tree Id` か `KodamaBuilder.Build` の引数で指定
- どこからも呼ばれないツリーも検査される

## 使える XML

| 書けるもの | 書けないもの |
| --- | --- |
| 要素・属性. 引用符は `"` と `'` | 要素の間のテキスト |
| コメント `<!-- -->` | CDATA |
| `<?xml ...?>`・`<!DOCTYPE ...>`（読み飛ばす） | `&#10;` のような番号の文字参照 |
| `&lt;` `&gt;` `&amp;` `&quot;` `&apos;` | 属性の値の中の `<` |

要素と属性の名前は ASCII の英数字と `_` `-` `.` `:`.

## ノードの属性

```xml
<Approach speed="0.8" target="{player}" arrived="{done}"/>
```

| 書き方 | 意味 |
| --- | --- |
| `speed="0.8"` | [リテラル](blackboard.md#リテラル) |
| `target="{player}"` | Blackboard のキー `player` |

- `Out` のポートには `{key}` が必須
- 既定値のない `In` と、すべての `Out` は省略できない
- 宣言にないポート名はエラー

キーをスクリプトでも使うなら、名前は英字か `_` で始め、英数字と `_` だけにする.

## Variable

キーの型と初期値を宣言する. このツリーの中で有効.

```xml
<Variable name="ammo" type="int"/>
<Variable name="stunned" type="bool" initial_value="false"/>
```

| 属性 | 内容 |
| --- | --- |
| `name` | キー. 必須 |
| `type` | `int`・`float`・`bool`・`string`. 必須 |
| `initial_value` | ツリーを作るときの値. 省略すると 0・`false`・null |

- [型がほかから決まる](blackboard.md#キーの型)キーには不要. C# からだけ書くキーなどに使う
- `bool` の初期値は `true` か `false`. `1`・`0` は不可
- `Blackboard.Set` やノードがすでに書いた値があれば、`initial_value` は使わない

## SubTree

別のツリーを呼ぶ. 構築時に展開されるので、呼び出しに実行時のコストはない.

```xml
<Kodama>
  <Tree id="Main">
    <SubTree id="Approach" speed="0.8" target="{player}"/>
  </Tree>
  <Tree id="Approach">
    <Chase speed="{speed}" target="{target}"/>
  </Tree>
</Kodama>
```

呼び先のキーは呼び出しごとに閉じる. 外とつなぐには引数で渡す.

| 書き方 | 意味 |
| --- | --- |
| `target="{player}"` | 呼び先の `target` を呼ぶ側の `player` につなぐ. 読み書きとも同じキーになる |
| `speed="0.8"` | 呼び先の `speed` にリテラルを渡す. 呼び先が書き込むキーには不可 |
| 指定なし | 呼び出しごとの非公開のキー |
| `_autoremap="true"` | 指定のないキーを、呼ぶ側の同名のキーにつなぐ. `_` で始まるキーは除く |

- 呼び先が使っていないキーを渡すとエラー
- 自分自身を呼ぶ（間に別のツリーを挟む場合も含む）とエラー
- `SubTree` に子は書けない

非公開のキーは、呼び出しの場所ごとに別. 同じ `Approach` を2か所から呼んでも、値は混ざらない. ただし、同じ場所に何度入っても値は残る. `initial_value` に戻るのはツリーを作るときだけなので、入るたびに初期化するなら `Script` で書く.

引数でつないだキーでは、呼び先の `<Variable>` の `initial_value` は使わない. 初期値は呼ぶ側で決める.

### @ キー

引数に `{@key}` と書くと、どの深さからでも入口のツリーの `key` につながる. 途中のツリーに引数を並べなくて済む.

```xml
<Kodama>
  <Tree id="Main">
    <SubTree id="Fight"/>
  </Tree>
  <Tree id="Fight">
    <SubTree id="Aim" target="{@player}"/>
  </Tree>
  <Tree id="Aim">
    <Attack target="{target}"/>
  </Tree>
</Kodama>
```

使えるのは SubTree の引数だけ. ノードのポートやスクリプトに `@` を書くとエラー.

## 複数ファイル

SubTree は、別のファイルのツリーも `id` だけで呼べる. `KodamaRunner` や `Build` に渡すのは入口のファイルだけでよく、呼び先はインポート時に集められる.

呼び先のファイルを変えると、呼ぶ側も検査し直される.
