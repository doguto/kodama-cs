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
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Caller = null;
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 展開した <SubTree> の中のノードなら、呼び出した場所. グラフが、同じ場所のノードを呼び出しごとに見分ける
        internal readonly SubTreeCall Caller;

        Location(Location location, SubTreeCall caller)
        {
            this = location;
            Caller = caller;
        }
#endif

        // 呼び出しの列のいちばん外側に subTree を足す. Release では何もしない
        internal Location CalledFrom(Location subTree)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return new Location(this, new SubTreeCall(Caller == null ? subTree : Caller.Location.CalledFrom(subTree)));
#else
            return this;
#endif
        }

        public override string ToString()
        {
            var position = Line + ":" + Column;
            return File == null ? position : File + ":" + position;
        }
    }
}
