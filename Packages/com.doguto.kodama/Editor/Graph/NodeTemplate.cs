using System;
using System.Collections.Generic;
using System.Linq;

namespace Kodama.Editor
{
    // 新しく足せるノード
    internal sealed class NodeTemplate
    {
        static readonly string[] Controls = { "Sequence", "SequenceWithMemory", "Fallback", "Parallel", "ParallelAll", "IfElse", "Switch" };

        // RetryUntilSuccessful は Retry の別名なので出さない
        static readonly string[] Decorators = { "If", "While", "Inverter", "ForceSuccess", "ForceFailure", "KeepRunningUntilFailure", "Repeat", "Retry", "Timeout", "Delay" };

        public readonly string Name;
        public readonly GraphNodeKind Kind;

        // 足す要素
        public readonly string Text;

        NodeTemplate(string name, GraphNodeKind kind, string text)
        {
            Name = name;
            Kind = kind;
            Text = text;
        }

        public bool CanHaveChildren => Kind == GraphNodeKind.Control || Kind == GraphNodeKind.Decorator;

        // 種類ごとにまとめて、種類の中では組み込み・登録したものの順
        public static List<NodeTemplate> GetAll(IEnumerable<string> treeIds)
        {
            var templates = new List<NodeTemplate>();
            foreach (var name in Controls)
            {
                var text = name == "Switch" ? "<Switch2 variable=\"\" case_1=\"\" case_2=\"\"/>" : $"<{name}/>";
                templates.Add(new NodeTemplate(name, GraphNodeKind.Control, text));
            }
            foreach (var name in Decorators)
            {
                templates.Add(new NodeTemplate(name, GraphNodeKind.Decorator, $"<{name}/>"));
            }
            templates.Add(new NodeTemplate("Script", GraphNodeKind.Action, "<Script/>"));
            foreach (var schema in ComponentRegistry.Components.OrderBy(schema => schema.Name, StringComparer.Ordinal))
            {
                var kind = GraphNodeKinds.Get(schema.Name);
                if (schema.Category == ComponentCategory.ScriptFunction || templates.Exists(template => template.Name == schema.Name)) continue;
                templates.Add(new NodeTemplate(schema.Name, kind, $"<{schema.Name}/>"));
            }
            foreach (var id in treeIds)
            {
                var escaped = id.Replace("&", "&amp;").Replace("<", "&lt;").Replace("\"", "&quot;");
                templates.Add(new NodeTemplate(id, GraphNodeKind.SubTree, $"<SubTree id=\"{escaped}\"/>"));
            }
            return templates.OrderBy(template => template.Kind).ToList();
        }
    }
}
