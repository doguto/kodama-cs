using UnityEngine;

namespace Kodama
{
    // Unity から見た定義ファイル（.kodama.xml）. インスペクターで参照でき、Player ビルドに含まれる
    public sealed class KodamaTreeAsset : ScriptableObject
    {
        // エラーの位置に使う、プロジェクトのフォルダから見たパス
        [SerializeField] internal string Path;
        [SerializeField] internal string Text;
    }
}
