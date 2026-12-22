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

        // SubTree の引数でつないだキーのうち、呼び出し先でスクリプトの型だけが決まっているもの
        public readonly List<(string Name, ScriptType Type, bool Written, Location Location)> ScriptUses = new List<(string, ScriptType, bool, Location)>();

        // ポートが使うキー. type が null なら未登録の種別のポート. 同じキーを別の型のポートが使えばエラー
        public void AddKey(string name, SlotType type, bool written, Location location)
        {
            if (!Keys.TryGetValue(name, out var key))
            {
                Keys.Add(name, new IrKey(type, type != null, written, location));
                return;
            }
            if (type != null && key.Type != null && key.Type != type) throw new KodamaBuildException(location, $"'{name}' is {type.ValueType} here, but {key.Type.ValueType} in {key.Location}");

            if (key.Type == null) Keys[name] = new IrKey(type, type != null, key.Written || written, type != null ? location : key.Location);
            else if (written) Keys[name] = new IrKey(key.Type, true, true, key.Location);
        }

        // 同じ名前のキーがあれば、型の決まっているほうを残す. どちらも決まっていれば、C# の型まで決まったほうを残す
        public static void MergeKey(Dictionary<string, IrKey> keys, string name, IrKey key)
        {
            if (!keys.TryGetValue(name, out var existing) || existing.Type == null)
            {
                keys[name] = key;
                return;
            }
            if (existing.Exact) return;
            if (!key.Exact) return;
            keys[name] = key;
        }
    }
}
