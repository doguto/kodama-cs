using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kodama.Editor
{
    // Play 中に、Hierarchy で選んだ GameObject が動かしているツリーから 1 つを選ぶ
    internal sealed class RunningTreePicker : ToolbarButton
    {
        // 前から runners のツリー、KodamaTickGroup のツリー
        readonly List<Tree> trees = new List<Tree>();
        readonly List<KodamaRunner> runners = new List<KodamaRunner>();
        GameObject target;

        // 無ければ null
        public RunningTree Current { get; private set; }

        public event Action Changed;

        public RunningTreePicker()
        {
            clicked += OpenMenu;
            style.display = DisplayStyle.None;
        }

        public void Refresh()
        {
            CollectTrees();
            if (Current == null ? trees.Count != 0 : !trees.Contains(Current.Tree)) Pick(trees.Count == 0 ? null : trees[0]);

            style.display = Current == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (Current == null) return;
            text = GetName(trees.IndexOf(Current.Tree));
            Current.Refresh();
        }

        // ツリーを持たないものを選んでも、いまの表示を続ける
        void CollectTrees()
        {
            trees.Clear();
            if (!EditorApplication.isPlaying) return;
            var selected = Selection.activeGameObject;
            if (selected != null && selected != target && HasTree(selected)) target = selected;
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

        void OpenMenu()
        {
            var menu = new GenericMenu();
            for (var i = 0; i < trees.Count; i++)
            {
                var tree = trees[i];
                menu.AddItem(new GUIContent(GetName(i)), tree == Current?.Tree, () => Pick(tree));
            }
            menu.DropDown(worldBound);
        }

        static bool HasTree(GameObject gameObject)
            => gameObject.TryGetComponent<KodamaRunner>(out _) || gameObject.TryGetComponent<KodamaTickGroup>(out _);

        void Pick(Tree tree)
        {
            if (tree == Current?.Tree) return;
            Current = tree == null ? null : new RunningTree(tree, RunningTree.GetAssetText);
            Changed?.Invoke();
        }
    }
}
