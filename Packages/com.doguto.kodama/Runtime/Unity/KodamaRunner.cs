using UnityEngine;

namespace Kodama
{
    // ツリーを 1 つ作り、毎フレーム tick する. 終わったツリーは、もう一度有効にするか Tree.Reset() を呼ぶまで動かない
    public sealed class KodamaRunner : MonoBehaviour
    {
        [SerializeField] internal KodamaTreeAsset Asset;

        // 入口のツリーの id
        [SerializeField] internal string TreeId;

        // Start でツリーを作るまでに、ほかのコンポーネントの Awake などから足す
        public readonly InjectTable InjectTable = new InjectTable();
        public readonly Blackboard Blackboard = new Blackboard();

        // Start の前は null
        public Tree Tree { get; private set; }

        void Start() => Tree = KodamaBuilder.Build(Asset, TreeId).Instantiate(Blackboard, InjectTable);

        void Update() => Tree?.Tick();

        // 無効の間は動かないので、実行中のノードを止める. 有効に戻すと最初から始める. Blackboard の値は残る
        void OnDisable() => Tree?.Halt();

        void OnEnable() => Tree?.Reset();
    }
}
