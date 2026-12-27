using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildScript {
  public static void Android() {
    try {
      // Gera uma cena mínima e os recursos usados pelo protótipo.
      // O jogo cria o mapa e a lógica em runtime, então não depende de uma cena
      // montada manualmente no Editor.
      const string generatedFolder = "Assets/Gerado";
      const string resourcesFolder = generatedFolder + "/Resources";
      const string scenePath = generatedFolder + "/Main.unity";

      if (AssetDatabase.IsValidFolder(generatedFolder))
        AssetDatabase.DeleteAsset(generatedFolder);

      Directory.CreateDirectory(resourcesFolder);
      AssetDatabase.Refresh();

      var shader = Shader.Find("Standard");
      if (shader == null)
        throw new InvalidOperationException("Shader Standard não encontrado. Verifique se o projeto está usando o render pipeline Built-in.");

      var baseMaterial = new Material(shader);
      baseMaterial.name = "Base";
      AssetDatabase.CreateAsset(baseMaterial, resourcesFolder + "/Base.mat");

      var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
      EditorSceneManager.SaveScene(scene, scenePath);
      AssetDatabase.SaveAssets();

      PlayerSettings.productName = "DEADLINE";
      PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.deadline.jogo");
      PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
      PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
      PlayerSettings.stripEngineCode = false;
      PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

      var args = Environment.GetCommandLineArgs();
      var pathIndex = Array.IndexOf(args, "-customBuildPath");
      var outputPath = pathIndex >= 0 && pathIndex + 1 < args.Length
        ? args[pathIndex + 1]
        : "build/Android/DEADLINE.apk";

      var outputDirectory = Path.GetDirectoryName(outputPath);
      if (!string.IsNullOrEmpty(outputDirectory))
        Directory.CreateDirectory(outputDirectory);

      var report = BuildPipeline.BuildPlayer(
        new[] { scenePath },
        outputPath,
        BuildTarget.Android,
        BuildOptions.None
      );

      if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) {
        Debug.LogError("DEADLINE: a compilação Android falhou. Consulte os erros anteriores no log do Unity.");
        EditorApplication.Exit(1);
        return;
      }

      Debug.Log("DEADLINE: APK gerado em " + outputPath);
      EditorApplication.Exit(0);
    }
    catch (Exception exception) {
      Debug.LogException(exception);
      EditorApplication.Exit(1);
    }
  }
}
