using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kodama.Editor
{
    // 定義ファイルをノードグラフで見せる. いまは読み取り専用
    internal sealed class KodamaGraphWindow : EditorWindow
    {
        const int ReloadMilliseconds = 500;
        const string AssetMenu = "Assets/Open in Kodama Graph";

        [Serializable]
        struct Place
        {
            public KodamaTreeAsset Asset;
            public string TreeId;
        }

        // 開いているツリー. コンパイルをまたいで残す
        [SerializeField] Place current;

        // SubTree で移る前の場所. 末尾が直前
        [SerializeField] List<Place> history = new List<Place>();

        ToolbarButton backButton;
        ObjectField assetField;
        ScrollView tabs;
        HelpBox error;
        TreeGraphView graph;
        XmlTextDocument document;

        // 読み込んだテキスト. 変わったら読み直す
        string shownText;

        [MenuItem("Tools/Kodama/Graph Editor")]
        static void Open()
        {
            var window = GetWindow<KodamaGraphWindow>("Kodama Graph");
            if (Selection.activeObject is KodamaTreeAsset asset) window.MoveTo(asset, null);
        }

        [MenuItem(AssetMenu)]
        static void OpenSelected() => Open();

        [MenuItem(AssetMenu, true)]
        static bool CanOpenSelected() => Selection.activeObject is KodamaTreeAsset;

        void CreateGUI()
        {
            var toolbar = new Toolbar();
            backButton = new ToolbarButton(GoBack) { text = "◀" };
            assetField = new ObjectField { objectType = typeof(KodamaTreeAsset), allowSceneObjects = false };
            assetField.style.minWidth = 200;
            assetField.RegisterValueChangedCallback(change => MoveTo((KodamaTreeAsset)change.newValue, null));
            tabs = new ScrollView(ScrollViewMode.Horizontal)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
            };
            tabs.style.flexGrow = 1;
            tabs.style.flexShrink = 1;
            toolbar.Add(backButton);
            toolbar.Add(assetField);
            toolbar.Add(tabs);
            rootVisualElement.Add(toolbar);

            error = new HelpBox("", HelpBoxMessageType.Error);
            rootVisualElement.Add(error);

            graph = new TreeGraphView();
            graph.style.flexGrow = 1;
            graph.SubTreeOpened += OpenSubTree;
            rootVisualElement.Add(graph);

            Load(true);
            rootVisualElement.schedule.Execute(ReloadIfChanged).Every(ReloadMilliseconds);
        }

        // treeId が null なら最初のツリー. 今の場所は戻る先に残す
        void MoveTo(KodamaTreeAsset asset, string treeId)
        {
            if (asset == current.Asset && (treeId == null || treeId == current.TreeId)) return;
            if (current.Asset != null) history.Add(current);
            current = new Place { Asset = asset, TreeId = treeId };
            Load(true);
        }

        void GoBack()
        {
            // 消えたファイルは飛ばす
            while (history.Count != 0)
            {
                var place = history[history.Count - 1];
                history.RemoveAt(history.Count - 1);
                if (place.Asset == null) continue;
                current = place;
                break;
            }
            Load(true);
        }

        void OpenSubTree(string id)
        {
            if (FindTree(id) != null)
            {
                MoveTo(current.Asset, id);
                return;
            }

            var path = TreeFileIndex.FindPath(id);
            if (path != null) MoveTo(AssetDatabase.LoadAssetAtPath<KodamaTreeAsset>(path), id);
        }

        void ReloadIfChanged()
        {
            var text = current.Asset == null ? null : current.Asset.Text;
            if (text != shownText) Load(false);
        }

        void Load(bool frames)
        {
            // CreateGUI の前に Open から呼ばれることがある
            if (graph == null) return;

            assetField.SetValueWithoutNotify(current.Asset);
            backButton.SetEnabled(history.Count != 0);
            error.style.display = DisplayStyle.None;
            document = null;
            shownText = current.Asset == null ? null : current.Asset.Text;
            if (shownText != null)
            {
                try
                {
                    document = XmlTextDocument.Parse(shownText, current.Asset.Path);
                }
                catch (KodamaBuildException exception)
                {
                    error.text = exception.Message;
                    error.style.display = DisplayStyle.Flex;
                }
            }

            var trees = GetTrees();
            var tree = FindTree(current.TreeId) ?? (trees.Count == 0 ? null : trees[0]);

            // 構文エラーの間は、直ったときに同じツリーへ戻れるよう残しておく
            if (tree != null) current.TreeId = GetId(tree);

            tabs.Clear();
            foreach (var item in trees)
            {
                var id = GetId(item);
                var tab = new ToolbarToggle { text = id };
                tab.SetValueWithoutNotify(item == tree);
                tab.RegisterValueChangedCallback(_ => SelectTab(tab, id));
                tabs.Add(tab);
            }
            graph.Show(tree, frames);
        }

        void SelectTab(ToolbarToggle tab, string id)
        {
            if (id == current.TreeId) tab.SetValueWithoutNotify(true);
            else MoveTo(current.Asset, id);
        }

        List<XmlTextElement> GetTrees()
            => document == null ? new List<XmlTextElement>() : document.Root.Children.FindAll(element => element.Name == "Tree");

        // 無ければ null
        XmlTextElement FindTree(string id) => GetTrees().Find(tree => GetId(tree) == id);

        static string GetId(XmlTextElement tree) => tree.GetAttribute("id")?.Value ?? "";
    }
}
