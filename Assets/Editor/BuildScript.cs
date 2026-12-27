using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BuildScript {
  public static void Android() {
    try {
    // Recria somente os assets temporários gerados por este build.
    if (AssetDatabase.IsValidFolder("Assets/Gerado"))
      AssetDatabase.DeleteAsset("Assets/Gerado");
    Directory.CreateDirectory("Assets/Gerado/Resources");
    AssetDatabase.Refresh();
    var renderer=ScriptableObject.CreateInstance<UniversalRendererData>();
    AssetDatabase.CreateAsset(renderer,"Assets/Gerado/Renderer.asset");
    ResourceReloader.ReloadAllNullIn(renderer,UniversalRenderPipelineAsset.packagePath);
    var urp=UniversalRenderPipelineAsset.Create(renderer);
    AssetDatabase.CreateAsset(urp,"Assets/Gerado/URP.asset");
    GraphicsSettings.renderPipelineAsset=urp; QualitySettings.renderPipeline=urp;
    AssetDatabase.CreateAsset(new Material(Shader.Find("Universal Render Pipeline/Lit")),"Assets/Gerado/Resources/Base.mat");
    var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
    RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Exponential; // mantém o shader de neblina
    EditorSceneManager.SaveScene(scene,"Assets/Gerado/Main.unity");
    AssetDatabase.SaveAssets();
    PlayerSettings.productName="DEADLINE";
    PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.deadline.jogo");
    PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);
    PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
    PlayerSettings.stripEngineCode=false;
    PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
    var args=Environment.GetCommandLineArgs();
    int i=Array.IndexOf(args,"-customBuildPath");
    var path=i>=0?args[i+1]:"build/Android/DEADLINE.apk";
    var report=BuildPipeline.BuildPlayer(new[]{"Assets/Gerado/Main.unity"},path,BuildTarget.Android,BuildOptions.None);
    if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded) {
      Debug.LogError("DEADLINE: a compilação Android falhou. Consulte os erros acima no log do Unity.");
      EditorApplication.Exit(1);
      return;
    }
    Debug.Log("DEADLINE: APK gerado em " + path);
    EditorApplication.Exit(0);
    }
    catch(Exception exception) {
      Debug.LogException(exception);
      EditorApplication.Exit(1);
    }
  }
}
