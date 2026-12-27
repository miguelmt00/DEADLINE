using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Construir
{
    public static void Apk()
    {
        var cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        // mantém no APK o shader e os colisores que o jogo cria por código
        foreach (var tipo in new[] { PrimitiveType.Cube, PrimitiveType.Sphere, PrimitiveType.Capsule, PrimitiveType.Cylinder })
            GameObject.CreatePrimitive(tipo).transform.position = Vector3.down * 100;
        EditorSceneManager.SaveScene(cena, "Assets/Praca.unity");

        PlayerSettings.productName = "DEADLINE";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.deadline.jogo");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-customBuildPath");
        var saida = i >= 0 ? args[i + 1] : "build/Android/DEADLINE.apk";
        var r = BuildPipeline.BuildPlayer(new[] { "Assets/Praca.unity" }, saida, BuildTarget.Android, BuildOptions.None);
        EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
