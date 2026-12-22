namespace Kodama
{
    // ツリーが使うキー. SubTree の呼び出し側には、呼び出し先のシグネチャになる
    internal readonly struct IrKey
    {
        // 決まらなければ null（検査ツールで、未登録の種別のポートにだけつながるキー）
        public readonly SlotType Type;

        // ポートで C# の型まで決まった. false ならスクリプトの型だけが決まっていて、Type はその値の型（long・double・bool・string）
        public readonly bool Exact;

        // ツリーが書き込む. SubTree の引数にリテラルを渡せない
        public readonly bool Written;

        // 型を決めた最初のポート. ポートで決まらなければ、<Variable> かスクリプトで最初に使った位置
        public readonly Location Location;

        public IrKey(SlotType type, bool exact, bool written, Location location)
        {
            Type = type;
            Exact = exact;
            Written = written;
            Location = location;
        }

        // エラーに書く型の名前. スクリプトの型だけなら int・float・bool・string
        public string TypeName => Exact ? Type.ValueType.ToString() : ScriptTypeChecker.GetName(TreeAnalyzer.GetScriptType(Type));
    }
}
