using System.Collections.Generic;
using UnityEngine;

namespace Kodama
{
    // Unity から見た定義ファイル（.kodama.xml）. インスペクターで参照でき、Player ビルドに含まれる
    public sealed class KodamaTreeAsset : ScriptableObject
    {
        // エラーの位置に使う、プロジェクトのフォルダから見たパス
        [SerializeField] internal string Path;
        [SerializeField] internal string Text;

        // SubTree で呼ぶツリーを定義している、ほかの定義ファイル. その先で呼ぶものも含む
        [SerializeField] internal KodamaTreeFile[] CalledFiles = new KodamaTreeFile[0];

        // KodamaBuilder が作った Template. キーは入口のツリーの id
        internal readonly Dictionary<string, TreeTemplate> Templates = new Dictionary<string, TreeTemplate>();
    }
}
