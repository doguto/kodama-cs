# 設計

日本語のみ.

kodama（C++）の C# / Unity 版の設計. C++ 版の設計（[design_ja.md](https://github.com/doguto/kodama/blob/main/docs/design_ja.md)）を前提に、C# と Unity で変わる部分を中心に記載.

## 目的と前提

- Unity のゲーム AI と、インゲームのフロー（チュートリアル・イベント進行など）の記述に使う Behavior Tree
- C++ 版と同じ定義ファイル（XML）・同じ意味論. strand の先端から再開、1 tick に Action は1つ、条件は式の中で呼ぶ
- 対象は Unity のみ（6000.0 LTS 以上・C# 9・API 互換性 .NET Standard 2.1）. Unity 以外での利用は想定せず、そのための抽象化も持たない
- tick はメインスレッドのみ
- 1 tick 中のヒープ確保ゼロ（GC Alloc 0 B/tick）. Mono・IL2CPP の両方で
- 多数のエージェントが出入りする前提. 個体の生成（Instantiate）を安く、構築の重い処理は種類ごとに1回

### C++ 版との違いの要点

| 項目 | C++ | C# |
| --- | --- | --- |
| 構築の単位 | `build` 1回で `Tree` 1本 | `TreeTemplate` を種類ごとに1回作り、個体ごとに `Instantiate` |
| ポートの宣言 | `In<T> x{this, "x"}` | `[Port] In<T> x;`（Source Generator がスキーマと `Bind` を生成） |
| ポートの実体 | スロットへのポインタ | `struct In<T>`. 中身は `Slot<T>` への参照1つ |
| 個体ごとの依存 | ファクトリーのクロージャ | `[KodamaInject]`. `Instantiate` 時に1回解決 |
| 葉のアクションの基底 | `Action` | `ActionNode`（`System.Action` との衝突を避ける） |
| ノードと ScriptFunction の基底 | `Component` | `KodamaComponent`（`UnityEngine.Component` との衝突を避ける） |
| ノードの基底 | `Action`・`SyncAction`・`Decorator`・`Control` | `ActionNode`・`SyncActionNode`・`DecoratorNode`・`ControlNode` |
| 式から呼ぶ部品 | `Condition` | `ScriptFunction`（ノードではないので `Node` を付けない. スクリプトから関数として呼ぶ） |
| 時刻 | 時計を読む（差し替え可） | ツリーが `Time` を読む（差し替えなし）. `double` 秒. 期限も `double` 秒で持つ（XML の属性は C++ と同じ `milliseconds`） |
| スレッド | 他スレッドから `post`・`wake` | メインスレッドのみ |
| async | なし | 保留. 入れるなら Awaitable（本体）・UniTask（あるときだけ） |

### C++ 版から外すもの

ロボット（ROS 2 の制御ループ）のための機能で、Unity では使わないもの.

| C++ | 外す理由 |
| --- | --- |
| `Tree::post` / `Inbox`（他スレッドからのロックなしの書き込み） | Unity ではメインスレッドから `Blackboard.Set` すれば足りる |
| `Tree::sleep` / `wake` | Unity は `Update` から tick する |
| 時計の差し替え（`set_clock`） | 時刻は Unity の `Time` で決まる. テストのための差し替えも、tick にコストがかかるので入れない |
| `kodama_check_trees`（組み込みの葉だけを知る検査） | 読み込み後の検査とビルド前検査が、登録済みノードまで含めて検査する |

## 全体像

```mermaid
flowchart LR
  subgraph editor["Unity Editor"]
    xml["*.kodama.xml"] --> importer["Importer"]
    importer --> asset[("KodamaTreeAsset")]
    asset --> check["検査<br/>（読み込みがすべて終わった後）"]
    check -- "file:line:column" --> console[Console]
  end
  subgraph compile["C# コンパイル"]
    code["[KodamaNode] partial class"] --> gen["Source Generator"]
    gen --> generated["ポートのスキーマ・Bind・登録"]
  end
  subgraph player["実行時"]
    asset --> template["TreeTemplate<br/>種類ごとに1回・共有"]
    generated --> template
    template -- "Instantiate(blackboard, injectTable)" --> tree["Tree<br/>個体ごと"]
    runner["KodamaRunner / KodamaTickGroup"] -- "Tick()" --> tree
  end
```

## アセンブリ構成

| アセンブリ | 依存 | 有効になる条件 | 内容 |
| --- | --- | --- | --- |
| `Kodama` | UnityEngine | 常に | 実行系・ビルダー・`TreeTemplate`・`KodamaTreeAsset`・`KodamaRunner`・`KodamaTickGroup`・Awaitable 版の async（保留） |
| `Kodama.Editor` | `Kodama`・UnityEditor | Editor のみ | Importer・ビルド前検査・XSD の書き出し・実行中のツリーの表示 |
| `Kodama.UniTask` | `Kodama`・`UniTask` | UniTask があるとき | UniTask 版の async（保留. 今は asmdef だけ） |
| `Kodama.SourceGenerator` | Roslyn 4.3（`netstandard2.0`. Unity の要件） | `Kodama` を参照するアセンブリ | ポートのスキーマ・`Bind`・`[KodamaInject]`・登録コード・診断 |

`Kodama.UniTask` は asmdef の `versionDefines` と `defineConstraints` で、UniTask があるときだけコンパイルする.

```json
{
  "name": "Kodama.UniTask",
  "references": ["Kodama", "UniTask"],
  "defineConstraints": ["KODAMA_UNITASK"],
  "versionDefines": [
    { "name": "com.cysharp.unitask", "expression": "2.0.0", "define": "KODAMA_UNITASK" }
  ]
}
```

- UPM で UniTask が入っていれば `KODAMA_UNITASK` が定義され、なければアセンブリごとコンパイルされない（存在しない参照でもエラーにならない）
- `versionDefines` はパッケージにしか効かない. UniTask を `.unitypackage` で Assets に入れた場合は、Scripting Define Symbols に `KODAMA_UNITASK` を手で追加
- Awaitable は Unity 6 に標準であるので、本体に入れる
- Source Generator の DLL は `Kodama` の asmdef の下に置き、`Kodama` を参照するアセンブリにだけ効かせる. async の基底クラスを継承するユーザーのアセンブリも `Kodama` を参照するので、同じく生成される

## 構築と実行

C++ 版は「起動時に1回 build、ツリーは1本」が前提. ゲームでは同じツリーの個体が多数出入りするため、構築を3段階に分け、重い処理を種類ごとに1回にする.

| 段階 | いつ | 処理 | 結果 |
| --- | --- | --- | --- |
| 1. 検査 | Editor の読み込み時・ビルド前 | XML の解析・Analyzer. 誤りを位置付きで出し切る | `KodamaTreeAsset`（中身はテキスト） |
| 2. Template | ツリーの種類ごとに1回. `KodamaBuilder.Build` の初回 | 解析 → Analyzer → Optimizer → 平坦化. スロット配置・リテラルの変換・式の型付き AST・ファクトリーを確定 | `TreeTemplate`. 不変で、全個体で共有 |
| 3. Instantiate | 個体ごと | `Slot[]` とノードを生成し、ポートを番号で結ぶ. 名前の検索・文字列の操作なし | `Tree` |

```csharp
public sealed class EnemySpawner : MonoBehaviour
{
    [SerializeField] KodamaTreeAsset enemyAsset;   // Enemy.kodama.xml をインスペクターでドラッグ
    TreeTemplate template;

    // その場で構築してキャッシュ. 先に作りたければロード中などに呼ぶ
    void Awake() => template = KodamaBuilder.Build(enemyAsset, "Enemy");

    // 個体ごと. injectTable は [KodamaInject] に渡すもの
    Tree Spawn(Blackboard blackboard, InjectTable injectTable) => template.Instantiate(blackboard, injectTable);
}
```

- 構築は `Build` の中で同期的に行う. `Warmup()` のような別の段階は設けない（`Instantiate` 済みの個体の作り置きは `[KodamaInject]` が個体ごとに決まらないため Template ではできず、JIT の暖機はユーザーのコードの副作用を起こすため）
- 作った Template は、入口の `KodamaTreeAsset` がツリーの id ごとに持つ. アセットと寿命が同じなので、別にキャッシュを消す必要がない. 登録済みのノードは変わらず、未登録なら構築が失敗するので、ノードが後から登録されても作り直さなくてよい. Editor では、定義ファイルが変わったらキャッシュを捨てる
- `KodamaTreeAsset` のロード方法は問わない. 直接参照・Resources・Addressables のどれで取ったものでも `Build` に渡せる
- アセットではない XML（ダウンロードしたもの・StreamingAssets・MOD など）は、`Build(IReadOnlyList<KodamaSource> sources, string treeId)` にテキストで渡す. SubTree の呼び先も利用者がすべて渡し、足りなければ `Build` が足りないツリーをすべて並べてエラーにする. Template はキャッシュしない
- 構築を非同期・フレーム分割にしたくなるほど重いツリーが出てきたら `BuildAsync` を検討

### Template を Blackboard から独立させる

- キーの型は定義ファイルだけから決める（ポート・`<Variable>`・スクリプトの代入から推論）. C++ 版のように既存の Blackboard の型を推論の入力にしない
- 外から渡した Blackboard との型の食い違いは、`Instantiate` 時に検査してエラー
- これにより、同じ Template をどの個体・どの Blackboard でも使える

### Blackboard

- Template のスロット配置（キー → 番号）に従い、個体ごとに `Slot[]` を確保. 名前での検索は構築時と `Blackboard.Set/Get`（tick の外）のみ
- `Blackboard` はツリーと同じくメインスレッドから使う. ロックはしない（NPBehave・Bonsai など Unity 向けの BT と同じ）. 別スレッドの処理の結果は、メインスレッドに戻ってから `Set` する
- 複数の個体で共有するデータ（分隊の目標など）は Blackboard では共有しない. 共有データを持つコンポーネントを `[KodamaInject]` し、ノードがそこを読み書きする

### 式とスクリプト

Template には型付き AST を持たせ、`Instantiate` でその個体のスロットを結んだ実行用の式の木を作る（複製）.

- 型付き AST は、評価の木を作る関数（`ScriptFactory`）の木として持つ. スロットの番号・型による分岐・定数はコンパイルで決め、関数はスロットを結んだノードを `new` するだけ. 評価のノードは実行に要るフィールドだけを持つ
- 評価のノードの基底は `ScriptEvaluator<T>`（T は bool・int を計算する `long`・float を計算する `double`・string）で、ボックス化しない. 型の変わらない読み出し・定数・三項はジェネリック（`Read<T>`・`Constant<T>`・`Ternary<T>`）. 代入は値の比較に `==` を使うため型ごとのクラスにする. 演算子は struct の型引数にして、型ごとに特殊化させる（C++ のテンプレートと同じ形）
- 整数は 2 の補数で桁あふれさせ、0 で割ると 0. `long.MinValue / -1` は例外にせず `long.MinValue`（C++ と同じ）

- tick のコストは C++ と同じ（スロットへの参照を1回たどるだけ）. 代わりに `Instantiate` で式のノード数だけ確保する
- 式を全個体で共有し、評価時に `Slot[]` を番号で引く方式は採らない. tick ごとに参照が1段増えるうえ、式の中の ScriptFunction の呼び出しはポートと `[KodamaInject]` を持つ個体ごとのオブジェクトなので、どのみち式の一部は個体ごとに作る必要がある

### 条件の再評価

`While` の条件は、読むキーの値が変わった tick だけ評価し直す.

- `Generator` が条件の読むスロットを調べ、`Instantiate` で印（`Slot.Blackboard`）を付ける. 印のあるスロットの値が変わると Blackboard の `WatchedVersion` が進む. `Strand` は、前に条件を確かめたときから進んでいなければ条件を飛ばす
- 版はスロットごとではなく Blackboard に1つ. 変わらない tick の確認が、条件の数によらず1回の比較で済む. 代わりに、どれか1つが変わると実行中の経路の条件をすべて評価し直す
- 書き込みはすべて `Slot<T>.Write` を通り、`EqualityComparer<T>.Default` で比べて違うときだけ進む（センサの値を毎 tick 書いてよい）. `IEquatable<T>` のない struct は、条件が読むキーに書くと比較でボックス化する
- ScriptFunction は、`Evaluate` が `In` の値・定数・ローカル変数・組み込みの演算子・`System.Math` だけを使うと Source Generator が言い切れるときだけ飛ばす. `[KodamaInject]`・`Context`・フィールド・参照型の中身などを読むものを含む条件は、毎 tick 評価する
- `Timeout` や、`Check` を override した自作のノードは、毎 tick `Check` する

### 再利用

- 根が終わると `Tree.Tick()` は `Reset()` まで `Idle` を返す. C++ 版の `initialize()` を呼び直すのと同じ
- `Tree.Reset()` で作り直さずに最初から. オブジェクトプールで個体を使い回す場合に使う
- 構築済みの Template をインポート時に直列化して、実行時の解析を省く案は保留. Template をキャッシュすれば解析は種類ごとに1回で済み、ノードの C# を変えるたびに直列化した結果が無効になる複雑さに見合わない. 計測で必要になれば再検討

## Source Generator

C# のフィールド初期化子では `this` を参照できず、C++ の `In<T> x{this, "x"}` は書けない. そのため、属性を付けたフィールドから Source Generator がコードを生成する.

| する | しない |
| --- | --- |
| `[Port]` からポートのスキーマ（静的）と `Bind` を生成 | XML の読み込み |
| `[KodamaInject]` の解決を `Bind` に生成 | ツリーのコード生成 |
| `[KodamaNode]` から登録コードを生成 | |
| 診断: `partial` でない・基底クラスが違う・abstract / ジェネリックのノード・ノード名の重複・`Bind` の手書き・`In` / `Out` でない `[Port]`・作れない `[KodamaLiteralParser]` | |

### 生成するコード

```csharp
[KodamaNode("MoveTo")]
public sealed partial class MoveTo : ActionNode
{
    [Port] In<Vector3> target;
    [Port] In<float> speed = 3.5f;
    [Port] Out<bool> arrived;
    [KodamaInject] NavMeshAgent nav;
    // ...
}
```

```csharp
partial class MoveTo
{
    // 登録・Editor での検査はこれを読む. ユーザーのクラスを作らずにポートが分かる
    internal static readonly PortSchema[] KodamaPorts =
    {
        PortSchema.In<Vector3>("target"),
        PortSchema.In<float>("speed", 3.5f),
        PortSchema.Out<bool>("arrived"),
    };

    // Instantiate 時に1回呼ばれる
    protected override void Bind(in PortBinder portBinder, InjectTable injectTable)
    {
        target = portBinder.In<Vector3>(0);
        speed = portBinder.In<float>(1);
        arrived = portBinder.Out<bool>(2);
        nav = injectTable.Require<NavMeshAgent>("MoveTo", "nav");   // 型で引く. 無ければノード名・フィールド名付きのエラー
    }
}

// アセンブリごとの登録コード. Unity では起動時（RuntimeInitializeOnLoadMethod・InitializeOnLoadMethod）に ComponentRegistry へ追加
ComponentRegistry.Add("MoveTo", ComponentCategory.Action, MoveTo.KodamaPorts, static () => new MoveTo());
```

- 種別（`ComponentCategory`）は基底クラスで決まる
- 同じ型の再登録は許す（Editor の Play 開始時や、ドメインのリロードなしで Play し直すと登録が再び走るため）. 別の型が同じ名前を使うとエラー

- ポート名の既定はフィールド名. `[Port("name")]` で変更
- 既定値はフィールド初期化子に書く（`In<Vector3> home = new Vector3(1, 2, 3);`）. 生成コードはその式と、ファイル先頭の `using` を写す. 式は `KodamaPorts` の初期化（登録時）にも評価されるので、副作用のある式は書かない
- 定義ファイルに書くリテラルは組み込みのパーサで変換. 組み込みは数値・`bool`・`string`・`Vector2`・`Vector3`・`Vector4`・`Quaternion`・`Color`・`enum`（名前で）. それ以外の型を使うときだけ `LiteralParser<T>` を継承したクラスに `[KodamaLiteralParser]` を付ける（起動時に登録）
- ポートのスキーマが静的なので、登録時にインスタンスを作らない. コンストラクタで Unity の API に触るクラスでも、Editor の検査で安全
- `In<T>` / `Out<T>` は struct. フィールドから `Slot<T>` を1回たどるだけで値に届き、個体あたりのオブジェクト数も減る
- 実行系が知るのは生成された `KodamaPorts` と `Bind` のみ. テスト用のノードも `[KodamaNode]` で書き、生成コードを使う

### `[KodamaInject]`: 個体ごとの依存

ゲーム AI のノードは「この個体の NavMeshAgent」のような個体ごとの依存を必ず持つ. C++ 版のようにファクトリーのクロージャで渡す方式は、Template を全個体で共有する設計と合わない.

- 渡すものは利用者が明示的に登録する. 持ち主の GameObject から `GetComponent` で暗黙に集める方式は採らない（分隊の共有データのように持ち主に付いていないもの・ScriptableObject・普通の C# のクラスを渡せず、何が渡るかもコードから読めないため）

```csharp
var injectTable = new InjectTable()
    .Add(GetComponent<NavMeshAgent>())
    .Add(transform)
    .Add(squad);   // 分隊のコンポーネントでも、普通のクラスでもよい

var tree = template.Instantiate(blackboard, injectTable);
```

- `InjectTable` は型 → 値の表を持つだけの具体的なクラス（インターフェースによる抽象化はしない）. `[KodamaInject]` のフィールドは型で引き、生成した `Bind` が `Instantiate` 時に1回だけ解決. tick 中の追加コストなし、リフレクションなし
- 見つからなければ `Instantiate` で「ノード名・フィールド名・型」付きのエラー
- `KodamaRunner` で動かすときは、`runner.InjectTable` にコードから足す. インスペクターに `Object` の一覧を持たせる方式は採らない（どの型で引かせるかを書けず、GameObject をドラッグするとコンポーネントではなく GameObject が入るため）
- 属性の名前は、DI コンテナの `[Inject]`（Zenject・VContainer）と同じファイルで使ってもぶつからないように `Kodama` を付ける
- DI コンテナ（VContainer など）とつなぐ場合も、そこから `InjectTable` に詰める. 専用の対応は持たない
- Blackboard に参照を入れる方式（`In<NavMeshAgent>` に `{nav}`）も使えるが、XML に書く配線が増える

### XML を Source Generator で読まない理由

- Unity では XML を Source Generator に届ける条件（`<名前>.<アナライザー名>.additionalfile`）が特殊で、届かないという報告もあり不安定
- ツリーをコードにするとホットリロードができない
- C++ 版でもツリーのコード生成は tick 性能に差がなく不採用
- XML の検査は Editor での読み込み時に完全にできる. 実行時のノードの型が分かるので検査範囲も広い
- XML のキー名を C# の定数として使いたくなったら、Source Generator ではなく Importer が `.cs` を書き出す

## ノードの API

| | `ActionNode` | `SyncActionNode` | `ScriptFunction` | `DecoratorNode` / `ControlNode` |
| --- | --- | --- | --- | --- |
| 記述場所 | XML の要素 | XML の要素 | `If`・`While` などの式の中 | XML の要素（子1つ / 1つ以上） |
| フック | `OnStart`・`OnTick`・`OnHalt` | `Tick()`（`NodeResult.Success`・`Failure` を返す） | `Evaluate()` | `Tick`・`Next`・`Halt`・`Check` |
| Running | 返せる | 返さない | 返さない | 子を積む・留まる |
| 1 tick に1つの制限 | 対象 | 対象外 | 対象外 | 対象外 |

Unity では 1 tick がおおむね1フレームなので、「Action の切り替えは1フレームに1回」.

### 例

```xml
<Tree id="Enemy">
  <Fallback>
    <While if="CanSee(target: {player}, range: 15.0)">
      <Sequence>
        <MoveTo target="{player_pos}" speed="5.0" arrived="{arrived}"/>
        <Attack damage="10"/>
      </Sequence>
    </While>
    <Patrol route="{route}"/>
  </Fallback>
</Tree>
```

```csharp
[KodamaNode("MoveTo")]
public sealed partial class MoveTo : ActionNode
{
    [Port] In<Vector3> target;
    [Port] In<float> speed = 3.5f;
    [Port] Out<bool> arrived;
    [KodamaInject] NavMeshAgent nav;

    protected override void OnStart()
    {
        nav.speed = speed.Value;
        nav.SetDestination(target.Value);
        arrived.Set(false);
    }

    protected override Status OnTick()
    {
        if (nav.pathPending || nav.remainingDistance > nav.stoppingDistance) return Status.Running;
        arrived.Set(true);
        return Status.Success;
    }

    // Running 中に外から中断されたときだけ呼ばれる
    protected override void OnHalt() => nav.ResetPath();
}

// すぐ終わる葉. 同じ tick の中で続けて実行される
[KodamaNode("PickNearestEnemy")]
public sealed partial class PickNearestEnemy : SyncActionNode
{
    [Port] Out<Transform> result;
    [KodamaInject] EnemySensor sensor;

    public override NodeResult Tick()
    {
        var nearest = sensor.Nearest();
        if (nearest == null) return NodeResult.Failure;
        result.Set(nearest);
        return NodeResult.Success;
    }
}

// 式の中で呼ぶ. 副作用を持たせない（Optimizer が畳み込むため）
[KodamaNode("CanSee")]
public sealed partial class CanSee : ScriptFunction
{
    [Port] In<Transform> target;
    [Port] In<float> range;
    [KodamaInject] Transform self;

    public override bool Evaluate()
        => (target.Value.position - self.position).sqrMagnitude < range.Value * range.Value;
}

// 終わってから seconds 秒は入り直さない
[KodamaNode("Cooldown")]
public sealed partial class Cooldown : DecoratorNode
{
    [Port] In<double> seconds;
    double readyAt;

    public override NodeResult Tick() => Context.Now < readyAt ? NodeResult.Failure : EnterChild();

    public override NodeResult Next(Status child)
    {
        readyAt = Context.Now + seconds.Value;
        return (NodeResult)child;
    }
}

// 子をランダムな順で試し、最初に Success した子で終わる
[KodamaNode("RandomFallback")]
public sealed partial class RandomFallback : ControlNode
{
    int[] order;   // Initialize で確保. tick 中に確保しない
    int cursor;

    protected override void Initialize() => order = new int[ChildCount];

    public override NodeResult Tick()
    {
        Shuffle(order);
        cursor = 0;
        return EnterChild(order[cursor]);
    }

    public override NodeResult Next(Status child)
    {
        if (child == Status.Success || ++cursor == order.Length) return (NodeResult)child;
        return EnterChild(order[cursor]);
    }
}
```

## async

**保留. 今後のアップデートで入れる.** それまで、時間のかかる処理は `ActionNode` の `OnTick` で終わったかを聞き、ツリーの終わりは `Tick()` の戻り値で見る. 以下は入れるときの設計.

BT の tick は毎 tick 状態を聞きに行く方式、async は終わったら知らせてくる方式. 境界は「開始する・終わったか聞く・キャンセルする」に落とす.

### 層の分け方

- `Kodama` の `AsyncActionBase`（`ActionNode` の派生）が、世代番号・キャンセル・例外の投げ直しを持つ
- その上に、タスクの開始と完了の確認だけを実装する薄い基底クラスを置く. 両方入っていても紛れないよう名前を分ける

| 基底クラス | アセンブリ | `RunAsync` の戻り値 |
| --- | --- | --- |
| `AwaitableActionNode` | `Kodama` | `Awaitable<Status>` |
| `UniTaskActionNode` | `Kodama.UniTask` | `UniTask<Status>` |

```csharp
[KodamaNode("PlayCutscene")]
public sealed partial class PlayCutscene : UniTaskActionNode
{
    [Port] In<string> clip;
    [KodamaInject] CutscenePlayer player;

    protected override async UniTask<Status> RunAsync(CancellationToken cancellation)
    {
        await player.Play(clip.Value, cancellation);
        return Status.Success;
    }
}
```

| フック | 動作 |
| --- | --- |
| `OnStart` | `RunAsync` を開始 |
| `OnTick` | 終わっていなければ Running、終わっていればその Status |
| `OnHalt` | キャンセルを要求（完了は待たない） |

### 規則

| 項目 | 規則 | 理由 |
| --- | --- | --- |
| 継続の実行場所 | 継続ではツリーに触らない. 完了は次の tick で拾う | 実行順を決定的に. 代わりに最大1フレーム遅れる |
| `Out` への書き込み | 結果は `RunAsync` の戻り値で返し、tick の中で書く. 継続からの `Out.Set` は禁止 | tick の外で値が変わると条件の評価順が崩れる |
| halt と古いタスク | halt はキャンセルを投げるだけ. 巻き戻り中に同じノードが再び開始したら、世代番号で古い完了を無視 | halt は同期で、片付けを await できない |
| 例外 | 例外で終わったタスクは tick で投げ直す（`Tick()` の外へ）. halt による `OperationCanceledException` は捨てる | C++ 版と同じく、例外は握りつぶさない |
| GC | UniTask・Awaitable とも状態機械をプールするので、ウォームアップ後はほぼゼロ. `CancellationTokenSource` はキャンセルしたときだけ作り直す（.NET Standard 2.1 に `TryReset` がない） | 毎 tick の経路では確保しない. 開始ごとはゼロにならない |

### ツリー自体を await

インゲームのフロー用に、ゲーム側の async コードからツリーを流して待てるようにする.

```csharp
var status = await tutorial.RunAsync(cancellation);          // Awaitable<Status>. 毎フレーム tick し、終わった Status を返す
var status = await tutorial.RunUniTaskAsync(cancellation);   // Kodama.UniTask
```

### async にしないもの

- イベント待ち: `WaitUntil` は毎フレームのポーリングで確保も増える. 組み込みの `<WaitSignal name="door_opened"/>` と `tree.Signal("door_opened")` を使う
- ScriptFunction: 式は同期のみ

## セーブ／ロード

ライブラリは実行状態の保存・復元を持たない. 使う側が `Blackboard.Get` / `Set` で必要な値を読み書きして保存する.

- 実行位置（strand）・各ノードの内部状態は保存しない. ロード後はツリーを根からやり直す
- フローの進み具合は Blackboard のキー（`<Variable name="tutorial_step">` など）に持たせ、終わった段階は `If` で飛ばすように書く
- 実行位置まで保存しない理由: 全ノードに保存・復元を持たせると実装と tick の両方が重くなり、async で書いた Action は保存できず、アップデートで XML が変わると保存した実行位置が新しいツリーと合わなくなるため

## Unity 連携

### KodamaTreeAsset

`Assets/` に置いた `.kodama.xml` を Importer が読み込んで作る ScriptableObject. Unity から見た XML ファイルで、インスペクターで参照でき、Player ビルドに含まれる.

| 中身 | 用途 |
| --- | --- |
| XML のテキストとファイルパス | Template の構築. エラーの `file:line:column` |
| 定義するツリーの id の一覧 | id からアセットを引く・重複の検査 |
| SubTree をたどって届く、ほかの定義ファイルのパスとテキスト | Importer が読み込み時に集める. `Build` に渡すのは入口のアセットだけでよく、利用者が依存するファイルを並べる必要はない |

呼び先を `KodamaTreeAsset` への参照で持つ方式は採らない. Importer は順番の決まっていない 1 ファイルずつの処理で、まだ読み込んでいないアセットや、互いに呼び合うファイルのアセットを参照できないため. 呼び先のファイルが変わるか、id を定義するファイルが変わると、呼ぶ側も読み込み直す（`DependsOnSourceAsset`・`DependsOnCustomDependency`）.

ツリーの id はプロジェクト全体で一意. `<SubTree id="Chase"/>` は、どのファイルで定義された `Chase` でも id だけで呼べる. 重複は読み込み後の検査でエラーにする. C++ 版の「渡したファイルの集まりの中で id は一意」に対応し、集まりがプロジェクト全体になる.

### 定義ファイルの読み込み

- 判定は拡張子のみ. `.kodama.xml` で終わるファイルだけが `KodamaTreeAsset` になり、普通の `.xml` は Unity 標準の TextAsset のまま
- 複合拡張子 `kodama.xml` 専用の `ScriptedImporter` を既定にする. 末尾が `.xml` なので、外部エディタでは XML として色付け・整形が効く
- `.xml` は「既定ではないが選べる拡張子」として登録. 普通の `.xml` を定義ファイルとして使う場合のみ、インスペクターの Importer の選択で手動で切り替える

```csharp
[ScriptedImporter(1, new[] { "kodama.xml" }, new[] { "xml" })]
public sealed class KodamaTreeImporter : ScriptedImporter { ... }
```

- XML の構文と中身を検査し、エラーは `file:line:column` 付きで Console へ. 登録済みノードのポートはスキーマ（静的）から読むので、ユーザーのクラスを作らずに検査できる
- 検査は、読み込みがすべて終わった後（`AssetPostprocessor.OnPostprocessAllAssets`）に行う. Importer は 1 ファイルずつ呼ばれ、順番も決まっていないので、SubTree で呼ぶ先のファイルが揃っていない
- Player ビルドの前（`IPreprocessBuildWithReport`）にも同じ検査をすべてのファイルに行い、誤りがあればビルドを止める. 使っていない定義ファイルの誤りでも止める（文字列の id で `Build` するので、使うかどうかは分からない）
- 検査はファイルごとに、SubTree で呼ぶ先のファイルと合わせて行う. 1 つの誤りがほかのファイルの誤りを隠さない. 変わったファイルと、それを呼ぶファイルだけを検査する
- ノードの C# を変えたら、すべての定義ファイルを検査し直す. ドメインのリロードの後にも `OnPostprocessAllAssets` が呼ばれるので（`didDomainReload`）、そこで行う
- `IPreprocessBuildWithReport` で全定義ファイルを検査し、エラーがあれば Player のビルドを失敗させる
- `KodamaRunner`: 入口のアセットとツリーの id を指定. Template はキャッシュから取り、自分の `InjectTable` と `Blackboard` で `Instantiate`
    - ツリーは `Start` で作る. コードから `InjectTable`・`Blackboard` に足すのは、それより前（ほかのコンポーネントの `Awake` など）
    - 無効にすると実行中のノードを止め、有効に戻すと最初から始める. Blackboard の値は残る
    - 終わったツリーは止まったまま. 繰り返すなら定義ファイルで `Repeat` を使うか、`Tree.Reset()` を呼ぶ
- `KodamaTickGroup`: 多数の個体を1つの `Update` から tick. `Add(tree)`・`Remove(tree)` で出し入れする. 将来は1フレームに tick する数の上限（時間分割）も
    - tick は足した順. tick 中に外したものはそのフレームから動かず、tick 中に足したものは次のフレームから動く
    - 1つのツリーの例外は `Debug.LogException` に出し、残りのツリーは続ける
    - `KodamaRunner` とは併用しない. Runner は自分の `Update` で tick するので、グループで動かす個体は `Instantiate` で作る
- 時刻: ツリーが自分で読み、`Context` に入れる. C++ 版と同じく、tick 中に `Context.Now` が初めて読まれたときだけ1回読み、以降はその tick の間キャッシュ. 時刻を使うノード（`Delay`・`Timeout`・`Sleep` など）がないツリーは時計を読まない
- 読む時計は `Time.timeAsDouble`（既定. timeScale の影響あり）か `Time.unscaledTimeAsDouble`. `Instantiate` の `ignoreTimeScale`（`KodamaRunner` ではインスペクターの Ignore Time Scale）で個体ごとに選ぶ. 一時停止は timeScale か tick を止めることで表す
- Edit Mode のテストでは `Time` が進まないので、時間の経過が要るテストは Play Mode でフレームを進めて書く. `Time.captureDeltaTime` で 1 フレームに進む時刻を固定する（`Tests/Runtime`. `TestTree` とテスト用のノードもここに置き、Edit Mode のテストから参照する）
- ホットリロード（保留）: Play 中に定義ファイルを読み直したら Template を作り直し、それを使う Runner が同じ Blackboard で `Instantiate` し直す. Editor のみ. 壊れた定義ファイルなら前のツリーのまま

### 開発フロー

```mermaid
flowchart LR
  edit["外部エディタで<br/>*.kodama.xml を編集・保存"] --> refresh["Unity に戻ると<br/>変更を検知して読み込み直す"]
  refresh --> check{"検査"}
  check -- "誤り" --> console["Console に file:line:column"]
  check -- "OK" --> observe["Play して挙動を確認"]
  observe --> edit
```

- XML のみの変更: Play 中に変えると、その後の `Build` から新しい内容になる. 実行中のツリーは変わらない. Unity は既定でウィンドウにフォーカスが戻ったときに変更を検知
- 実行中のツリーの差し替え（保留）: Blackboard（位置・HP・目標など）は引き継ぐ. 実行位置は根からやり直し、実行中だった Action には `OnHalt`. 構造が変わったツリーの「同じ位置」は一般には決められないため. 保存のたびに長い `Sequence` が最初からになるのは不便なので、自動で差し替えるか、手動にするかは決めていない
- ノードの C# の変更: Unity の再コンパイル（Play 中なら停止）. ポートのスキーマが変わったら、それを使う定義ファイルを自動で検査し直し、XML 側の不一致を Play 前に Console に出す

### 編集と観察の支援

- XSD の書き出し: 登録されているノードとポートから XML スキーマを生成し、Rider・VS Code で要素名・属性名の補完と検査を効かせる. XML を手で書く前提なので優先度は高い
  - メニューの `Tools > Kodama > Export XML Schema` で、プロジェクト直下に `kodama.xsd` を書き出す. ファイルがあれば、C# を変えるたびに自動で更新する
  - 定義ファイルからは `<Kodama xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:noNamespaceSchemaLocation="../../kodama.xsd">` で参照する（場所は定義ファイルからの相対パス）. C++ 版はこの 2 つの属性をエラーにするので、C++ と共有するファイルには書かず、エディターの設定で対応付ける
  - 正しい定義ファイルを誤りにしないことを優先し、スキーマで表せない規則は緩くする. 数の書式・式・`SubTree` の引数・別名の属性の書き忘れは、保存時の検査で見つける
- 実行中のツリーの表示: [グラフのウィンドウ](#play-中の表示)で、選んだ個体の Running・Success・Failure を色で示す. 対象は Hierarchy で選んだ GameObject の `KodamaRunner`・`KodamaTickGroup` のツリー. 右クリックの `Open in Text Editor` で XML の位置を開く. 最適化で変わったノードと XML の位置の対応が必要なため、各実行時ノードに元の位置を保持させる（Editor・Development Build のみ）
  - 表示するのは最適化後のツリー. 各ノードは最後の結果と、入った順の番号を記録する. 親より前に入った子は、親の前回の実行のものなので Idle として見せる

### ツリーの編集

`.kodama.xml` をノードグラフで編集するウィンドウ（`Tools/Kodama/Graph Editor`）. 見た目と操作は Unity Behavior・Groot2 に近づける. 正は XML のままで、専用のアセットは作らない. 手で書いた XML も開け、保存した XML を手で直してもよい.

#### 土台

`UnityEditor.Experimental.GraphView` を使う.

| 候補 | 使わない・使う理由 |
| --- | --- |
| GraphView | 使う. 6000.0 で使え、ズーム・範囲選択・線・ノードの検索がそろっている. experimental なので、触るのは描画のクラスだけにし、XML の編集とは分ける |
| Graph Toolkit | 使わない. 6000.2 以上が必要 |
| 自作 | 使わない. Unity Behavior は自前で持っているが、ズーム・選択・線まで作ることになる |

#### 表示

- 上から下へ流れるグラフ. 子の実行順は左から右
- ノードの位置は保存せず、毎回自動で並べる. XML に座標を書くと git の差分が増え、C++ 版と共有しにくくなるため. 横にドラッグすると、兄弟の中の順番が変わる
- Decorator も Control や葉と同じ1つのノードとして、線でつなぐ
- 左にノードの一覧（組み込み・登録済み・`SubTree` で呼べるツリー）、中央にグラフ、右に `Variable` の一覧
- 属性の入力欄はノードの上に置く. 選ばなくても値が見え、その場で打ち込めるようにするため
- 1つのファイルを開き、上のタブで中の `Tree` を切り替える. `SubTree` はダブルクリックで呼び先を開く. 別のファイルでもよい
- `Variable` はノードにせず、右のパネルに一覧で出す
- 未登録のノード（C# のコンパイルエラー中など）も、消さずに要素名と属性のまま出す

#### 編集

- ノードは、一覧からドラッグするか、線を空いた場所に引いて検索して足す. 貼り付け・複製・削除は部分木ごと
- 線は、つなぎ替えも切り離しもできる. 子を1つしか持てないノードにつなぐと、前の子は切り離される. 入力側から空いた場所に引くと、親を間に足す
- 根の上に足したノードにつなぐと、そのノードが新しい根になる. 右クリックの `Set as Root` でも変えられる
- `[Port]` の入力は「値」と「キー」を切り替える. 値は、`bool` と `enum` は選ぶ欄、それ以外は文字の欄. 型として読めなければ赤くする. キーは同じツリーで使っている名前から選ぶか、新しく書く. 省略しているポートには既定値を薄く出し、XML には書かない
- 式とスクリプト（`if`・`code`）は文字のまま編集する
- 打ち込みは Enter か、欄を離れたときに確定する. `Undo` はその単位で戻る. 省略できる属性を空にすると、XML から消える
- `Switch` は、子への線の上に `case_N` の値を出す. その場で書き換えられる. 最後の子は `default` で、並べ替えても最後のまま. 子を並べ替えると `case_N` も入れ替え、`Switch3` のように数の付いた名前は case の数に合わせて直す
- `SubTree` の引数は `+` で足す. 候補は、呼び先のツリーのキーから出す
- つながっていないノードは XML に書けないので、ウィンドウの中だけに持つ. 残っている間は保存できない

#### 保存

- `Ctrl+S` で保存する. 編集のたびには保存しない. そのたびに再インポートと検査が走り、作りかけのツリーも書き出されるため
- 変えた要素と属性のところだけ、テキストを書き換える. ほかの場所の空白・改行・属性の順番・引用符・コメントは変えない. 保存で差分が増えないようにするため
- 足した要素は、前後の要素のインデントに合わせる
- コメントは表示せず、ファイルに残すだけ. 要素のすぐ前のコメントはその要素のものとみなし、移動・複製・削除を一緒にする. 残すと、別のノードの説明に見えてしまうため
  - 行の終わりのコメントは、同じ行の前の要素のもの
  - 空行で離れたコメントは、どの要素のものともみなさず、その場に残す
- 編集中の状態はテキスト（と、つながっていないノードの断片）で持ち、`Undo` はそれを丸ごと戻す. ドメインのリロードをまたいでも消えない
- 外でファイルが変わったら、未保存の編集がなければ読み直す. あれば、どちらを残すかを聞く
- 構文エラーのファイルは開かず、エラーの位置だけを出す

`XmlParser` はコメントと空白を読み飛ばし、構築にも使うので変えない. 編集用に、要素と属性のテキスト上の範囲を持つ読み取りを Editor 側に作る.

#### 誤りの表示

- Analyzer は最初の誤りで止まるので、1度に1つしか分からない. 1つのノードだけで分かる誤り（必須のポートが空・子の数・リテラルが読めない）は、ウィンドウがすべてのノードを調べて出す
- 残り（キーの型の食い違い・式の誤りなど）は、保存前のテキストを Analyzer に渡して調べ、位置からノードを引いて出す
- 誤りのあるノードと欄は赤くし、カーソルを載せると理由を出す. Analyzer の誤りは下にも出し、押すとそのノードへ移る. 同じファイルの別のツリーや、呼ぶ側・呼び先のファイルの誤りも出す
- 誤りがあっても保存はできる（つながっていないノードを除く）

#### Play 中の表示

- 選んだ個体のツリーの Running・Success・Failure を、同じグラフに色で出す. Play 中も編集できるが、実行中のツリーは変わらない
- 実行時のツリーは SubTree を展開したものなので、同じツリーを何度も呼ぶと、同じ位置のノードがいくつもできる. どの `SubTree` から開いたかを覚え、その呼び出しの状態を出す. 直接開いたときは、呼び出しを選ぶ
- そのため、実行時のノードに、元の位置に加えて `SubTree` の呼び出しの列を持たせる（Editor・Development Build のみ）
- 最適化で消えたノードには状態がないので、色を付けずに薄く出す. `SubTree` も展開されて消えるが、呼び先のいちばん上のノードの状態を出す
- ツリーを作ったあとに属性を編集しても、ノードの並びが同じなら色を出す. 並びを変えると対応が分からなくなるので、出さない
- 定義ファイルのアセットではなく、文字列から作ったツリー（`KodamaSource`）は、開くファイルがないので見られない

## IL2CPP と GC

| 制約 | 対応 |
| --- | --- |
| リフレクションで使う型はストリッピングで消える | ノードの生成はファクトリーのデリゲート、ポートと `[KodamaInject]` は生成コード. `link.xml` 不要に |
| `MakeGenericType` などで実行時に作るジェネリック型は AOT で用意されない | `Slot<T>` の生成はポートのスキーマ（`PortSchema.In<T>`）のジェネリックなメソッドに任せる. `<Variable>` の型は `long`・`double`・`bool`・`string` に固定 |
| ジェネリックな virtual メソッドは遅い | 毎 tick の経路に置かない |
| JIT がない（`Expression.Compile` はインタプリタ） | スクリプトは型の決まった式の木（`sealed` な派生クラス）にコンパイル. C++ と同じ方式 |
| null チェック・境界チェックが生成される | `Strand` だけ `Il2CppSetOption` で無効化を指定. ほかのクラスにも付けて計測したが速くならず、ユーザーのノードの間違いが例外でなくクラッシュになるため |
| `System.Xml` は重い | 使わない. XML パーサは C++ 版から移植 |

tick 中はボックス化・クロージャ・構造体でない列挙子の `foreach`・LINQ・文字列結合を使わない. テストで `Assert.That(() => tree.Tick(), Is.Not.AllocatingGCMemory())`（Unity Test Framework の制約）を確認.

## テスト

テストは Unity Test Framework で書く. Source Generator のみ Roslyn 上の単体テスト（`dotnet test`）.

テストは仕様（定義ファイルの意味論・公開 API の振る舞い・エラーの報告）から書く. 実装をなぞるだけのテスト（型の値をそのまま確かめるだけのものなど）は書かない. たとえばエラーの位置の形式は、`KodamaBuildException` 単体ではなく、XML パーサや Analyzer が誤りを報告するテストで確かめる.

| 種類 | 実行場所 | 内容 |
| --- | --- | --- |
| 実行系・ビルダーの単体テスト | Edit Mode | C++ の `test/` を移植 |
| 適合テスト | C++（ctest）と Edit Mode | 同じ XML から同じイベント列が出ること |
| ファジング | Edit Mode | 最適化なし・ありでイベント列が一致すること |
| GC | Edit Mode | tick の確保が 0（`Is.Not.AllocatingGCMemory()`） |
| async（保留） | Play Mode | halt・再開始・例外・GC. UniTask 版は UniTask を入れたテスト用プロジェクトで |
| Unity の結合テスト | Edit Mode・Play Mode | Importer・Runner・`[KodamaInject]` |
| IL2CPP | Player ビルド | ストリッピング High で全組み込みノードと生成コードが動くこと |
| Source Generator | `dotnet test` | 生成コードと診断 |

- リポジトリにテスト用の Unity プロジェクト（`Sandbox/`）を置き、パッケージを `file:` で参照して `testables` に登録
- CI は GameCI. Unity のライセンスを GitHub の Secret に登録する

## 配布

UPM の git URL（`https://github.com/doguto/kodama-cs.git?path=Packages/com.doguto.kodama`）. Source Generator の DLL はビルドしてパッケージに含める. ソースを変えたら `tools/generator.py` で作り直し、CI で最新か検査する.
