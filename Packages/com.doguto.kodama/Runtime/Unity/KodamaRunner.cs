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

        // Start でツリーを作るまでに、ほかのコンポーネントの Awake などから足す
        public readonly InjectTable InjectTable = new InjectTable();
        public readonly Blackboard Blackboard = new Blackboard();

        // Start の前は null. Editor で Play 中に定義ファイルを変えると、新しいツリーに替わる
        public Tree Tree { get; private set; }

        void Start() => Tree = KodamaBuilder.Build(Asset, TreeId).Instantiate(Blackboard, InjectTable, IgnoreTimeScale);

        void Update() => Tree?.Tick();

        // 無効の間は動かないので、実行中のノードを止める. 有効に戻すと最初から始める. Blackboard の値は残る
        void OnDisable() => Tree?.Halt();

        void OnEnable() => Tree?.Reset();

#if UNITY_EDITOR
        // Play 中に定義ファイルが変わったときに呼ばれる. 同じ Blackboard で作り直し、最初から始める. 作れなければ例外になり、前のツリーのまま
        internal void Reload()
        {
            var previous = Tree;
            Start();
            previous.Halt();
        }
#endif
    }
}
