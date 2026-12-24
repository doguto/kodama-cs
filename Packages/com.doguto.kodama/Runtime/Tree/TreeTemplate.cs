using System;

namespace Kodama
{
    // ツリーの種類ごとに 1 つ. 不変で、全個体で共有する
    public sealed class TreeTemplate
    {
        // 前順. 先頭が根
        readonly NodeFactory[] factories;

        // 根から葉までの最長チェーンのノード数
        readonly int maxDepth;

        readonly SlotLayout layout;

        // <Variable> の初期値. 並びは layout と同じで、無いキーは null
        readonly Slot[] initialValues;

        internal TreeTemplate(NodeFactory[] factories, int maxDepth, SlotLayout layout, Slot[] initialValues)
        {
            this.factories = factories;
            this.maxDepth = maxDepth;
            this.layout = layout;
            this.initialValues = initialValues;
        }

        // 個体を 1 つ作る. injectTable は [KodamaInject] に渡すもの.
        // ignoreTimeScale が true なら、Sleep や Timeout などの時間は Time.timeScale に関係なく進む
        public Tree Instantiate(Blackboard blackboard, InjectTable injectTable, bool ignoreTimeScale = false)
        {
            if (blackboard == null) throw new ArgumentNullException(nameof(blackboard));
            if (injectTable == null) throw new ArgumentNullException(nameof(injectTable));

            var slots = blackboard.Allocate(layout);
            for (var i = 0; i < slots.Length; i++)
            {
                // すでに書き込まれた値は残す
                if (initialValues[i] != null && slots[i].Version == 0) slots[i].CopyValue(initialValues[i]);
            }

            var nodes = new Node[factories.Length];
            var context = new InstantiateContext(nodes, maxDepth, slots, injectTable, new Context(ignoreTimeScale));
            for (var i = 0; i < nodes.Length; i++)
            {
                nodes[i] = factories[i](context);
            }
            return new Tree(nodes, maxDepth, context.Context);
        }
    }
}
