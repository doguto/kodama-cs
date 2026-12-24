using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;

namespace PlayerVerification.Editor
{
    // tools/player.py から呼ぶ
    static class PlayerVerificationBuild
    {
        const string ScenePath = "Assets/PlayerVerification/Generated.unity";

        static void Build()
        {
            var target = NamedBuildTarget.Standalone;
            PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.High);
            PlayerSettings.SetStackTraceLogType(UnityEngine.LogType.Log, UnityEngine.StackTraceLogType.None);
            PlayerSettings.SetIl2CppCompilerConfiguration(target, Il2CppCompilerConfiguration.Release);

            EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene), ScenePath);
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = "Build/PlayerVerification/PlayerVerification.exe",
                    target = BuildTarget.StandaloneWindows64,
                });
                if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
            }
            finally
            {
                AssetDatabase.DeleteAsset(ScenePath);
            }
        }
    }
}
