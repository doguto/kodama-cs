using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Kodama.Editor
{
    // 右に出す、ツリーの <Variable> の一覧
    internal sealed class VariablePanel : VisualElement
    {
        readonly Button addButton;
        readonly ScrollView list = new ScrollView();
        readonly List<PortField> fields = new List<PortField>();
        List<XmlTextElement> variables = new List<XmlTextElement>();
        bool isReadOnly;

        public event Action<string, Action<GraphEdit>> Edited;

        public VariablePanel()
        {
            AddToClassList("kodama-panel");
            var header = new VisualElement();
            header.AddToClassList("kodama-panel-header");
            header.Add(new Label("Variables"));
            addButton = new Button(() => Edited?.Invoke("Add Variable", edit => edit.AddVariable())) { text = "+" };
            header.Add(addButton);
            Add(header);
            list.style.flexGrow = 1;
            Add(list);
        }

        // tree が null なら空にする
        public void Show(XmlTextElement tree, bool newIsReadOnly)
        {
            var old = variables;
            variables = tree == null ? new List<XmlTextElement>() : tree.Children.FindAll(element => element.Name == "Variable");
            addButton.SetEnabled(tree != null && !newIsReadOnly);

            // 入力中の欄を残すため、変わったのが値だけなら作り直さない
            var isSameShape = isReadOnly == newIsReadOnly && old.Count == variables.Count;
            for (var i = 0; isSameShape && i < old.Count; i++)
            {
                isSameShape = GetType(old[i]) == GetType(variables[i]);
            }
            isReadOnly = newIsReadOnly;
            if (!isSameShape) Rebuild();
            else
            {
                foreach (var field in fields)
                {
                    field.SetText(variables[(int)field.userData].GetAttribute(field.Port.Name)?.Value);
                }
            }
        }

        void Rebuild()
        {
            list.Clear();
            fields.Clear();
            for (var i = 0; i < variables.Count; i++)
            {
                var index = i;
                var row = new VisualElement();
                row.AddToClassList("kodama-variable");
                foreach (var port in GraphPorts.GetForVariable(GetType(variables[i])))
                {
                    var field = new PortField(
                        port,
                        variables[i].GetAttribute(port.Name)?.Value,
                        value => Edited?.Invoke($"Edit Variable {port.Name}", edit => edit.SetAttribute(variables[index], port.Name, value)),
                        Array.Empty<string>) { userData = i };
                    fields.Add(field);
                    row.Add(field);
                }

                // 名前の行の右端
                row[0].Add(new Button(() => Edited?.Invoke("Delete Variable", edit => edit.RemoveVariable(variables[index]))) { text = "−" });
                row.SetEnabled(!isReadOnly);
                list.Add(row);
            }
        }

        static string GetType(XmlTextElement variable) => variable.GetAttribute("type")?.Value;
    }
}
