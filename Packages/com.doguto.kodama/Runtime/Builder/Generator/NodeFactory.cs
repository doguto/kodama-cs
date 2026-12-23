namespace Kodama
{
    // 個体のノードを 1 つ作る. nodes はその個体の全ノードの配列で、中身はあとから埋まる
    internal delegate Node NodeFactory(Node[] nodes, int maxDepth);
}
