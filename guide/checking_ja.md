# エラーの検出

[English](checking.md) | 日本語

## 定義ファイルの検査

次のときに検査され、誤りは位置付きで Console に出る.

| とき | 対象 |
| --- | --- |
| 定義ファイルを保存して Unity に戻ったとき | 変えたファイルと、それを呼ぶファイル |
| C# を変えたとき | すべての定義ファイル |
| Player のビルド | すべての定義ファイル. 誤りがあればビルドが失敗 |

```
Assets/Enemy.kodama.xml:12:7: <MoveTo> requires port 'goal'
```

検査する主なもの.

- XML の構文、未知の要素・属性
- 子の数（デコレータは1つ、制御ノードは1つ以上、など）
- ポート名・必須のポート・リテラルが型として読めるか
- キーの型の食い違い（ポート同士・`<Variable>`・スクリプト）
- スクリプトの構文と型
- SubTree の未知の id・存在しないキー・再帰

1つのファイルについて出る誤りは、1度に1つ. 直すと次の誤りが出る.

## ツリーを作るとき

`KodamaBuilder.Build` も同じ検査をし、誤りがあれば `KodamaBuildException` を投げる. `Instantiate` は次の場合に投げる.

- `[KodamaInject]` に渡すものが `InjectTable` にない
- 渡した Blackboard の値の型が、ツリーのキーの型と違う

tick 中に型やキーの誤りで失敗することはない.

## ノードの C#

コンパイルエラーとして出る.

| ID | 内容 |
| --- | --- |
| `KODAMA001` | `partial` でない |
| `KODAMA002` | `[Port]`・`[KodamaInject]` を持つクラスが `KodamaComponent` を継承していない |
| `KODAMA003` | `[KodamaNode]` のクラスが、ノードの基底クラスを継承していない |
| `KODAMA004` | ノードが abstract かジェネリック |
| `KODAMA005` | ノード名の重複 |
| `KODAMA006` | `Bind` を手で書いている |
| `KODAMA007` | `[Port]` のフィールドが `In<T>`・`Out<T>` でない |
| `KODAMA008` | `[KodamaLiteralParser]` のクラスを作れない |

## 外部エディタでの補完と検査

`Tools > Kodama > Export XML Schema` で、プロジェクト直下に `kodama.xsd` を書き出す. Rider・VS Code などで要素名と属性名の補完が効く. 一度書き出すと、ノードやポートを変えるたびに自動で更新される.

定義ファイルから相対パスで参照する.

```xml
<Kodama xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
        xsi:noNamespaceSchemaLocation="../kodama.xsd">
```
