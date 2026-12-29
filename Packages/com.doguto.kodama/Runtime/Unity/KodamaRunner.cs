using UnityEngine;

namespace Kodama
{
    // ツリーを 1 つ作り、毎フレーム tick する. 終わったツリーは、もう一度有効にするか Tree.Reset() を呼ぶまで動かない
    public sealed class KodamaRunner : MonoBehaviour
    {
        [SerializeField] internal KodamaTreeAsset Asset;

        // 入口のツリーの id
        [SerializeField] internal string TreeId;

        // Sleep や Timeout などの時間を、Time.timeScale に関係なく進める
        [SerializeField] internal bool IgnoreTimeScale;

        // ActionNode が終わった tick のうちに次の ActionNode を始める
        [SerializeField] internal bool ChainActions;

        // Start でツリーを作るまでに、ほかのコンポーネントの Awake などから足す
        public readonly InjectTable InjectTable = new InjectTable();
        public readonly Blackboard Blackboard = new Blackboard();

        // Start の前は null
        public Tree Tree { get; private set; }

        void Start() => Tree = KodamaBuilder.Build(Asset, TreeId).Instantiate(Blackboard, InjectTable, IgnoreTimeScale, ChainActions);

        void Update() => Tree?.Tick();

        // 無効の間は動かないので、実行中のノードを止める. 有効に戻すと最初から始める. Blackboard の値は残る
        void OnDisable() => Tree?.Halt();

        void OnEnable() => Tree?.Reset();
    }
}
