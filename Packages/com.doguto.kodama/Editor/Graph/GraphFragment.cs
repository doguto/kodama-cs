using UnityEngine;

namespace Kodama.Editor
{
    // 編集中の DraftFragment. Document の根が、部分木の根
    internal sealed class GraphFragment
    {
        public XmlTextDocument Document;
        public Vector2 Position;

        public GraphFragment(string text, Vector2 position)
        {
            Document = XmlTextDocument.Parse(text, "");
            Position = position;
        }
    }
}
