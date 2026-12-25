# タスク

日本語のみ.

[design_ja.md](design_ja.md) の実装を、レビューしやすい PR の単位に分けたもの. 1 PR は数百行を目安にし、上から順に1つずつ出す. 2-3・2-4・2-6、3 と 4、7 と 8 は並行可.

## フェーズ 1: 土台

| # | PR | 内容 | 依存 | レビューで見るところ |
| --- | --- | --- | --- | --- |
| 1 | リポジトリの骨組み | UPM パッケージ（`package.json`・asmdef 3つ）、テスト用の Unity プロジェクト `Sandbox/`（`testables`）、Source Generator の csproj、CI（GameCI・`dotnet test`） | なし | asmdef の依存、`Kodama.UniTask` の有効化の条件. CI には Unity のライセンスの Secret の登録が必要 |
| 2-1 | Status とエラー | `Status`・`Location`・`KodamaBuildException`. テストの asmdef（`Kodama.Tests.Editor`） | 1 | エラーメッセージの形（`file:line:column: ...`. テストは 7 以降の誤りを報告するテストで）、テストの asmdef |
| 2-2 | スロット | `Slot<T>`（値と版番号）・`SlotType`（型ごとの生成・代入） | 2-1 | ボックス化しないこと、`MakeGenericType` を使わないこと |
| 2-3 | リテラルの読み取り | 数値・`bool`・`string`・`Vector2` / `3` / `4`・`Quaternion`・`Color`・`enum`. それ以外の型の登録 | 2-2 | 書き方（`1,2,3` など）、`InvariantCulture`、読めないときのエラー |
| 2-4 | Blackboard | スロット配置（キー → 番号と型）・個体ごとの `Slot[]`・名前での `Get` / `Set`・型の検査 | 2-2 | 配置は共有、`Slot[]` は個体ごと |
| 2-5 | ポート | `In<T>` / `Out<T>`（struct）・`PortSchema`・`PortBinder` | 2-3, 2-4 | ポートが struct であること、`Out.Set` で版番号が上がること、既定値の持ち方 |
| 2-6 | InjectTable | 型 → 値の表・`Add`・`Require`（ノード名・フィールド名・型付きのエラー） | 2-1 | 同じ型の二重登録はエラー、型は完全一致で引く |
| 3 | Source Generator | `[Port]`・`[KodamaInject]`・`[KodamaNode]` からスキーマ・`Bind`・登録コードを生成. `[KodamaLiteralParser]` を付けた `LiteralParser<T>` の登録コードを生成. 診断. `dotnet test` で生成結果を確認 | 2-5, 2-6 | 生成するコードの形. 以降のテストはこれでノードを書く |

## フェーズ 2: 実行系

XML なしで、手で組んだツリーでテストする.

| # | PR | 内容 | 依存 | レビューで見るところ |
| --- | --- | --- | --- | --- |
| 4 | strand と Tree | `Node` / `NodeResult`・`Strand`・`Tree`（`Tick`・`Halt`・`Reset`）・`Context`（時刻は必要なときだけ読む）・`ActionNode`・`SyncActionNode`・`DecoratorNode`・`ControlNode`・`ScriptFunction` の基底・1 tick に Action は1つ・`check` | 2-5, 3 | C++ の strand との対応 |
| 5-1 | 組み込みの Control | `Sequence`・`SequenceWithMemory`・`Fallback`・`SyncSequence`・`SyncFallback` | 4 | C++ から移植したテスト |
| 5-2 | Parallel | `Parallel`・`ParallelAll`（子ごとの strand） | 5-1 | C++ の `test_nodes` から移植したテスト |
| 6 | 組み込みの Decorator と葉 | `Inverter`・`ForceSuccess`・`ForceFailure`・`Repeat`・`Retry`・`KeepRunningUntilFailure`・`Timeout`・`Delay`・`Sleep`・`AlwaysSuccess`・`AlwaysFailure` | 4 | 時刻を使うノードのテスト（Play Mode でフレームを進める） |

## フェーズ 3: 定義ファイルから Template を作る

| # | PR | 内容 | 依存 | レビューで見るところ |
| --- | --- | --- | --- | --- |
| 7 | XML パーサ | C++ から移植. `System.Xml` は使わない. 行・列を保持 | 2-1 | エラーの位置 |
| 8 | スクリプト（構文） | 字句解析・構文解析・AST | 2-1 | C++ の `test_script` から移植したテスト |
| 9 | スクリプト（型と実行） | 型の検査・型付きの式の木へのコンパイル・ScriptFunction の呼び出し | 8 | ボックス化がないこと |
| 10-1 | Analyzer（構造） | IR・構造の検査・`<Variable>` の形・ノードの種別（SubTree なし） | 7, 9 | C++ と同じエラー |
| 10-2 | Analyzer（ポート） | `<Variable>` の初期値・登録ノードのポート・式の中の呼び出しの引数. 変更ごとに PR を分ける | 10-1 | C++ と同じエラー |
| 10-3 | Analyzer（型） | キーの型の表・型推論・Switch の case の型 | 10-2 | 型を定義ファイルだけから決め、Blackboard から独立していること |
| 11 | Analyzer（SubTree） | シグネチャ・SubTree の展開・キーの付け替え | 10-3 | C++ の `test_analyzer` から移植したテスト |
| 12 | Generator と Template | 平坦化・スロット配置・`TreeTemplate`・`Instantiate`（式の複製・`InjectTable`）. `If`・`While`・`IfElse`・`Switch`・`Script` もここで実行可能に | 5, 6, 11 | 3段階の構築の中心. `Instantiate` に辞書・文字列の操作がないこと |
| 13 | GC のテスト | 全組み込みノードで tick の確保が 0（`Is.Not.AllocatingGCMemory()`） | 12 | |

## フェーズ 4: 最適化

| # | PR | 内容 | 依存 |
| --- | --- | --- | --- |
| 14 | Optimizer の枠組みとファジング | 枠組みと、最適化なし・ありでイベント列が一致することのファジング | 12 |
| 15 | 構造の最適化 | `flatten`・`single_child`・`transparent_decorator`・`sync_group` | 14 |
| 16 | 定数とリテラルの最適化 | `constant_leaf`・`constant_child`・`literal_condition`・`literal_branch`・`literal_case`・`status_map`・`expired_timeout` | 14 |
| 17 | スクリプトの最適化 | `script_fold`・`script_merge` | 14 |

## フェーズ 5: Unity 連携

| # | PR | 内容 | 依存 |
| --- | --- | --- | --- |
| 18 | Importer | `KodamaTreeAsset`・`.kodama.xml` の判定・読み込み時の検査・SubTree の呼び先の解決・プロジェクト全体での id の一意性・ポートのスキーマが変わったら検査し直す | 12 |
| 19 | Runner | `KodamaBuilder.Build`（キャッシュ）・`KodamaRunner`（timeScale の選択）・`KodamaTickGroup` | 18 |
| 20 | ビルド前検査 | `IPreprocessBuildWithReport` | 19 |

## フェーズ 6: 検証と拡張

| # | PR | 内容 | 依存 |
| --- | --- | --- | --- |
| 23 | IL2CPP の検証 | ストリッピング High の Player ビルド・`Il2CppSetOption`・ベンチ | 20 |
| 24 | XSD の書き出し | 登録されているノードとポートから XML スキーマを生成 | 18 |
| 25 | 実行中のツリーの表示 | 読み取り専用のウィンドウ | 20 |

## フェーズ 7: ベンチマーク

計測は Player ビルド（Mono・IL2CPP）で行う. Editor の Play Mode の数値は使わない.

| # | PR | 内容 | 依存 | レビューで見るところ |
| --- | --- | --- | --- | --- |
| 26 | ベンチの枠組み | `bench/` の Unity プロジェクト・Player ビルドと計測の自動化・結果の CSV と集計. ケースは C++ の `bench/` と同じ（葉1個・横・深さ・条件の再評価・SubTree・配達ロボットのシナリオ）に加え、`Instantiate` の時間と確保量、N 個体（100・1,000・10,000）の1フレームの時間. 指標は tick 時間の p50・p99 と GC Alloc | 19, 23 | ケースが C++ 版と同じ動作か. 計測方法（ウォームアップ・回数・中央値） |
| 27 | 他ライブラリとの比較 | 同じケースを他の BT ライブラリで書いて計測. 結果と注意点を `bench/README_ja.md` に | 26 | 各ライブラリで同じ動作になっているか. 書けないケースの扱い |

比較の対象:

| ライブラリ | ライセンス | 扱い |
| --- | --- | --- |
| Unity Behavior（`com.unity.behavior`） | Unity Companion License | UPM で導入 |
| NPBehave | MIT | 取得スクリプトで導入 |
| Fluid Behavior Tree | MIT | 取得スクリプトで導入 |
| Bonsai | MIT | 取得スクリプトで導入 |
| Active Logic | AGPL-3.0 | リポジトリに含めない. 取得スクリプトで手元にのみ導入 |

- 他ライブラリのソースはリポジトリに含めず、取得スクリプト（版を固定）で導入
- 有料のアセット（Behavior Designer・NodeCanvas など）は対象外
- イベント駆動のライブラリ（NPBehave・Bonsai）は条件の扱いが違うため、毎 tick 再評価するケースでは仕事量が異なることを明記

## フェーズ 8: グラフでの編集

設計は [ツリーの編集](design_ja.md#ツリーの編集).

| # | PR | 内容 | 依存 | レビューで見るところ |
| --- | --- | --- | --- | --- |
| 28 | XML の編集 | テキスト上の範囲を持つ読み取りと、要素・属性の追加・変更・移動・削除. ウィンドウはなし | 7 | 変えた所以外のテキストが1文字も変わらないこと. コメントの付き方 |
| 29 | グラフの表示 | 読み取り専用のウィンドウ. 自動配置・タブ・`SubTree` への移動・未登録のノード | 28 | GraphView に触るクラスが分かれているか. 200 ノードほどのツリーでの見た目と重さ |
| 30-1 | ポートの入力 | ノードの上での、ポートの値とキー・式の入力. `Undo`・保存・外での変更 | 29 | 打ち込みの操作感. 省略したポートを XML に書かないこと |
| 30-2 | グラフの編集 | ノードの追加・接続・並べ替え・貼り付け・削除・`Switch` の case・`SubTree` の引数・`Variable` | 30-1 | 操作感. つながっていないノードの扱い |
| 31 | 誤りの表示 | ノード単体の誤りと、Analyzer の誤り | 30-2 | |
| 32 | Play 中の表示 | 個体の状態の色・`SubTree` の呼び出しの区別. `Tree Window` を消して、これに統合 | 29 | 実行時のノードに足す記録が、Release に入らないこと. `Tree Window` でできたことが残っているか |

## 保留

今後のアップデートで入れる. 番号は変えない.

| # | PR | 内容 | 依存 |
| --- | --- | --- | --- |
| 21 | async（Awaitable） | `AsyncActionBase`・`AwaitableActionNode`・`tree.RunAsync()` | 19 |
| 22 | async（UniTask） | `Kodama.UniTask`・`UniTaskActionNode`・`RunUniTaskAsync()`. CI は UniTask なし・ありの2通りで Unity のテストを回す（ありは CI の中で `Sandbox/Packages/manifest.json` に UniTask を追記. VContainer と同じ方式） | 21 |
| 20-2 | ホットリロード | Play 中に定義ファイルを変えたら、実行中のツリーを差し替える. 自動か手動かは未定. 自動で最初からやり直す実装が #73 にある | 20 |

## 着手前に決めること

- `WaitSignal` / `tree.Signal()`: C++ 版にないノード. C# 版のみに足すか、C++ 版にも入れるか
- C++ 版との適合テスト: kodama（C++）にまだ `conformance/` がない. C++ 側で作ってから取り込む
