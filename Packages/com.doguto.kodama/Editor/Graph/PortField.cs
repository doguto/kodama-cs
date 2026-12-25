using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kodama.Editor
{
    // ノードの上の、属性 1 つの入力欄. 値を書く欄と、キーを書く欄を切り替える
    internal sealed class PortField : VisualElement
    {
        public readonly GraphPort Port;

        readonly Action<string> onChanged;
        readonly Func<IEnumerable<string>> getKeys;
        readonly TextField valueField;
        readonly DropdownField choiceField;
        readonly VisualElement keyRow;
        readonly TextField keyField;
        readonly Button modeButton;
        bool isKeyMode;

        // 値だけを見て分かる誤りと、ツリー全体を調べて分かった誤り. 無ければ null
        string valueError;
        string treeError;

        // XML に書いてある値. 無ければ null
        public string Text { get; private set; }

        // onChanged は、XML に書く値で呼ぶ. null なら属性を消す
        public PortField(GraphPort port, string text, Action<string> onChanged, Func<IEnumerable<string>> getKeys)
        {
            Port = port;
            this.onChanged = onChanged;
            this.getKeys = getKeys;
            AddToClassList("kodama-port");

            var isScript = port.Kind == GraphPortKind.Condition || port.Kind == GraphPortKind.Statements;
            if (isScript)
            {
                AddToClassList("kodama-script");
            }
            else
            {
                var name = new Label(port.Name);
                name.AddToClassList("kodama-port-name");
                Add(name);
            }

            if (port.Kind == GraphPortKind.Choice)
            {
                choiceField = new DropdownField(new List<string>(port.Choices), -1);
                choiceField.AddToClassList("kodama-port-input");
                choiceField.RegisterValueChangedCallback(change => Commit(change.newValue));
                Add(choiceField);
            }
            else
            {
                valueField = new TextField { isDelayed = true, multiline = isScript };
                valueField.AddToClassList("kodama-port-input");
                valueField.textEdition.placeholder = port.Default;

                // 複数行の欄にするのは折り返すため. 改行は入れず、Enter で確定する
                if (isScript) valueField.RegisterCallback<KeyDownEvent>(OnScriptKeyDown, TrickleDown.TrickleDown);
                valueField.RegisterValueChangedCallback(change => Commit(change.newValue));
                Add(valueField);
            }

            if (port.CanBeKey)
            {
                keyRow = new VisualElement();
                keyRow.AddToClassList("kodama-port-input");
                keyRow.AddToClassList("kodama-key");
                keyField = new TextField { isDelayed = true };
                keyField.RegisterValueChangedCallback(change => CommitKey(change.newValue));
                keyRow.Add(keyField);
                keyRow.Add(new Button(OpenKeys) { text = "▾", focusable = false });
                Add(keyRow);
            }
            if (port.CanBeKey && port.CanBeLiteral)
            {
                modeButton = new Button(ToggleMode) { text = "{}", focusable = false, tooltip = "Blackboard key" };
                modeButton.AddToClassList("kodama-mode");
                Add(modeButton);
            }

            this.AddManipulator(new ContextualMenuManipulator(menu =>
            {
                if (!Port.IsRequired && Text != null) menu.menu.AppendAction($"Clear {Port.Name}", _ => Commit(""));
            }));

            IsolateKeys(this);

            Show(text);
        }

        // 打ち込んだ文字や Ctrl+C を、グラフの操作にしない. Ctrl+S などのショートカットは通す
        public static void IsolateKeys(VisualElement field)
        {
            field.RegisterCallback<KeyDownEvent>(key =>
            {
                if (!key.actionKey) key.StopPropagation();
            });
            field.RegisterCallback<ValidateCommandEvent>(StopEditCommand);
            field.RegisterCallback<ExecuteCommandEvent>(StopEditCommand);
        }

        static void StopEditCommand<T>(CommandEventBase<T> command) where T : CommandEventBase<T>, new()
        {
            if (command.commandName != "UndoRedoPerformed") command.StopPropagation();
        }

        // 打ち込んでいる途中の欄を消さないよう、XML の値が変わったときだけ欄を書き換える
        public void SetText(string text)
        {
            if (text != Text) Show(text);
        }

        void Show(string text)
        {
            Text = text;
            isKeyMode = !Port.CanBeLiteral || (Port.CanBeKey && text != null && KeyNotation.IsKey(text));
            keyField?.SetValueWithoutNotify(isKeyMode && text != null && KeyNotation.IsKey(text) ? KeyNotation.GetKeyName(text) : "");

            var value = isKeyMode ? "" : text ?? "";
            valueField?.SetValueWithoutNotify(value);
            if (choiceField != null)
            {
                // SUCCESS や 1 など、候補にない書き方もそのまま見せる
                choiceField.choices = new List<string>(Port.Choices);
                if (value != "" && !choiceField.choices.Contains(value)) choiceField.choices.Add(value);
                choiceField.SetValueWithoutNotify(value == "" ? Port.Default : value);
                choiceField.EnableInClassList("kodama-default", value == "");
            }
            ShowMode();

            valueError = text == null ? (Port.IsRequired ? $"'{Port.Name}' is required" : null) : Port.GetError(text);
            ShowError();
        }

        public void SetTreeError(string error)
        {
            treeError = error;
            ShowError();
        }

        void ShowError()
        {
            var error = valueError ?? treeError;
            EnableInClassList("kodama-invalid", error != null);
            tooltip = error ?? "";
        }

        void ShowMode()
        {
            var valueElement = (VisualElement)valueField ?? choiceField;
            valueElement.style.display = isKeyMode ? DisplayStyle.None : DisplayStyle.Flex;
            if (keyRow != null) keyRow.style.display = isKeyMode ? DisplayStyle.Flex : DisplayStyle.None;
            modeButton?.EnableInClassList("kodama-mode-key", isKeyMode);
        }

        // 切り替えただけでは XML を変えない. 値かキーを書いたときに変える
        void ToggleMode()
        {
            isKeyMode = !isKeyMode;
            ShowMode();
            if (isKeyMode) keyField.Focus();
            else valueField?.Focus();
        }

        void OnScriptKeyDown(KeyDownEvent key)
        {
            var isEnter = key.keyCode == KeyCode.Return || key.keyCode == KeyCode.KeypadEnter;
            if (!isEnter && key.character != '\n') return;
            key.StopImmediatePropagation();
            if (isEnter) valueField.Blur();
        }

        void OpenKeys()
        {
            var menu = new GenericMenu();
            foreach (var key in getKeys())
            {
                menu.AddItem(new GUIContent(key), Text == "{" + key + "}", () => CommitKey(key));
            }
            menu.DropDown(keyRow.worldBound);
        }

        void CommitKey(string name)
        {
            if (KeyNotation.IsKey(name)) name = KeyNotation.GetKeyName(name);
            Commit(name == "" ? "" : "{" + name + "}");
        }

        // 省略できるものを空にしたら、属性ごと消して既定値に戻す
        void Commit(string text)
        {
            if (text == "" && !Port.IsRequired) text = null;
            if (text == Text) return;
            Show(text);
            onChanged(text);
        }
    }
}
