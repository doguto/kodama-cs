using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kodama.Editor
{
    // 線をつなぐ口. 帯の全体をつかめる
    internal sealed class PortView : Port
    {
        // listener が null なら、つなぎ替えられない
        public PortView(Direction direction, IEdgeConnectorListener listener)
            : base(Orientation.Vertical, direction, direction == Direction.Input ? Capacity.Single : Capacity.Multi, typeof(Node))
        {
            portName = "";
            foreach (var part in this.Query().ToList())
            {
                part.pickingMode = PickingMode.Ignore;
            }
            if (listener == null) return;

            pickingMode = PickingMode.Position;
            m_EdgeConnector = new EdgeConnector<Edge>(listener);
            this.AddManipulator(m_EdgeConnector);
        }

        public override bool ContainsPoint(Vector2 localPoint) => new Rect(Vector2.zero, layout.size).Contains(localPoint);
    }
}
