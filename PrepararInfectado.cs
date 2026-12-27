using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Colocar em Assets/Editor. Configura os FBX como Humanoid e gera o
// Animator Controller e o prefab do infectado em Assets/Resources.
public class PrepararInfectado : AssetPostprocessor, IPreprocessBuildWithReport
{
    const string Raiz = "Assets/Art/Characters/Infected/";
    const string Modelo = Raiz + "Models/Infectado.fbx";
    static readonly string[] Estados = { "Idle", "Walk", "Running", "Attack", "Death" };

    // Velocidades (m/s) para trocar de animação
    const float Andar = 0.15f, Parar = 0.1f, Correr = 2.6f, Desacelerar = 2.3f;

    public int callbackOrder => 0;
    public void OnPreprocessBuild(BuildReport report) => Preparar();

    static string Anim(string estado) => Raiz + "Animations/Infectado_" + estado + ".fbx";

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Raiz)) return;
        var importador = (ModelImporter)assetImporter;
        importador.animationType = ModelImporterAnimationType.Human;
        importador.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
    }

    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(Raiz + "Animations/")) return;
        var importador = (ModelImporter)assetImporter;
        var clipes = importador.defaultClipAnimations;
        foreach (var c in clipes)
        {
            c.name = Path.GetFileNameWithoutExtension(assetPath);
            c.loopTime = assetPath.EndsWith("_Idle.fbx") || assetPath.EndsWith("_Walk.fbx")
                         || assetPath.EndsWith("_Running.fbx");
            c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
            c.keepOriginalOrientation = c.keepOriginalPositionY = true;
        }
        importador.clipAnimations = clipes;
    }

    [MenuItem("DEADLINE/Preparar infectado")]
    static void Preparar()
    {
        var faltando = Estados.Select(Anim).Append(Modelo).Where(p => !File.Exists(p)).ToArray();
        if (faltando.Length > 0)
        {
            Debug.LogWarning("Infectado não preparado. Faltam:\n" + string.Join("\n", faltando));
            return;
        }

        var clipes = Estados.Select(e => AssetDatabase.LoadAllAssetsAtPath(Anim(e))
            .OfType<AnimationClip>()
            .FirstOrDefault(c => !c.name.StartsWith("__preview__"))).ToArray();
        if (clipes.Any(c => c == null))
        {
            Debug.LogError("Infectado: há FBX de animação sem clipe.");
            return;
        }

        Directory.CreateDirectory("Assets/Resources");
        var controle = AnimatorController.CreateAnimatorControllerAtPath("Assets/Resources/Infectado.controller");
        controle.AddParameter("Velocidade", AnimatorControllerParameterType.Float);
        controle.AddParameter("Atacar", AnimatorControllerParameterType.Trigger);
        controle.AddParameter("Morto", AnimatorControllerParameterType.Bool);

        var maquina = controle.layers[0].stateMachine;
        var estados = Estados.Select((nome, i) =>
        {
            var estado = maquina.AddState(nome);
            estado.motion = clipes[i];
            return estado;
        }).ToArray();
        AnimatorState idle = estados[0], walk = estados[1], run = estados[2],
                      attack = estados[3], death = estados[4];
        maquina.defaultState = idle;

        // A morte vem primeiro para ter prioridade sobre o ataque
        var morrer = maquina.AddAnyStateTransition(death);
        morrer.AddCondition(AnimatorConditionMode.If, 0, "Morto");
        morrer.canTransitionToSelf = false;
        morrer.hasExitTime = false;
        morrer.duration = 0.1f;

        var atacar = maquina.AddAnyStateTransition(attack);
        atacar.AddCondition(AnimatorConditionMode.If, 0, "Atacar");
        atacar.AddCondition(AnimatorConditionMode.IfNot, 0, "Morto");
        atacar.canTransitionToSelf = false;
        atacar.hasExitTime = false;
        atacar.duration = 0.1f;

        Ligar(idle, walk, AnimatorConditionMode.Greater, Andar);
        Ligar(walk, idle, AnimatorConditionMode.Less, Parar);
        Ligar(walk, run, AnimatorConditionMode.Greater, Correr);
        Ligar(run, walk, AnimatorConditionMode.Less, Desacelerar);

        var voltar = attack.AddTransition(idle);
        voltar.hasExitTime = true;
        voltar.exitTime = 0.9f;
        voltar.duration = 0.15f;

        var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(Modelo);
        var copia = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
        var animator = copia.GetComponent<Animator>();
        if (!animator) animator = copia.AddComponent<Animator>();
        animator.runtimeAnimatorController = controle;
        animator.applyRootMotion = false;
        copia.AddComponent<InfectadoAnimacao>();
        PrefabUtility.SaveAsPrefabAsset(copia, "Assets/Resources/Infectado.prefab");
        Object.DestroyImmediate(copia);
        AssetDatabase.SaveAssets();
        Debug.Log("Infectado preparado em Assets/Resources.");
    }

    static void Ligar(AnimatorState de, AnimatorState para, AnimatorConditionMode modo, float valor)
    {
        var t = de.AddTransition(para);
        t.hasExitTime = false;
        t.duration = 0.2f;
        t.AddCondition(modo, valor, "Velocidade");
    }
}
