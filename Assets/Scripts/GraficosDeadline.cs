using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Base visual cinematográfica do DEADLINE. O foco é atmosfera e pós-processamento
// leve, com intensidade reduzida em aparelhos móveis modestos.
[DefaultExecutionOrder(1000)]
public sealed class GraficosDeadline : MonoBehaviour
{
    static GraficosDeadline instancia;

    Material materialCeu;
    Texture2D texturaAlbedo;
    Texture2D texturaNormal;
    Light lua;
    Mesh malhaCinzas;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Instalar()
    {
        if (instancia != null || FindObjectOfType<GraficosDeadline>() != null) return;

        var objeto = new GameObject("DEADLINE - Fundacao Visual");
        DontDestroyOnLoad(objeto);
        instancia = objeto.AddComponent<GraficosDeadline>();
    }

    void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        instancia = this;
        DontDestroyOnLoad(gameObject);
    }

    IEnumerator Start()
    {
        Camera cameraJogo = null;
        int tentativas = 180;

        while (cameraJogo == null && tentativas-- > 0)
        {
            cameraJogo = ResolverCamera();
            if (cameraJogo == null) yield return null;
        }

        if (cameraJogo == null)
        {
            Debug.LogWarning("DEADLINE: câmera principal não encontrada; efeitos visuais não foram inicializados.");
            yield break;
        }

        // Espera o mapa procedural terminar de criar seus objetos.
        yield return null;

        ConfigurarAmbiente(cameraJogo);
        ConfigurarCeu(cameraJogo);
        ConfigurarPosProcessamento(cameraJogo);
        CriarTexturasProcedurais();
        AplicarMateriaisDoAmbiente();
        CriarCinzas();
    }

    Camera ResolverCamera()
    {
        var principal = Camera.main;
        if (principal != null) return principal;

        foreach (var candidata in FindObjectsOfType<Camera>())
        {
            if (candidata == null || !candidata.enabled) continue;
            candidata.tag = "MainCamera";
            return candidata;
        }

        return null;
    }

    void ConfigurarAmbiente(Camera cameraJogo)
    {
        bool mobileModesto = Application.isMobilePlatform && SystemInfo.graphicsMemorySize < 2048;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.105f, 0.13f, 0.16f);
        RenderSettings.fogDensity = mobileModesto ? 0.018f : 0.022f;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.20f, 0.25f, 0.34f);
        RenderSettings.ambientEquatorColor = new Color(0.14f, 0.17f, 0.20f);
        RenderSettings.ambientGroundColor = new Color(0.065f, 0.06f, 0.055f);

        lua = null;
        foreach (var luz in FindObjectsOfType<Light>())
        {
            if (luz.type != LightType.Directional) continue;
            lua = luz;
            break;
        }

        if (lua == null)
        {
            lua = new GameObject("Lua - DEADLINE").AddComponent<Light>();
            lua.type = LightType.Directional;
            lua.transform.rotation = Quaternion.Euler(42f, -32f, 0f);
        }

        lua.color = new Color(0.58f, 0.68f, 0.88f);
        lua.intensity = 0.62f;
        lua.shadows = LightShadows.Soft;
        lua.shadowStrength = 0.72f;

        QualitySettings.shadowDistance = mobileModesto ? 28f : 42f;
        QualitySettings.shadowResolution = mobileModesto
            ? UnityEngine.ShadowResolution.Medium
            : UnityEngine.ShadowResolution.High;

        cameraJogo.tag = "MainCamera";
        cameraJogo.allowHDR = false;
    }

    void ConfigurarCeu(Camera cameraJogo)
    {
        var shader = Resources.Load<Shader>("Ceu");
        if (shader == null)
        {
            Debug.LogWarning("DEADLINE: Resources/Ceu.shader não foi encontrado; mantendo o céu padrão.");
            return;
        }

        materialCeu = new Material(shader);
        materialCeu.name = "DEADLINE - Céu noturno";
        if (lua != null) materialCeu.SetVector("_Lua", -lua.transform.forward);

        RenderSettings.skybox = materialCeu;
        cameraJogo.clearFlags = CameraClearFlags.Skybox;
    }

    void ConfigurarPosProcessamento(Camera cameraJogo)
    {
        bool mobile = Application.isMobilePlatform;
        bool mobileModesto = mobile && SystemInfo.graphicsMemorySize < 2048;

        var dadosCamera = cameraJogo.GetUniversalAdditionalCameraData();
        dadosCamera.renderPostProcessing = true;

        var volume = GetComponent<Volume>();
        if (volume == null) volume = gameObject.AddComponent<Volume>();

        var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        perfil.name = "DEADLINE - Perfil cinematográfico";
        volume.sharedProfile = perfil;
        volume.isGlobal = true;
        volume.priority = 10f;

        var motionBlur = perfil.Add<MotionBlur>(true);
        motionBlur.active = !mobileModesto;
        motionBlur.intensity.value = mobile ? 0.07f : 0.16f;

        var cor = perfil.Add<ColorAdjustments>(true);
        cor.postExposure.value = 0.05f;
        cor.contrast.value = 14f;
        cor.saturation.value = -12f;
        cor.colorFilter.value = new Color(0.94f, 0.97f, 1f);

        var tonemapping = perfil.Add<Tonemapping>(true);
        tonemapping.mode.value = TonemappingMode.ACES;

        var bloom = perfil.Add<Bloom>(true);
        bloom.intensity.value = mobileModesto ? 0.20f : 0.38f;
        bloom.threshold.value = 0.95f;

        var vignette = perfil.Add<Vignette>(true);
        vignette.intensity.value = mobile ? 0.12f : 0.17f;
        vignette.smoothness.value = 0.75f;

        var grain = perfil.Add<FilmGrain>(true);
        grain.intensity.value = mobile ? 0.025f : 0.045f;
    }

    void CriarTexturasProcedurais()
    {
        const int tamanho = 128;
        var altura = new float[tamanho, tamanho];

        for (int y = 0; y < tamanho; y++)
        {
            for (int x = 0; x < tamanho; x++)
            {
                float amplo = Mathf.PerlinNoise(x * 0.055f, y * 0.055f);
                float fino = Mathf.PerlinNoise(x * 0.22f, y * 0.22f);
                altura[x, y] = amplo * 0.7f + fino * 0.3f;
            }
        }

        texturaAlbedo = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, true, false);
        texturaAlbedo.name = "DEADLINE - Ruído de superfície";
        texturaNormal = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, true, true);
        texturaNormal.name = "DEADLINE - Normal procedural";

        for (int y = 0; y < tamanho; y++)
        {
            for (int x = 0; x < tamanho; x++)
            {
                float valor = Mathf.Lerp(0.68f, 1f, altura[x, y]);
                texturaAlbedo.SetPixel(x, y, new Color(valor, valor, valor, 1f));

                float dx = altura[(x + tamanho - 1) % tamanho, y] - altura[(x + 1) % tamanho, y];
                float dy = altura[x, (y + tamanho - 1) % tamanho] - altura[x, (y + 1) % tamanho];
                Vector3 normal = new Vector3(dx * 2.2f, dy * 2.2f, 1f).normalized;
                Vector3 codificada = normal * 0.5f + Vector3.one * 0.5f;
                texturaNormal.SetPixel(x, y, new Color(codificada.x, codificada.y, codificada.z, 1f));
            }
        }

        texturaAlbedo.Apply(true, true);
        texturaNormal.Apply(true, true);
    }

    void AplicarMateriaisDoAmbiente()
    {
        if (texturaAlbedo == null || texturaNormal == null) return;

        var shaderLit = Shader.Find("Universal Render Pipeline/Lit");
        if (shaderLit == null) return;

        var aplicados = new HashSet<Material>();
        foreach (var renderer in FindObjectsOfType<MeshRenderer>())
        {
            if (renderer == null) continue;
            if (renderer.GetComponentInParent<PlayerVisual>() != null) continue;
            if (renderer.GetComponentInParent<ZombieVisual>() != null) continue;

            var material = renderer.sharedMaterial;
            if (material == null || material.shader != shaderLit || !aplicados.Add(material)) continue;

            if (material.HasProperty("_BaseMap") && material.GetTexture("_BaseMap") == null)
            {
                material.SetTexture("_BaseMap", texturaAlbedo);
                material.SetTextureScale("_BaseMap", new Vector2(3f, 3f));
            }

            if (material.HasProperty("_BumpMap") && material.GetTexture("_BumpMap") == null)
            {
                material.SetTexture("_BumpMap", texturaNormal);
                material.EnableKeyword("_NORMALMAP");
                material.SetFloat("_BumpScale", 0.22f);
            }

            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", 0.18f);
        }
    }

    void CriarCinzas()
    {
        var shader = Resources.Load<Shader>("Cinza");
        if (shader == null)
        {
            Debug.LogWarning("DEADLINE: Resources/Cinza.shader não foi encontrado; partículas de cinza desativadas.");
            return;
        }

        int quantidade = Application.isMobilePlatform ? 280 : 440;
        var vertices = new Vector3[quantidade * 4];
        var uv = new Vector2[quantidade * 4];
        var triangulos = new int[quantidade * 6];

        for (int i = 0; i < quantidade; i++)
        {
            var semente = new Vector3(Random.value, Random.value, Random.value);
            int v = i * 4;
            int t = i * 6;

            for (int k = 0; k < 4; k++)
            {
                vertices[v + k] = semente;
                uv[v + k] = new Vector2(k & 1, k >> 1);
            }

            triangulos[t] = v;
            triangulos[t + 1] = v + 2;
            triangulos[t + 2] = v + 1;
            triangulos[t + 3] = v + 1;
            triangulos[t + 4] = v + 2;
            triangulos[t + 5] = v + 3;
        }

        malhaCinzas = new Mesh();
        malhaCinzas.name = "DEADLINE - Malha de cinzas";
        malhaCinzas.vertices = vertices;
        malhaCinzas.uv = uv;
        malhaCinzas.triangles = triangulos;
        malhaCinzas.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);
        malhaCinzas.MarkDynamic();

        var objeto = new GameObject("Cinzas atmosféricas");
        DontDestroyOnLoad(objeto);
        objeto.AddComponent<MeshFilter>().sharedMesh = malhaCinzas;

        var renderer = objeto.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = new Material(shader);
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }
}
