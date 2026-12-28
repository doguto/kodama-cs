# kodama-cs

[English](README.md) | 日本語

**Unity 向け 行動決定木 ライブラリ**

[kodama](https://github.com/doguto/kodama)（C++）の C# / Unity 版.

![Tick latency on a delivery robot tree](bench/results/tick_latency.svg)

配達ロボットのツリーの tick 時間（p50、IL2CPP）で、Unity Behavior の **約25倍**、NPBehave の約16倍の速さ.

詳細: [bench/README_ja.md](bench/README_ja.md)

## コンセプト

- 実行中の葉から再開し、深さによらず一定の tick 時間
- tick 中の GC の確保ゼロ（Mono・IL2CPP）
- 解析と最適化はツリーの種類ごとに1回. 結果は全個体で共有
- 定義ファイル（XML）の誤りを、読み込み時とビルド前に位置付きで検出
- リフレクションを使わず、ポートの接続と登録は Source Generator が生成

## 要件

- Unity 6000.0 以降

## Install

Package Manager の `Install package from git URL...` に次の URL を入れる.

```
https://github.com/doguto/kodama-cs.git?path=/Packages/com.doguto.kodama
```

asmdef を使うアセンブリでは、参照に `Kodama` を足す.

## 使い方

### ノード

`partial` クラスに `[KodamaNode]` を付けると、定義ファイルから使える. `[Port]` は定義ファイルとつなぐ値、`[KodamaInject]` は個体ごとに渡すオブジェクト.

```csharp
using Kodama;
using UnityEngine;
using UnityEngine.AI;

// 式の中で呼ぶ条件. 副作用を持たせない
[KodamaNode("CanSee")]
public sealed partial class CanSee : ScriptFunction
{
    [Port] In<Transform> target;
    [Port] In<float> range;
    [KodamaInject] Transform self;

    public override bool Evaluate() => Vector3.Distance(self.position, target.Value.position) < range.Value;
}

[KodamaNode("MoveTo")]
public sealed partial class MoveTo : ActionNode
{
    [Port] In<Vector3> goal;
    [Port] In<float> speed = 3.5f;  // 省略したら 3.5
    [KodamaInject] NavMeshAgent agent;

    // 入ったときに1回
    protected override void OnStart()
    {
        agent.speed = speed.Value;
        agent.SetDestination(goal.Value);
    }

    protected override Status OnTick()
        => agent.pathPending || agent.remainingDistance > agent.stoppingDistance ? Status.Running : Status.Success;

    // Running の間に中断されたとき
    protected override void OnHalt()
    {
        if (agent.isOnNavMesh) agent.ResetPath();
    }
}

[KodamaNode("Chase")]
public sealed partial class Chase : ActionNode
{
    [Port] In<Transform> target;
    [KodamaInject] NavMeshAgent agent;

    protected override Status OnTick()
    {
        agent.SetDestination(target.Value.position);
        return Status.Running;
    }

    protected override void OnHalt()
    {
        if (agent.isOnNavMesh) agent.ResetPath();
    }
}

// すぐ終わる葉. Running にならないので、1 tick の中で他の葉と続けて実行される
[KodamaNode("PickPatrolPoint")]
public sealed partial class PickPatrolPoint : SyncActionNode
{
    [Port] Out<Vector3> goal;
    [KodamaInject] Transform self;

    public override NodeResult Tick()
    {
        var offset = Random.insideUnitCircle * 10;
        goal.Set(self.position + new Vector3(offset.x, 0, offset.y));
        return NodeResult.Success;
    }
}
```

`ActionNode` は 1 tick に1つだけ進む. 子を持つノードは `DecoratorNode`・`ControlNode` を継承して作る（[例](https://doguto.github.io/kodama-cs/ja/reference/custom-nodes#decoratornode-・-controlnode)）.

### ツリー定義ファイル

`Assets/` に `Enemy.kodama.xml` を置く. 誤りがあれば `file:line:column` 付きで Console に出て、Player のビルドも止まる.

```xml
<Kodama>
  <Tree id="Enemy">
    <KeepRunningUntilFailure>
      <ForceSuccess>
        <Fallback>
          <While if="CanSee(target: player, range: 15.0)">
            <Chase target="{player}"/>
          </While>
          <While if="!CanSee(target: player, range: 15.0)">
            <SubTree id="Patrol" speed="2.0"/>
          </While>
        </Fallback>
      </ForceSuccess>
    </KeepRunningUntilFailure>
  </Tree>

  <Tree id="Patrol">
    <Sequence>
      <PickPatrolPoint goal="{goal}"/>
      <Timeout milliseconds="8000">
        <MoveTo goal="{goal}" speed="{speed}"/>
      </Timeout>
      <Sleep milliseconds="1000"/>
    </Sequence>
  </Tree>
</Kodama>
```

`SubTree` は別のファイルのツリーも呼べる. ツリーの id はプロジェクト全体で一意.

### 実行

GameObject に `KodamaRunner` を付け、`Asset` に定義ファイル、`Tree Id` に `Enemy` を指定する. ツリーは `Start` で作られ、毎フレーム tick される.

```csharp
using Kodama;
using UnityEngine;
using UnityEngine.AI;

public sealed class Enemy : MonoBehaviour
{
    [SerializeField] KodamaRunner runner;
    [SerializeField] Transform player;

    // ツリーは Runner の Start で作られるので、Awake で渡す
    void Awake()
    {
        runner.InjectTable.Add(GetComponent<NavMeshAgent>()).Add(transform);
        runner.Blackboard.Set("player", player);
    }
}
```

多数の個体は、`KodamaTickGroup` で1つの `Update` からまとめて tick する.

```csharp
using Kodama;
using UnityEngine;
using UnityEngine.AI;

public sealed class EnemySpawner : MonoBehaviour
{
    [SerializeField] KodamaTreeAsset asset;
    [SerializeField] KodamaTickGroup group;
    [SerializeField] NavMeshAgent prefab;
    [SerializeField] Transform player;
    TreeTemplate template;

    // 定義ファイルの検査と最適化は、ここですべて終わる. 2回目からは同じものが返る
    void Awake() => template = KodamaBuilder.Build(asset, "Enemy");

    public Kodama.Tree Spawn(Vector3 position)
    {
        var agent = Instantiate(prefab, position, Quaternion.identity);
        var blackboard = new Blackboard();
        blackboard.Set("player", player);
        var tree = template.Instantiate(blackboard, new InjectTable().Add(agent).Add(agent.transform));
        group.Add(tree);
        return tree;
    }

    // GameObject を破棄する前に呼ぶ
    public void Despawn(Kodama.Tree tree)
    {
        group.Remove(tree);
        tree.Halt();
    }
}
```

### スクリプト

条件と代入を小さな式言語で書ける.

```xml
<Kodama>
  <Tree id="Combat">
    <!-- 外部から書くなど、型を推論できない変数を宣言する -->
    <Variable name="ammo" type="int"/>
    <Variable name="stunned" type="bool"/>

    <Sequence>
      <Script code="shots := 0"/>
      <While if="!stunned &amp;&amp; shots &lt; 3">
        <If if="ammo &gt; 0" else="Failure">
          <Script code="ammo -= 1; shots += 1"/>
        </If>
      </While>
    </Sequence>
  </Tree>
</Kodama>
```

スクリプトだけで使う `int` は、C# からは `long` で読み書きする（`blackboard.Set("ammo", 10L)`）.

### Editor

- `Tools > Kodama > Graph Editor`: `.kodama.xml` をノードグラフで編集. Play 中は、選んだ GameObject のツリーの状態を色で表示
- `Tools > Kodama > Export XML Schema`: 外部エディタで補完と検査を効かせる `kodama.xsd` を書き出す

## ベンチマーク

`bench/` に Unity Behavior・NPBehave・Fluid Behavior Tree・Bonsai・Active Logic との比較ベンチが存在

```bash
python bench/libraries.py
bench/bench.sh
```

## 開発

```
Packages/com.doguto.kodama/   UPM パッケージ
Sandbox/                      テスト用の Unity プロジェクト（パッケージを file: で参照）
bench/                        比較ベンチ
src/Kodama.SourceGenerator/   Source Generator
test/                         Source Generator のテスト
docs/                         ドキュメントのサイト（VitePress）
tools/                        生成物の検査・IL2CPP での確認
```

- Unity のテスト: `Sandbox/` を Unity 6000.0 で開き、Test Runner で実行
- Source Generator のテスト: `dotnet test kodama-cs.sln`
- Source Generator（`src/`）を変えたら `python tools/generator.py` で DLL を作り直し、一緒にコミットする
- Unity を開かずにパッケージへファイルを足したら `python tools/meta.py` で .meta を作る
- ドキュメントの確認: `docs/` で `npm install && npm run dev`
- IL2CPP での確認: `python tools/player.py <Unity.exe のパス>`（Windows）

CI は Source Generator のテストと、DLL・.meta の検査を行う. Unity のテストは、Secret に `UNITY_LICENSE`（`.ulf` の中身）・`UNITY_EMAIL`・`UNITY_PASSWORD` があるときだけ [GameCI](https://game.ci/docs/github/activation) で実行する.

## ドキュメント

- [チュートリアル](https://doguto.github.io/kodama-cs/ja/tutorial/installation)
- [リファレンス](https://doguto.github.io/kodama-cs/ja/reference/execution)
- [設計と内部構造](docs/design_ja.md)

## ライセンス

[MIT](LICENSE)
