using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Kodama.Editor
{
    // 定義ファイルに誤りがあれば、ビルドを止める. 起動してから構築に失敗するプレイヤーを作らないため
    internal sealed class KodamaBuildPreprocessor : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            var errorCount = TreeFileChecker.CheckProject(null);
            if (errorCount > 0) throw new BuildFailedException($"{errorCount} error(s) in kodama tree files. See the errors above");
        }
    }
}
