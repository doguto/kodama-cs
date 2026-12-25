using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.ShortcutManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kodama.Editor
{
    // 定義ファイルをノードグラフで編集する. Play 中は、選んだ個体の状態も見せる
    internal sealed class KodamaGraphWindow : EditorWindow
    {
        const int ReloadMilliseconds = 500;
        const float PanelWidth = 190;

        // 打ち込みのたびに全部を調べないよう、止まってから調べる
        const int CheckMilliseconds = 200;
        const int RunningMilliseconds = 50;
        const string AssetMenu = "Assets/Open in Kodama Graph";

        [Serializable]
        struct Place
        {
            public KodamaTreeAsset Asset;
            public string TreeId;

            // Play 中に見せる、SubTree の呼び出しの列. RunningTree.GetCall の形
            public string Call;
        }

        // 開いているツリー. コンパイルをまたいで残す
        [SerializeField] Place current;

        // SubTree で移る前の場所. 末尾が直前
        [SerializeField] List<Place> history = new List<Place>();

        // 開いたファイルの下書き. ほかのファイルへ移っても、保存していない編集を残す
        [SerializeField] List<TreeDraft> drafts = new List<TreeDraft>();

        ToolbarButton backButton;
        ToolbarButton saveButton;
        RunningTreePicker runningPicker;
        ToolbarButton callButton;

        // 見せているツリーの、前順のノードの状態. 実行中のツリーに無ければ null
        List<IReadOnlyList<RunningNode>> runningNodes;
        List<string> runningCalls = new List<string>();
        ObjectField assetField;
        ScrollView tabs;
        HelpBox error;

        // 下に出す、Analyzer の誤り. 押すとその場所を開く
        Button problemButton;
        KodamaBuildException problem;
        IVisualElementScheduledItem check;
        TreeGraphView graph;
        NodePalette palette;
        VariablePanel variables;

        // 下書きを読んだもの. 構文エラーなら null
        XmlTextDocument document;
        List<GraphFragment> fragments = new List<GraphFragment>();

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

        [Shortcut("Kodama Graph/Save", typeof(KodamaGraphWindow), KeyCode.S, ShortcutModifiers.Action)]
        static void Save(ShortcutArguments arguments) => ((KodamaGraphWindow)arguments.context).SaveCurrent();

        void OnEnable()
        {
            saveChangesMessage = "The graph has unsaved changes.";
            Undo.undoRedoPerformed += OnUndoRedo;
        }

        void OnDisable() => Undo.undoRedoPerformed -= OnUndoRedo;

        void OnDestroy()
        {
            foreach (var draft in drafts)
            {
                DestroyImmediate(draft);
            }
        }

        void CreateGUI()
        {
            var toolbar = new Toolbar();
            backButton = new ToolbarButton(GoBack) { text = "◀" };
            assetField = new ObjectField { objectType = typeof(KodamaTreeAsset), allowSceneObjects = false };
            assetField.style.minWidth = 200;
            assetField.RegisterValueChangedCallback(change => MoveTo((KodamaTreeAsset)change.newValue, null));
            saveButton = new ToolbarButton(SaveCurrent) { text = "Save" };
            tabs = new ScrollView(ScrollViewMode.Horizontal)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
            };
            tabs.style.flexGrow = 1;
            tabs.style.flexShrink = 1;
            toolbar.Add(backButton);
            toolbar.Add(assetField);
            toolbar.Add(saveButton);
            runningPicker = new RunningTreePicker();
            runningPicker.Changed += OpenRunningTree;
            callButton = new ToolbarButton(OpenCalls);
            toolbar.Add(runningPicker);
            toolbar.Add(callButton);
            toolbar.Add(tabs);
            rootVisualElement.Add(toolbar);

            error = new HelpBox("", HelpBoxMessageType.Error);
            rootVisualElement.Add(error);

            graph = new TreeGraphView();
            graph.style.flexGrow = 1;
            graph.SubTreeOpened += OpenSubTree;
            graph.TextOpened += OpenText;
            graph.Edited += Edit;
            graph.GetTemplates = GetTemplates;
            graph.GetTreeKeys = GetTreeKeys;

            palette = new NodePalette();
            variables = new VariablePanel();
            variables.Edited += Edit;
            var right = new TwoPaneSplitView(1, PanelWidth, TwoPaneSplitViewOrientation.Horizontal);
            right.Add(graph);
            right.Add(variables);
            var left = new TwoPaneSplitView(0, PanelWidth, TwoPaneSplitViewOrientation.Horizontal);
            left.styleSheets.Add(graph.styleSheets[graph.styleSheets.count - 1]);
            left.Add(palette);
            left.Add(right);
            rootVisualElement.Add(left);

            problemButton = new Button(RevealProblem);
            problemButton.AddToClassList("kodama-problem");
            problemButton.styleSheets.Add(left.styleSheets[0]);
            rootVisualElement.Add(problemButton);
            check = rootVisualElement.schedule.Execute(Check);
            check.Pause();

            Load(true);
            rootVisualElement.schedule.Execute(ReloadIfChanged).Every(ReloadMilliseconds);
            rootVisualElement.schedule.Execute(RefreshRunning).Every(RunningMilliseconds);
        }

        // treeId が null なら最初のツリー. 今の場所は戻る先に残す
        void MoveTo(KodamaTreeAsset asset, string treeId, string call = "")
        {
            if (asset == current.Asset && (treeId == null || treeId == current.TreeId) && call == current.Call) return;
            if (current.Asset != null) history.Add(current);
            current = new Place { Asset = asset, TreeId = treeId, Call = call };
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

        void OpenSubTree(string id, int index)
        {
            var call = runningNodes == null || index < 0 ? "" : runningPicker.Current.GetCallInto(AssetDatabase.GetAssetPath(current.Asset), FindTree(current.TreeId), index, current.Call);
            if (FindTree(id) != null)
            {
                MoveTo(current.Asset, id, call);
                return;
            }

            var path = TreeFileIndex.FindPath(id);
            if (path != null) MoveTo(AssetDatabase.LoadAssetAtPath<KodamaTreeAsset>(path), id, call);
        }

        void OpenText(int position)
        {
            var location = document.GetLocation(position, null);
            AssetDatabase.OpenAsset(current.Asset, location.Line, location.Column);
        }

        // 選んだ個体の入口のツリーを開く
        void OpenRunningTree()
        {
            var running = runningPicker.Current;
            var asset = running?.EntryPath == null ? null : AssetDatabase.LoadAssetAtPath<KodamaTreeAsset>(running.EntryPath);
            if (asset != null) MoveTo(asset, running.EntryTreeId);
            MatchRunning();
        }

        void RefreshRunning()
        {
            runningPicker.Refresh();
            graph.ShowStatuses(runningNodes);
        }

        // 見せているツリーを、実行中のツリーに対応させる
        void MatchRunning()
        {
            var tree = FindTree(current.TreeId);
            var running = tree == null ? null : runningPicker.Current;
            var path = AssetDatabase.GetAssetPath(current.Asset);
            runningCalls = running == null ? new List<string>() : running.GetCalls(path, current.TreeId);

            // SubTree からではなく直接開いたときは、最初の呼び出しにする
            if (runningCalls.Count != 0 && !runningCalls.Contains(current.Call ?? "")) current.Call = runningCalls[0];
            runningNodes = runningCalls.Count == 0 ? null : running.Match(path, tree, current.Call ?? "");
            callButton.style.display = runningCalls.Count > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            callButton.text = GetCallName(current.Call);
        }

        void OpenCalls()
        {
            var menu = new GenericMenu();
            foreach (var call in runningCalls)
            {
                menu.AddItem(new GUIContent(GetCallName(call)), call == current.Call, () =>
                {
                    current.Call = call;
                    MatchRunning();
                });
            }
            menu.DropDown(callButton.worldBound);
        }

        // 外側の呼び出しから "File.kodama.xml:行:列 > ..." と並べる. '/' は GenericMenu の区切りなので、フォルダーは出さない
        static string GetCallName(string call) => string.Join(" > ", (call ?? "").Split('\n').Reverse().Select(location => location.Substring(location.LastIndexOf('/') + 1)));

        void Edit(string name, Action<GraphEdit> action)
        {
            var edit = new GraphEdit(document, FindTree(current.TreeId), fragments);
            action(edit);

            var draft = GetDraft(current.Asset);
            var draftFragments = draft.Fragments.FindAll(fragment => fragment.TreeId != current.TreeId);
            draftFragments.AddRange(edit.Fragments.Select(fragment => new DraftFragment { TreeId = current.TreeId, Text = fragment.Document.Text, Position = fragment.Position }));
            draft.Edit(edit.Document.Text, draftFragments, name);
            Load(false);
        }

        List<NodeTemplate> GetTemplates() => NodeTemplate.GetAll(TreeFileIndex.GetTreeIds().Union(GetTrees().Select(GetId)).Where(id => id != "").OrderBy(id => id, StringComparer.Ordinal));

        IEnumerable<string> GetTreeKeys(string id)
        {
            var tree = FindTree(id);
            var path = tree == null && id != null ? TreeFileIndex.FindPath(id) : null;
            if (path != null) tree = XmlTextDocument.Parse(AssetDatabase.LoadAssetAtPath<KodamaTreeAsset>(path).Text, path).Root.Children.Find(item => GetId(item) == id);
            return tree == null ? Array.Empty<string>() : (IEnumerable<string>)TreeKeys.Collect(tree);
        }

        void OnProjectChange() => palette?.Show(GetTemplates());

        void OnUndoRedo() => Load(false);

        void SaveCurrent()
        {
            // 打ち込んでいる途中の欄を確定させる
            (rootVisualElement.focusController?.focusedElement as VisualElement)?.Blur();
            if (current.Asset != null) Save(GetDraft(current.Asset));
            Load(false);
        }

        // 閉じるときの確認で保存を選んだとき
        public override void SaveChanges()
        {
            foreach (var draft in drafts)
            {
                if (draft.Asset != null) Save(draft);
            }
            if (!drafts.Exists(IsUnsaved)) base.SaveChanges();
        }

        void Save(TreeDraft draft)
        {
            if (!draft.IsDirty) return;
            if (draft.Fragments.Count != 0)
            {
                ShowUnconnected(draft);
                return;
            }
            var path = AssetDatabase.GetAssetPath(draft.Asset);
            if (draft.IsFileChanged() && !EditorUtility.DisplayDialog("Kodama Graph", $"{path} was changed outside this window.", "Overwrite", "Cancel")) return;
            draft.Save();
        }

        // つながっていないノードは XML に書けないので、つなぐか消してもらう
        void ShowUnconnected(TreeDraft draft)
        {
            var treeId = draft.Fragments[0].TreeId;
            if (current.Asset != draft.Asset || current.TreeId != treeId)
            {
                MoveTo(draft.Asset, treeId);
            }
            else
            {
                graph.SelectAndFrame(fragments[0].Document.Root);
            }
            ShowNotification(new GUIContent("Unconnected nodes"));
        }

        static bool IsUnsaved(TreeDraft draft) => draft.Asset != null && draft.IsDirty;

        TreeDraft GetDraft(KodamaTreeAsset asset)
        {
            var draft = drafts.Find(item => item.Asset == asset);
            if (draft != null) return draft;
            draft = TreeDraft.Create(asset);
            drafts.Add(draft);
            return draft;
        }

        // ファイルが外で変わったら読み直す
        void ReloadIfChanged()
        {
            var isReloaded = false;
            foreach (var draft in drafts)
            {
                if (draft.Asset == null || draft.Asset.Text == draft.SavedText) continue;

                var keepsEdits = draft.IsDirty && draft.Asset.Text != draft.Text
                    && !EditorUtility.DisplayDialog("Kodama Graph", $"{AssetDatabase.GetAssetPath(draft.Asset)} was changed outside this window.", "Reload", "Keep My Edits");
                if (keepsEdits) draft.SavedText = draft.Asset.Text;
                else draft.Reload();
                isReloaded = true;
            }
            if (isReloaded) Load(false);
        }

        void Load(bool frames)
        {
            // CreateGUI の前に Open から呼ばれることがある
            if (graph == null) return;

            assetField.SetValueWithoutNotify(current.Asset);
            backButton.SetEnabled(history.Count != 0);
            error.style.display = DisplayStyle.None;
            document = null;
            var draft = current.Asset == null ? null : GetDraft(current.Asset);
            saveButton.SetEnabled(draft != null && draft.IsDirty);
            hasUnsavedChanges = drafts.Exists(IsUnsaved);
            if (draft != null)
            {
                try
                {
                    document = XmlTextDocument.Parse(draft.Text, current.Asset.Path);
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
            graph.IsReadOnly = current.Asset != null && !CanEdit(AssetDatabase.GetAssetPath(current.Asset));
            fragments = new List<GraphFragment>();
            if (tree != null)
            {
                foreach (var fragment in draft.Fragments)
                {
                    if (fragment.TreeId == current.TreeId) fragments.Add(new GraphFragment(fragment.Text, fragment.Position));
                }
            }
            graph.Show(document, tree, fragments, frames);
            variables.Show(tree, graph.IsReadOnly);
            if (frames) palette.Show(GetTemplates());

            MatchRunning();
            ShowProblem(null);
            check.ExecuteLater(CheckMilliseconds);
        }

        // 保存する前のテキストを Analyzer で調べる. つながっていない部分木は含まない
        void Check()
        {
            if (document == null) return;
            var texts = TreeFileChecker.GetProjectTexts();
            foreach (var draft in drafts)
            {
                if (draft.Asset != null) texts[AssetDatabase.GetAssetPath(draft.Asset)] = draft.Text;
            }

            // 呼ぶ側と呼び先の誤りも見つかるので、このファイルのものを先に出す
            var path = AssetDatabase.GetAssetPath(current.Asset);
            var errors = TreeFileChecker.Check(texts, new HashSet<string> { path });
            ShowProblem(errors.Find(item => item.Location?.File == path) ?? errors.FirstOrDefault());
        }

        void ShowProblem(KodamaBuildException newProblem)
        {
            problem = newProblem;
            problemButton.text = problem?.Message;
            problemButton.style.display = problem == null ? DisplayStyle.None : DisplayStyle.Flex;

            XmlTextElement element = null;
            XmlTextAttribute attribute = null;
            if (problem?.Location is Location location && location.File == AssetDatabase.GetAssetPath(current.Asset)) element = document.Find(location, out attribute);
            graph.ShowError(element, attribute?.Name, problem?.Message.Substring(problem.Location.ToString().Length + 2));
        }

        void RevealProblem()
        {
            if (!(problem?.Location is Location location)) return;
            var asset = AssetDatabase.LoadAssetAtPath<KodamaTreeAsset>(location.File);
            if (asset == null) return;

            if (asset != current.Asset) MoveTo(asset, null);
            if (document == null) return;
            var element = document.Find(location, out _);
            var tree = element;
            while (tree != null && tree.Name != "Tree") tree = tree.Parent;
            if (tree == null) return;
            MoveTo(asset, GetId(tree));
            graph.SelectAndFrame(document.Find(location, out _));
        }

        // Package Manager が入れたパッケージの中身は、変えても元に戻される
        static bool CanEdit(string path)
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(path);
            return package == null || package.source == PackageSource.Embedded || package.source == PackageSource.Local;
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
