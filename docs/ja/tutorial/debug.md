# 見る・直す

## グラフで見る

1. `Guard.kodama.xml` を右クリックし、`Open in Kodama Graph`
2. Play して、Hierarchy で `Guard` を選ぶ

実行中のノードが黄、`Success` が緑、`Failure` が赤で表示される. `SubTree` をダブルクリックすると中が開く.

ツリーの編集もここでできる. 保存先は同じ XML で、手で書いた部分の空白やコメントは変わらない. 操作は[グラフエディタ](../reference/graph-editor.md).

## 誤りを直す

`Patrol.kodama.xml` の `MoveTo` の `goal` を `gaol` と書き間違えて保存すると、Console に出る.

```
Assets/Patrol.kodama.xml:5:7: <MoveTo> has no port 'gaol'
```

ファイル・行・列の順. 検査は Play の前に終わり、誤りが残っていると Player のビルドも止まる. 実行してその枝に入るまで気づかない、ということがない.

メッセージの一覧は[エラー](../reference/errors.md).

## エディタの補完

`Tools > Kodama > Export XML Schema` を選ぶと、プロジェクト直下に `kodama.xsd` ができる. 定義ファイルから参照すると、Rider や VS Code（XML の拡張が必要）で、自作のノードも含めて補完が効く.

```xml
<Kodama xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
        xsi:noNamespaceSchemaLocation="../kodama.xsd">
```
