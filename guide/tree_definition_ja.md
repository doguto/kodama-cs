# 定義ファイル

[English](tree_definition.md) | 日本語

`Assets/` に置いた `.kodama.xml` が定義ファイルになる. 普通の `.xml` を使うには、インスペクターの Importer で `KodamaTreeImporter` を選ぶ.

## 構成

```xml
<Kodama>
  <Tree id="Main">
    <Variable name="hp" type="int" initial_value="100"/>
    <Sequence>
      ...
    </Sequence>
  </Tree>
  <Tree id="Patrol">
    ...
  </Tree>
</Kodama>
```

- `<Tree>` は `<Variable>` を0個以上並べたあと、ノードを1つ
- 入口のツリーは、`KodamaRunner` の `Tree Id` か `KodamaBuilder.Build` の引数で指定
- ノードは組み込み（[builtin_nodes_ja.md](builtin_nodes_ja.md)）か、`[KodamaNode]` で付けた名前

## Variable

キーの型を宣言. ポートや代入から型が決まるキーには不要で、C# からだけ書くキーのように型を推論できない場合に使う.

```xml
<Variable name="ammo" type="int"/>
<Variable name="stunned" type="bool" initial_value="false"/>
```

- `type`: `int`・`float`・`bool`・`string`
- `initial_value`: ツリーを作るときの値. Blackboard にすでに書いた値があればそちらを優先

## SubTree

別のツリーを呼ぶ. ツリーの構築時に展開されるので、実行時のコストはない.

```xml
<Tree id="Main">
  <SubTree id="Approach" speed="0.8" target="{player}"/>
</Tree>
<Tree id="Approach">
  <MoveToTarget speed="{speed}" target="{target}"/>
</Tree>
```

呼び出し先のキーは呼び出しごとに閉じる. 外とつなぐには引数で渡す.

| 書き方 | 意味 |
| --- | --- |
| `target="{player}"` | 呼び出し先の `target` を呼び出し元の `player` につなぐ |
| `speed="0.8"` | 呼び出し先の `speed` にリテラルを渡す. 呼び出し先が書き込むキーには不可 |
| 指定なし | 呼び出しごとの非公開キー |
| `_autoremap="true"` | 指定のないキーを同名のキーにつなぐ. `_` で始まるキーは除く |

- 呼び出し先にないキーを渡すとエラー
- 再帰呼び出しはエラー

### @ キー

SubTree の引数に `{@key}` と書くと、どの深さからでも入口のツリーの `key` につながる.

```xml
<Tree id="Main">
  <SubTree id="Fight"/>
</Tree>
<Tree id="Fight">
  <SubTree id="Aim" target="{@player}"/>
</Tree>
```

SubTree の引数以外では使えない.

## 複数ファイル

SubTree はファイルをまたいで、`id` だけで呼べる. ツリーの `id` はプロジェクト全体で一意.
