using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kodama.Editor
{
    // 左に出す、足せるノードの一覧. グラフへドラッグして足す
    internal sealed class NodePalette : VisualElement
    {
        // DragAndDrop で NodeTemplate を渡す名前
        public const string DragKey = "KodamaNodeTemplate";

        const float DragDistance = 4;

        readonly ToolbarSearchField search = new ToolbarSearchField();
        readonly ScrollView list = new ScrollView();
        List<NodeTemplate> templates = new List<NodeTemplate>();

        public NodePalette()
        {
            AddToClassList("kodama-panel");
            search.RegisterValueChangedCallback(_ => Refresh());
            list.style.flexGrow = 1;
            Add(search);
            Add(list);
        }

        public void Show(List<NodeTemplate> newTemplates)
        {
            templates = newTemplates;
            Refresh();
        }

        void Refresh()
        {
            list.Clear();
            Foldout group = null;
            foreach (var template in templates)
            {
                if (template.Name.IndexOf(search.value, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (group == null || group.text != template.Kind.ToString())
                {
                    group = new Foldout { text = template.Kind.ToString() };
                    list.Add(group);
                }
                group.Add(CreateItem(template));
            }
        }

        static VisualElement CreateItem(NodeTemplate template)
        {
            var item = new Label(template.Name);
            item.AddToClassList("kodama-palette-item");
            item.AddToClassList("kodama-" + template.Kind.ToString().ToLowerInvariant());

            var isPressed = false;
            var start = Vector3.zero;
            item.RegisterCallback<PointerDownEvent>(pointer =>
            {
                isPressed = pointer.button == 0;
                start = pointer.position;
            });
            item.RegisterCallback<PointerUpEvent>(_ => isPressed = false);
            item.RegisterCallback<PointerLeaveEvent>(_ => isPressed = false);
            item.RegisterCallback<PointerMoveEvent>(pointer =>
            {
                if (!isPressed || (pointer.position - start).magnitude < DragDistance) return;
                isPressed = false;
                DragAndDrop.PrepareStartDrag();
                DragAndDrop.SetGenericData(DragKey, template);
                DragAndDrop.StartDrag(template.Name);
            });
            return item;
        }
    }
}
