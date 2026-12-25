using System;
using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace Kodama.Editor
{
    // 足すノードを検索して選ぶ、GraphView の検索ウィンドウの中身
    internal sealed class NodeSearchProvider : ScriptableObject, ISearchWindowProvider
    {
        List<NodeTemplate> templates;
        Action<NodeTemplate> onSelected;

        public static void Open(Vector2 screenPosition, List<NodeTemplate> templates, Action<NodeTemplate> onSelected)
        {
            var provider = CreateInstance<NodeSearchProvider>();
            provider.hideFlags = HideFlags.HideAndDontSave;
            provider.templates = templates;
            provider.onSelected = onSelected;
            SearchWindow.Open(new SearchWindowContext(screenPosition), provider);
        }

        public List<SearchTreeEntry> CreateSearchTree(SearchWindowContext context)
        {
            var entries = new List<SearchTreeEntry> { new SearchTreeGroupEntry(new GUIContent("Node")) };
            for (var i = 0; i < templates.Count; i++)
            {
                if (i == 0 || templates[i].Kind != templates[i - 1].Kind) entries.Add(new SearchTreeGroupEntry(new GUIContent(templates[i].Kind.ToString()), 1));
                entries.Add(new SearchTreeEntry(new GUIContent(templates[i].Name)) { level = 2, userData = templates[i] });
            }
            return entries;
        }

        public bool OnSelectEntry(SearchTreeEntry entry, SearchWindowContext context)
        {
            onSelected((NodeTemplate)entry.userData);
            return true;
        }
    }
}
