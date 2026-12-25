using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Bench.Editor
{
    // run.py から呼ぶ. -bench-backend と -bench-output を受け取り、Release の Player を作る
    static class BenchBuild
    {
        const string ScenePath = "Assets/Generated.unity";

        static void Build()
        {
            var target = NamedBuildTarget.Standalone;
            PlayerSettings.SetScriptingBackend(target, Enum.Parse<ScriptingImplementation>(GetArgument("-bench-backend")));
            PlayerSettings.SetIl2CppCompilerConfiguration(target, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);

            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene), ScenePath);
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = GetArgument("-bench-output"),
                    target = BuildTarget.StandaloneWindows64,
                    // libraries.py で取得していれば、比べるライブラリも入れる
                    extraScriptingDefines = AssetDatabase.IsValidFolder("Assets/Libraries") ? new[] { "BENCH_LIBRARIES" } : null,
                });
                if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
            }
            finally
            {
                AssetDatabase.DeleteAsset(ScenePath);
            }
        }

        static string GetArgument(string name) => Environment.GetCommandLineArgs().SkipWhile(argument => argument != name).ElementAt(1);
    }
}
