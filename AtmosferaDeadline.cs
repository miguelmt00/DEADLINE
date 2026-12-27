using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Atmosfera noturna do DEADLINE: névoa, luar, luz ambiente e lanterna.
// Não altera os outros scripts e não depende de pacotes extras.
public class AtmosferaDeadline : MonoBehaviour
{
    static readonly Color CorNevoa = new Color(0.10f, 0.13f, 0.16f);
    const float Densidade = 0.03f;

    Light lanterna;
    bool pronto;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar()
    {
        var obj = new GameObject("AtmosferaDeadline");
        DontDestroyOnLoad(obj);
        obj.AddComponent<AtmosferaDeadline>();
    }

    void Awake()
    {
        SceneManager.sceneLoaded += AoCarregar;
        StartCoroutine(Aplicar());
    }

    void OnDestroy() => SceneManager.sceneLoaded -= AoCarregar;

    void AoCarregar(Scene cena, LoadSceneMode modo) => StartCoroutine(Aplicar());

    IEnumerator Aplicar()
    {
        pronto = false;
        yield return null; // espera o jogo montar a cena
        while (Camera.main == null) yield return null;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = CorNevoa;
        RenderSettings.fogDensity = Densidade;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.22f, 0.27f, 0.36f);
        RenderSettings.ambientEquatorColor = new Color(0.15f, 0.17f, 0.20f);
        RenderSettings.ambientGroundColor = new Color(0.07f, 0.06f, 0.05f);

        var cam = Camera.main;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = CorNevoa;

        foreach (var luz in FindObjectsOfType<Light>())
        {
            if (luz.type != LightType.Directional) continue;
            luz.color = new Color(0.55f, 0.65f, 0.85f);
            luz.intensity = 0.6f;
            luz.shadows = LightShadows.Soft;
        }

        if (lanterna == null)
        {
            lanterna = new GameObject("Lanterna").AddComponent<Light>();
            lanterna.transform.SetParent(transform);
            lanterna.type = LightType.Spot;
            lanterna.color = new Color(1f, 0.88f, 0.65f);
            lanterna.intensity = 1.6f;
            lanterna.range = 22f;
            lanterna.spotAngle = 55f;
            lanterna.shadows = LightShadows.None;
        }

        pronto = true;
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (!pronto || cam == null || lanterna == null) return;

        // a lanterna acompanha a mira
        lanterna.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);

        // a névoa engrossa e afina devagar
        RenderSettings.fogDensity = Densidade + Mathf.Sin(Time.time * 0.2f) * 0.005f;
    }
}
