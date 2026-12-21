using System;
using System.Collections.Generic;

namespace Kodama
{
    public sealed class Tree
    {
        internal readonly Node[] Nodes;
        internal readonly int MaxDepth;

        static readonly Dictionary<Type, bool> overridesCheck = new Dictionary<Type, bool>();

        readonly Context context = new Context();
        readonly Strand main;

        // nodes は前順. 先頭が根
        internal Tree(Node[] nodes, int maxDepth)
        {
            Nodes = nodes;
            MaxDepth = maxDepth;
            foreach (var node in nodes)
            {
                node.NeedCheck = OverridesCheck(node.GetType());
                node.context = context;
            }

            foreach (var node in nodes) node.Attach(this);

            main = new Strand(this);
            main.Start(0);
        }

        public bool IsRunning => main.IsRunning;

        // 終わったあとは Reset するまで Idle を返す
        public Status Tick()
        {
            if (!main.IsRunning) return Status.Idle;
            context.ResetTick();
            return main.Tick();
        }

        public void Halt() => main.Halt();

        public void Reset()
        {
            main.Halt();
            main.Start(0);
        }

        static bool OverridesCheck(Type type)
        {
            if (!overridesCheck.TryGetValue(type, out var overrides))
            {
                overrides = type.GetMethod(nameof(Node.Check), Type.EmptyTypes).DeclaringType != typeof(Node);
                overridesCheck.Add(type, overrides);
            }

            return overrides;
        }
    }
}
