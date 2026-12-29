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

        // While の条件が読むスロットの番号
        readonly int[] watchedSlots;

        internal TreeTemplate(NodeFactory[] factories, int maxDepth, SlotLayout layout, Slot[] initialValues, int[] watchedSlots)
        {
            this.factories = factories;
            this.maxDepth = maxDepth;
            this.layout = layout;
            this.initialValues = initialValues;
            this.watchedSlots = watchedSlots;
        }

        // 個体を 1 つ作る. injectTable は [KodamaInject] に渡すもの.
        // ignoreTimeScale が true なら、Sleep や Timeout などの時間は Time.timeScale に関係なく進む.
        // chainActions が true なら、ActionNode が終わった tick のうちに次の ActionNode を始める
        public Tree Instantiate(Blackboard blackboard, InjectTable injectTable, bool ignoreTimeScale = false, bool chainActions = false)
        {
            if (blackboard == null) throw new ArgumentNullException(nameof(blackboard));
            if (injectTable == null) throw new ArgumentNullException(nameof(injectTable));

            var slots = blackboard.Allocate(layout);
            for (var i = 0; i < slots.Length; i++)
            {
                // すでに書き込まれた値は残す
                if (initialValues[i] != null && !slots[i].IsWritten) slots[i].CopyValue(initialValues[i]);
            }

            foreach (var slot in watchedSlots)
            {
                slots[slot].Blackboard = blackboard;
            }

            // 初期値を写しても版は進まないので、同じ Blackboard を使うほかのツリーに知らせる
            blackboard.WatchedVersion++;

            var nodes = new Node[factories.Length];
            var context = new InstantiateContext(nodes, maxDepth, slots, injectTable, new Context(blackboard, ignoreTimeScale, chainActions));
            for (var i = 0; i < nodes.Length; i++)
            {
                nodes[i] = factories[i](context);
            }
            return new Tree(nodes, maxDepth, context.Context);
        }
    }
}
