using System.Collections.Generic;

namespace Kodama
{
    // ツリー 1 本を解析するあいだ、各 Analyzer が共有するもの
    internal sealed class AnalyzerContext
    {
        // 登録されていない種別をエラーにする. false は登録内容を知らない検査ツール用
        public readonly bool Strict;

        public AnalyzerContext(bool strict)
        {
            Strict = strict;
        }

        public readonly Dictionary<string, IrKey> Keys = new Dictionary<string, IrKey>();

        // 型推論の材料. ScriptVariables はスクリプトが使うキーと、最初に使った位置
        public readonly List<ScriptExpression> Conditions = new List<ScriptExpression>();
        public readonly List<List<ScriptStatement>> Scripts = new List<List<ScriptStatement>>();
        public readonly Dictionary<string, Location> ScriptVariables = new Dictionary<string, Location>();

        // 同じキーを別の型のポートが使えばエラー
        public void AddKey(string name, SlotType type, Location location)
        {
            if (!Keys.TryGetValue(name, out var key))
            {
                Keys.Add(name, new IrKey(type, location));
                return;
            }
            if (key.Type != type) throw new KodamaBuildException(location, $"'{name}' is {type.ValueType} here, but {key.Type.ValueType} in {key.Location}");
        }
    }
}
