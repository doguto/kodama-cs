using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kodama.Editor
{
    // 選択中の GameObject が動かしているツリーを、ノードごとの状態の色を付けて表示する. 行のダブルクリックで定義ファイルを開く
    internal sealed class KodamaTreeWindow : EditorWindow
    {
        const int RefreshMilliseconds = 50;

        // 前から runners のツリー、KodamaTickGroup のツリー
        readonly List<Tree> trees = new List<Tree>();
        readonly List<KodamaRunner> runners = new List<KodamaRunner>();
        GameObject target;
        Tree tree;
        TreeViewItem root;
        ToolbarButton picker;
        TreeView view;

        [MenuItem("Tools/Kodama/Tree Window")]
        static void Open() => GetWindow<KodamaTreeWindow>("Kodama Tree");

        void CreateGUI()
        {
            var toolbar = new Toolbar();
            picker = new ToolbarButton(OpenPicker);
            toolbar.Add(picker);
            rootVisualElement.Add(toolbar);

            view = new TreeView
            {
                fixedItemHeight = 18,
                makeItem = CreateRow,
                bindItem = BindRow,
                viewDataKey = "tree",
            };
            view.style.flexGrow = 1;
            view.itemsChosen += OpenDefinitions;
            rootVisualElement.Add(view);

            view.schedule.Execute(Refresh).Every(RefreshMilliseconds);
            Refresh();
        }

        internal void Refresh()
        {
            CollectTrees();
            if (!trees.Contains(tree)) Show(trees.Count == 0 ? null : trees[0]);

            picker.style.display = tree == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (tree == null) return;
            picker.text = GetName(trees.IndexOf(tree));
            root.Refresh();
            view.RefreshItems();
        }

        // ツリーを持たないものを選んでも、いまの表示を続ける
        void CollectTrees()
        {
            var selected = Selection.activeGameObject;
            if (selected != null && selected != target && HasTree(selected)) target = selected;

            trees.Clear();
            if (target == null) return;
            target.GetComponents(runners);
            runners.RemoveAll(runner => runner.Tree == null);
            foreach (var runner in runners)
            {
                trees.Add(runner.Tree);
            }
            foreach (var group in target.GetComponents<KodamaTickGroup>())
            {
                foreach (var grouped in group.Trees)
                {
                    if (grouped != null) trees.Add(grouped);
                }
            }
        }

        // KodamaTickGroup のツリーには名前がないので、番号にする
        string GetName(int index) => index < runners.Count ? $"{target.name}: {runners[index].TreeId}" : $"{target.name}: {index - runners.Count}";

        void OpenPicker()
        {
            var menu = new GenericMenu();
            for (var i = 0; i < trees.Count; i++)
            {
                var shown = trees[i];
                menu.AddItem(new GUIContent(GetName(i)), shown == tree, () => Show(shown));
            }
            menu.DropDown(picker.worldBound);
        }

        static bool HasTree(GameObject gameObject)
            => gameObject.TryGetComponent<KodamaRunner>(out _) || gameObject.TryGetComponent<KodamaTickGroup>(out _);

        void Show(Tree shown)
        {
            if (shown == tree) return;
            tree = shown;
            root = shown == null ? null : TreeViewItem.Create(shown);

            var id = 0;
            var rows = new List<TreeViewItemData<TreeViewItem>>();
            if (root != null) rows.Add(CreateData(root, ref id));
            view.SetRootItems(rows);
            view.Rebuild();
            view.ExpandAll();
        }

        static TreeViewItemData<TreeViewItem> CreateData(TreeViewItem item, ref int id)
        {
            var itemId = id++;
            var children = new List<TreeViewItemData<TreeViewItem>>();
            foreach (var child in item.Children)
            {
                children.Add(CreateData(child, ref id));
            }
            return new TreeViewItemData<TreeViewItem>(itemId, item, children);
        }

        static VisualElement CreateRow()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;

            var mark = new VisualElement();
            mark.style.width = 8;
            mark.style.height = 8;
            mark.style.marginRight = 6;
            mark.style.borderTopLeftRadius = 4;
            mark.style.borderTopRightRadius = 4;
            mark.style.borderBottomLeftRadius = 4;
            mark.style.borderBottomRightRadius = 4;
            row.Add(mark);
            row.Add(new Label());
            return row;
        }

        void BindRow(VisualElement row, int index)
        {
            var item = view.GetItemDataForIndex<TreeViewItem>(index);
            row[0].style.backgroundColor = GetColor(item.Status);
            var label = (Label)row[1];
            label.text = item.Node.Name;
            label.style.opacity = item.Status == Status.Idle ? 0.5f : 1;
            row.tooltip = item.Node.Location.ToString();
        }

        static Color GetColor(Status status)
        {
            switch (status)
            {
                case Status.Running: return new Color(0.25f, 0.6f, 1);
                case Status.Success: return new Color(0.3f, 0.75f, 0.35f);
                case Status.Failure: return new Color(0.9f, 0.3f, 0.3f);
                default: return new Color(0.5f, 0.5f, 0.5f, 0.5f);
            }
        }

        static void OpenDefinitions(IEnumerable<object> items)
        {
            foreach (TreeViewItem item in items)
            {
                var location = item.Node.Location;
                var asset = AssetDatabase.LoadMainAssetAtPath(location.File);
                if (asset != null) AssetDatabase.OpenAsset(asset, location.Line, location.Column);
            }
        }
    }
}
