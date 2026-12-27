using System;
using System.IO;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BuildScript {
  public static void Android() {
    try {
      const string generatedFolder = "Assets/Gerado";
      const string resourcesFolder = generatedFolder + "/Resources";
      const string scenePath = generatedFolder + "/Main.unity";

      if (AssetDatabase.IsValidFolder(generatedFolder))
        AssetDatabase.DeleteAsset(generatedFolder);

      Directory.CreateDirectory(resourcesFolder);
      AssetDatabase.Refresh();

      // URP é criado durante o build para que o APK use o mesmo pipeline
      // esperado pelos efeitos de Volume, Motion Blur e pelos shaders do projeto.
      var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
      renderer.name = "DEADLINE Universal Renderer";
      AssetDatabase.CreateAsset(renderer, generatedFolder + "/Renderer.asset");
      ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);

      var urp = UniversalRenderPipelineAsset.Create(renderer);
      urp.name = "DEADLINE URP";
      AssetDatabase.CreateAsset(urp, generatedFolder + "/DEADLINE_URP.asset");
      GraphicsSettings.renderPipelineAsset = urp;
      QualitySettings.renderPipeline = urp;

      var litShader = Shader.Find("Universal Render Pipeline/Lit");
      if (litShader == null)
        throw new InvalidOperationException("Shader URP/Lit não encontrado. Verifique o pacote Universal RP.");

      var baseMaterial = new Material(litShader);
      baseMaterial.name = "Base";
      baseMaterial.SetFloat("_Smoothness", 0.18f);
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
