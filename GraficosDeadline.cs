using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[DefaultExecutionOrder(1000)]
public class GraficosDeadline : MonoBehaviour
{
    Material ceu;
    Texture2D albedo, normal;
    Light lua;
    Camera camAtual;
    float proxima;
    readonly HashSet<Material> feitos = new HashSet<Material>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar()
    {
        var go = new GameObject("Graficos");
        DontDestroyOnLoad(go);
        go.AddComponent<GraficosDeadline>();
    }

    void Start()
    {
        var s = Resources.Load<Shader>("Ceu");
        if (s != null) ceu = new Material(s);
        CriarTexturas();
        CriarPos();
        CriarParticulas();
        CriarEntulho();
    }

    void LateUpdate()
    {
        if (lua == null)
        {
            foreach (var l in FindObjectsOfType<Light>())
                if (l.type == LightType.Directional) { lua = l; break; }
            if (lua == null)
            {
                lua = new GameObject("Lua").AddComponent<Light>();
                lua.type = LightType.Directional;
                lua.transform.rotation = Quaternion.Euler(38f, -35f, 0f);
            }
            lua.color = new Color(0.55f, 0.66f, 0.95f);
            lua.intensity = 0.7f;
            lua.shadows = LightShadows.Soft;
            lua.shadowStrength = 0.75f;
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.20f, 0.25f, 0.27f);
        RenderSettings.fogDensity = 0.025f;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.20f, 0.27f, 0.42f);
        RenderSettings.ambientEquatorColor = new Color(0.17f, 0.20f, 0.25f);
        RenderSettings.ambientGroundColor = new Color(0.08f, 0.07f, 0.06f);

        var cam = Camera.main;
        if (cam != null && ceu != null)
        {
            RenderSettings.skybox = ceu;
            ceu.SetVector("_Lua", -lua.transform.forward);
            cam.clearFlags = CameraClearFlags.Skybox;
            if (cam != camAtual)
            {
                camAtual = cam;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            }
        }
        if (Time.unscaledTime > proxima) { proxima = Time.unscaledTime + 3f; AplicarPBR(); }
    }

    // Ruído procedural gera a cor e o normal map
    void CriarTexturas()
    {
        const int n = 128;
        var alt = new float[n, n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                alt[x, y] = Mathf.PerlinNoise(x * 0.07f, y * 0.07f) * 0.65f
                          + Mathf.PerlinNoise(x * 0.3f, y * 0.3f) * 0.35f;

        albedo = new Texture2D(n, n, TextureFormat.RGBA32, true);
        normal = new Texture2D(n, n, TextureFormat.RGBA32, true, true);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float g = Mathf.Lerp(0.65f, 1f, alt[x, y]);
                albedo.SetPixel(x, y, new Color(g, g, g, 1f));
                float dx = alt[(x + n - 1) % n, y] - alt[(x + 1) % n, y];
                float dy = alt[x, (y + n - 1) % n] - alt[x, (y + 1) % n];
                var v = new Vector3(dx * 3f, dy * 3f, 1f).normalized * 0.5f + Vector3.one * 0.5f;
                // XYZ com X repetido no alfa: formato lido no Android
                normal.SetPixel(x, y, new Color(v.x, v.y, v.z, v.x));
            }
        albedo.Apply();
        normal.Apply();
    }

    void AplicarPBR()
    {
        foreach (var r in FindObjectsOfType<MeshRenderer>())
        {
            var m = r.sharedMaterial;
            if (m == null || !feitos.Add(m) || m.shader.name != "Universal Render Pipeline/Lit") continue;
            if (m.GetTexture("_BaseMap") != null || m.GetTexture("_BumpMap") != null) continue;
            m.SetTexture("_BaseMap", albedo);
            m.SetTextureScale("_BaseMap", new Vector2(3f, 3f));
            m.SetTexture("_BumpMap", normal);
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_Smoothness", 0.25f);
        }
    }

    // Motion blur, correção de cor, brilho e vinheta
    void CriarPos()
    {
        var v = gameObject.AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = 10f;
        var p = v.profile;
        var mb = p.Add<MotionBlur>(true);
        mb.intensity.value = 0.2f;
        var cor = p.Add<ColorAdjustments>(true);
        cor.postExposure.value = 0.15f;
        cor.contrast.value = 18f;
        cor.saturation.value = -15f;
        cor.colorFilter.value = new Color(0.92f, 0.97f, 1f);
        p.Add<Tonemapping>(true).mode.value = TonemappingMode.ACES;
        var bloom = p.Add<Bloom>(true);
        bloom.intensity.value = 0.5f;
        bloom.threshold.value = 0.9f;
        p.Add<Vignette>(true).intensity.value = 0.28f;
    }

    // Um único mesh; o movimento é calculado na GPU pelo shader
    void CriarParticulas()
    {
        var s = Resources.Load<Shader>("Cinza");
        if (s == null) return;
        const int n = 700;
        var pos = new Vector3[n * 4];
        var uv = new Vector2[n * 4];
        var tri = new int[n * 6];
        for (int i = 0; i < n; i++)
        {
            var seed = new Vector3(Random.value, Random.value, Random.value);
            int v = i * 4, t = i * 6;
            for (int k = 0; k < 4; k++) { pos[v + k] = seed; uv[v + k] = new Vector2(k & 1, k >> 1); }
            tri[t] = v; tri[t + 1] = v + 2; tri[t + 2] = v + 1;
            tri[t + 3] = v + 1; tri[t + 4] = v + 2; tri[t + 5] = v + 3;
        }
        var mesh = new Mesh { vertices = pos, uv = uv, triangles = tri };
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);
        Criar("Cinzas", mesh, new Material(s), Vector3.zero);
    }

    // Geometria procedural: pedras irregulares pelo chão, sem colisão
    void CriarEntulho()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) return;
        var mat = new Material(lit);
        mat.SetColor("_BaseColor", new Color(0.25f, 0.24f, 0.22f));
        float t = 1.618f;
        Vector3[] b = { new Vector3(-1,t,0), new Vector3(1,t,0), new Vector3(-1,-t,0), new Vector3(1,-t,0),
                        new Vector3(0,-1,t), new Vector3(0,1,t), new Vector3(0,-1,-t), new Vector3(0,1,-t),
                        new Vector3(t,0,-1), new Vector3(t,0,1), new Vector3(-t,0,-1), new Vector3(-t,0,1) };
        int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                    3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        for (int i = 0; i < 90; i++)
        {
            var c = Random.insideUnitCircle * 30f;
            RaycastHit hit;
            if (!Physics.Raycast(new Vector3(c.x, 30f, c.y), Vector3.down, out hit, 60f) || hit.point.y > 0.6f) continue;
            var deform = new Vector3[12];
            for (int k = 0; k < 12; k++) deform[k] = b[k].normalized * Random.Range(0.6f, 1.4f);
            var pos = new Vector3[60];
            var uv = new Vector2[60];
            var tri = new int[60];
            for (int k = 0; k < 60; k++) { pos[k] = deform[f[k]]; uv[k] = new Vector2(pos[k].x, pos[k].z); tri[k] = k; }
            var mesh = new Mesh { vertices = pos, uv = uv, triangles = tri };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            var go = Criar("Entulho", mesh, mat, hit.point);
            go.transform.localScale = new Vector3(1f, 0.45f, 1f) * Random.Range(0.05f, 0.18f);
        }
    }

    GameObject Criar(string nome, Mesh mesh, Material mat, Vector3 p)
    {
        var go = new GameObject(nome);
        DontDestroyOnLoad(go);
        go.transform.position = p;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }
}

#if UNITY_EDITOR
// Ajustes para o build do APK não descartar os efeitos
class PrepararGraficosNoBuild : UnityEditor.Build.IPreprocessBuildWithReport
{
    public int callbackOrder => 1;

    public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report)
    {
        var g = UnityEditor.AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        Mudar(g[0], "m_FogStripping", 1);
        Mudar(g[0], "m_FogKeepExp2", 1);
        var urp = GraphicsSettings.currentRenderPipeline;
        if (urp != null) Mudar(urp, "m_SoftShadowsSupported", 1);
        foreach (var id in UnityEditor.AssetDatabase.FindAssets("t:UniversalRenderPipelineGlobalSettings"))
            Mudar(UnityEditor.AssetDatabase.LoadMainAssetAtPath(UnityEditor.AssetDatabase.GUIDToAssetPath(id)),
                  "m_StripUnusedPostProcessingVariants", 0);

        const string caminho = "Assets/Resources/Base_PBR.mat";
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit != null && UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(caminho) == null)
        {
            System.IO.Directory.CreateDirectory("Assets/Resources");
            UnityEditor.AssetDatabase.Refresh();
            var m = new Material(lit);
            m.SetTexture("_BumpMap", Texture2D.normalTexture);
            m.EnableKeyword("_NORMALMAP");
            UnityEditor.AssetDatabase.CreateAsset(m, caminho);
        }
        UnityEditor.AssetDatabase.SaveAssets();
    }

    static void Mudar(Object alvo, string nome, int valor)
    {
        var so = new UnityEditor.SerializedObject(alvo);
        var p = so.FindProperty(nome);
        if (p == null) return;
        if (p.propertyType == UnityEditor.SerializedPropertyType.Boolean) p.boolValue = valor != 0;
        else p.intValue = valor;
        so.ApplyModifiedProperties();
    }
}
#endif
