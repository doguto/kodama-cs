namespace Kodama
{
    public readonly struct Location
    {
        // 定義ファイルの名前. ファイルを読まずに作った位置では null
        public readonly string File;
        public readonly int Line;
        public readonly int Column;

        public Location(string file, int line, int column)
        {
            File = file;
            Line = line;
            Column = column;
        }

        public override string ToString()
        {
            var position = Line + ":" + Column;
            return File == null ? position : File + ":" + position;
        }
    }
}
