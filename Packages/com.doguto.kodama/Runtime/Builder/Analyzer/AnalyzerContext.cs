using System.Collections.Generic;

namespace Kodama
{
    // ツリー 1 本を解析するあいだ、各 Analyzer が共有するもの
    internal sealed class AnalyzerContext
    {
        public readonly GlobalAnalyzerContext GlobalContext;

        // 登録されていない種別をエラーにする. false は登録内容を知らない検査ツール用
        public readonly bool Strict;

        public AnalyzerContext(GlobalAnalyzerContext globalContext)
        {
            GlobalContext = globalContext;
            Strict = globalContext.Strict;
        }

        // SubTree の id ごとの呼び出し回数. 非公開キーの接頭辞に使う
        public readonly Dictionary<string, int> Calls = new Dictionary<string, int>();

        // 埋め込んだ呼び出し先のキーと <Variable>. 名前は非公開キーに付け替えたもの
        public readonly Dictionary<string, IrKey> InlinedKeys = new Dictionary<string, IrKey>();
        public readonly List<IrVariable> InlinedVariables = new List<IrVariable>();

        public readonly Dictionary<string, IrKey> Keys = new Dictionary<string, IrKey>();

        // 型推論の材料. ScriptVariables はスクリプトが使うキーと、最初に使った位置
        public readonly List<ScriptExpression> Conditions = new List<ScriptExpression>();
        public readonly List<List<ScriptStatement>> Scripts = new List<List<ScriptStatement>>();
        public readonly Dictionary<string, Location> ScriptVariables = new Dictionary<string, Location>();

        // スクリプトが代入するキー
        public readonly HashSet<string> WrittenByScripts = new HashSet<string>();

        // ポートか SubTree の引数が使うキー. 同じキーを別の型で使えばエラー. どちらかがスクリプトの型だけなら、スクリプトの型で比べる
        public void AddKey(string name, IrKey key)
        {
            if (Keys.TryGetValue(name, out var existing) && existing.Type != null && key.Type != null)
            {
                var compatible = existing.Exact && key.Exact ? existing.Type == key.Type : TreeAnalyzer.GetScriptType(existing.Type) == TreeAnalyzer.GetScriptType(key.Type);
                if (!compatible) throw new KodamaBuildException(key.Location, $"'{name}' is {key.TypeName} here, but {existing.TypeName} in {existing.Location}");
            }

            MergeKey(Keys, name, key);
            var merged = Keys[name];
            Keys[name] = new IrKey(merged.Type, merged.Exact, existing.Written || key.Written, merged.Location);
        }

        // 同じ名前のキーがあれば、型の詳しく決まっているほうを残す. 同じなら先にあったほうを残す
        public static void MergeKey(Dictionary<string, IrKey> keys, string name, IrKey key)
        {
            if (!keys.TryGetValue(name, out var existing))
            {
                keys.Add(name, key);
                return;
            }
            if (key.Type == null) return;
            if (existing.Exact) return;
            if (existing.Type != null && !key.Exact) return;
            keys[name] = key;
        }
    }
}
