using System.Collections.Generic;

namespace Kodama.Editor
{
    // プロジェクトの定義ファイルを 1 つずつ、SubTree で呼ぶ先のファイルと合わせて Analyzer で検査する.
    // Analyzer は最初の誤りで止まるので、全部をまとめて渡すと、1 つの誤りがほかのファイルの誤りを隠してしまう
    internal static class TreeFileChecker
    {
        // texts はパスとテキスト. changedPaths のファイルと、それを呼ぶファイルだけを検査する. null ならすべて
        public static List<KodamaBuildException> Check(SortedDictionary<string, string> texts, HashSet<string> changedPaths)
        {
            var documents = new List<XmlElement>();
            foreach (var pair in texts)
            {
                try
                {
                    documents.Add(XmlParser.Parse(pair.Value, pair.Key));
                }
                catch (KodamaBuildException)
                {
                    // 構文の誤りは KodamaTreeImporter が出している
                }
            }

            var documentsByTreeId = new Dictionary<string, XmlElement>();
            foreach (var document in documents)
            {
                foreach (var element in document.Children)
                {
                    var id = element.GetAttributeValue("id");
                    if (element.Name == "Tree" && id != null) documentsByTreeId.TryAdd(id, document);
                }
            }

            var errors = new List<KodamaBuildException>();
            var messages = new HashSet<string>();
            foreach (var document in documents)
            {
                var group = new List<XmlElement> { document };
                for (var i = 0; i < group.Count; i++)
                {
                    AddReferencedDocuments(group[i], documentsByTreeId, group);
                }
                if (changedPaths != null && !group.Exists(member => changedPaths.Contains(member.Location.File))) continue;

                try
                {
                    new Analyzer(true).Check(group);
                }
                catch (KodamaBuildException exception)
                {
                    // 呼び先の誤りは、呼ぶファイルの数だけ見つかる
                    if (messages.Add(exception.Message)) errors.Add(exception);
                }
            }
            return errors;
        }

        // SubTree で呼ぶツリーのファイルを加える. 自分のツリーと同じ id を先に定義したファイルも加え、重複を Analyzer に見つけさせる
        static void AddReferencedDocuments(XmlElement element, Dictionary<string, XmlElement> documentsByTreeId, List<XmlElement> group)
        {
            if (element.Name == "Tree" || element.Name == "SubTree")
            {
                var id = element.GetAttributeValue("id");
                if (id != null && documentsByTreeId.TryGetValue(id, out var document) && !group.Contains(document)) group.Add(document);
            }
            foreach (var child in element.Children)
            {
                AddReferencedDocuments(child, documentsByTreeId, group);
            }
        }
    }
}
