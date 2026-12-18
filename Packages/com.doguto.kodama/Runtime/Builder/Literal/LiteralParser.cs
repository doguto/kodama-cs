namespace Kodama
{
    // 定義ファイルに書いたリテラルの読み方. 組み込みにない型は、継承して LiteralParserRegistry に登録する
    public abstract class LiteralParser<T>
    {
        public abstract bool TryParse(string text, out T value);
    }
}
