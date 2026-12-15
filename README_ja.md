# kodama-cs

**[kodama](https://github.com/doguto/kodama)（行動決定木ライブラリ）の C# / Unity 版**

設計は [docs/design_ja.md](docs/design_ja.md)、進め方は [docs/tasks_ja.md](docs/tasks_ja.md).

## 構成

```
Packages/com.doguto.kodama/   UPM パッケージ
  Runtime/                    Kodama（実行系・ビルダー・Runner）
  Editor/                     Kodama.Editor（Importer・ビルド前検査）
  UniTask/                    Kodama.UniTask（UniTask があるときだけコンパイル）
  Tests/Editor/               Edit Mode のテスト
Sandbox/                      テスト用の Unity プロジェクト（パッケージを file: で参照）
src/Kodama.SourceGenerator/   Source Generator
test/                         Source Generator のテスト
tools/meta.py                 パッケージ内の .meta を作る・検査する
```

## 開発

- Unity のテスト: `Sandbox/` を Unity 6000.0 で開き、Test Runner で実行
- Source Generator のテスト: `dotnet test kodama-cs.sln`
- Unity を開かずにパッケージへファイルを足したら `python3 tools/meta.py` で .meta を作る（CI は `--check` で .meta の過不足を検査）

### CI

GitHub Actions. Source Generator のテストと .meta の検査は常に、Unity のテストは GameCI で Secret に Unity のライセンスがあるときだけ実行する.

| Secret | 内容 |
| --- | --- |
| `UNITY_LICENSE` | ライセンスファイル（`.ulf`）の中身 |
| `UNITY_EMAIL` | Unity アカウントのメールアドレス |
| `UNITY_PASSWORD` | Unity アカウントのパスワード |

取得手順は GameCI のドキュメント（Activation）を参照.
