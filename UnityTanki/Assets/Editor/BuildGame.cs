using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Вызывается из PLAY.bat: unity -batchmode -executeMethod BuildGame.Build
public static class BuildGame
{
    public static void Build()
    {
        const string scenePath = "Assets/Main.unity";
        var sc = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EditorSceneManager.SaveScene(sc, scenePath);

        PlayerSettings.productName = "Mini Tanki";
        PlayerSettings.companyName = "MiniTanki";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.runInBackground = false;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;

        Directory.CreateDirectory("Build");
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { scenePath },
            locationPathName = "Build/MiniTanki.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var rep = BuildPipeline.BuildPlayer(opts);
        EditorApplication.Exit(rep.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
