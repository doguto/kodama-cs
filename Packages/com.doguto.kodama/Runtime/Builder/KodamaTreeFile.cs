using System;

namespace Kodama
{
    // KodamaTreeAsset に入れる、定義ファイル 1 つの中身
    [Serializable]
    internal struct KodamaTreeFile
    {
        // エラーの位置に使う、プロジェクトのフォルダから見たパス
        public string Path;
        public string Text;
    }
}
