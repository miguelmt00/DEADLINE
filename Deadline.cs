// DEADLINE - Etapa 1A (protótipo com blocos). Coloque em Assets/Scripts/.
// Monta a praça sozinho ao dar Play numa cena URP vazia.
// Player Settings > Active Input Handling = Both.
using System.Collections.Generic;
using UnityEngine;

public class Deadline : MonoBehaviour
{
    class Zumbi { public CharacterController cc; public int vida; public float vel, espera; public bool chefe; public int max; }

    [RuntimeInitializeOnLoadMethod]
    static void Iniciar() { new GameObject("DEADLINE").AddComponent<Deadline>(); }

    class Anda : MonoBehaviour
    {
        public Transform[] membros; public float[] base_; Vector3 ant; float fase;
        void Update()
        {
            var d = transform.position - ant; d.y = 0; ant = transform.position;
            float a = d.sqrMagnitude > .00001f && d.sqrMagnitude < 1 ? 35 : 0;
            fase += d.magnitude * 3;
            for (int i = 0; i < 4; i++)
                membros[i].localRotation = Quaternion.Euler(base_[i] + Mathf.Sin(fase) * a * (i % 2 == 0 ? 1 : -1) * (base_[i] == 0 ? 1 : .2f), 0, 0);
        }
    }

    static readonly string[] nomes = { ".38", "CANO DUPLO", "MINI UZI" };
    static readonly int[] pente = { 6, 2, 30 };
    static readonly float[] ritmo = { .4f, .6f, .08f }, tempoRec = { .45f, 1.6f, 1.2f };
    readonly int[] carga = { 6, 2, 30 };
    readonly bool[] tem = { true, false, false };
    int arma;
    GameObject escopeta;
    readonly Vector3 carroGangue = new Vector3(-9, 1, -6);
    AudioClip[] tiro, rec;
    AudioClip rugido;
    readonly GameObject[] armas = new GameObject[3];
    AudioClip gemido, ataque, morte, passo, tambor;
    AudioSource fx, ambiente;
    bool musica = true, efeitos = true;
    float tPasso, tTambor, tGemido;

    CharacterController jogador;
    Camera cam;
    readonly List<Zumbi> zumbis = new List<Zumbi>();
    float yaw, vida = 100, cadencia, recarga, intervalo = 3, nascer;
    int pontos, onda, faltam;
    bool correr, atirando, recarregando;
    int dedoMover = -1, dedoTiro = -1, dedoCam = -1;
    Vector2 origemMover, mover, ultimoTiro, ultimoCam;

    float U => Screen.height / 100f;
    // HUD: 0 tiro, 1 recarga, 2 correr, 3 mover, 4 vida (posição em fração da tela)
    static readonly Vector2[] padrao = { new Vector2(.89f, .22f), new Vector2(.76f, .14f),
        new Vector2(.25f, .14f), new Vector2(.11f, .24f), new Vector2(.14f, .92f) };
    readonly Vector2[] hud = new Vector2[5];
    float esc = 1;
    bool editando;
    int arrastando = -1;

    Vector2 Pos(int i) => new Vector2(hud[i].x * Screen.width, hud[i].y * Screen.height);
    float Raio(int i) => new float[] { 11, 7, 8, 12, 10 }[i] * U * esc;

    void CarregarHud()
    {
        esc = PlayerPrefs.GetFloat("hud_esc", 1);
        for (int i = 0; i < 5; i++)
            hud[i] = new Vector2(PlayerPrefs.GetFloat("hud_x" + i, padrao[i].x), PlayerPrefs.GetFloat("hud_y" + i, padrao[i].y));
    }

    void SalvarHud()
    {
        PlayerPrefs.SetFloat("hud_esc", esc);
        for (int i = 0; i < 5; i++) { PlayerPrefs.SetFloat("hud_x" + i, hud[i].x); PlayerPrefs.SetFloat("hud_y" + i, hud[i].y); }
        PlayerPrefs.Save();
    }

    void Editar(bool ligar)
    {
        editando = ligar;
        Time.timeScale = ligar ? 0 : 1;
        atirando = false;
        mover = Vector2.zero;
        dedoMover = dedoTiro = dedoCam = arrastando = -1;
        if (!ligar) SalvarHud();
    }

    void ArrastarHud()
    {
        Vector2 p = Input.mousePosition;
        if (Input.GetMouseButtonDown(0))
            for (int i = 0; i < 5; i++)
                if (Vector2.Distance(p, Pos(i)) < Raio(i)) { arrastando = i; break; }
        if (Input.GetMouseButtonUp(0)) arrastando = -1;
        if (arrastando >= 0)
            hud[arrastando] = new Vector2(Mathf.Clamp(p.x / Screen.width, .05f, .95f), Mathf.Clamp(p.y / Screen.height, .06f, .94f));
    }

    void Start()
    {
        Application.targetFrameRate = 60;
        Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        CarregarHud();
        foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false);

        cam = new GameObject("Camera").AddComponent<Camera>();
        cam.gameObject.AddComponent<AudioListener>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        var noite = new Color(.07f, .09f, .14f);
        cam.backgroundColor = noite;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = .025f;
        RenderSettings.fogColor = noite;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.25f, .28f, .4f);
        var lua = new GameObject("Lua").AddComponent<Light>();
        lua.type = LightType.Directional;
        lua.intensity = .5f;
        lua.color = new Color(.6f, .7f, 1);
        lua.transform.rotation = Quaternion.Euler(50, -30, 0);

        MontarPraca();
        Ambientar();
        CriarSons();
        escopeta = Bloco(new Vector3(18.3f, .8f, 15), new Vector3(.2f, .2f, 1.4f), Color.cyan, null, false);

        jogador = Personagem("Jogador", new Vector3(0, 1, -12), new Color(.2f, .35f, .25f), false);
        CriarArmas();
    }

    GameObject Bloco(Vector3 pos, Vector3 tam, Color cor, Transform pai = null, bool solido = true,
                     PrimitiveType tipo = PrimitiveType.Cube)
    {
        var g = GameObject.CreatePrimitive(tipo);
        if (!solido) Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(pai, false);
        g.transform.localPosition = pos;
        g.transform.localScale = tam;
        g.GetComponent<Renderer>().material.color = cor;
        return g;
    }

    void MontarPraca()
    {
        Color pedra = new Color(.22f, .22f, .24f), branco = new Color(.8f, .78f, .72f),
              amarelo = new Color(.8f, .6f, .15f), barro = new Color(.45f, .18f, .1f);
        var chao = Bloco(new Vector3(0, -.5f, 0), new Vector3(60, 1, 60), pedra).GetComponent<Renderer>().material;
        chao.SetFloat("_Glossiness", .75f); // chão molhado
        chao.SetFloat("_Smoothness", .75f);

        // Matriz
        Bloco(new Vector3(0, 4, 22), new Vector3(10, 8, 8), branco);
        Bloco(new Vector3(0, 8.3f, 22), new Vector3(10.6f, .6f, 8.6f), barro);
        for (int x = -6; x <= 6; x += 12)
        {
            Bloco(new Vector3(x, 6, 20), new Vector3(3, 12, 3), branco);
            Bloco(new Vector3(x, 12.3f, 20), new Vector3(3.4f, .6f, 3.4f), amarelo);
        }
        Bloco(new Vector3(0, 1.8f, 17.9f), new Vector3(2.4f, 3.6f, .2f), amarelo);

        // Coreto
        Bloco(new Vector3(0, .15f, 2), new Vector3(6, .15f, 6), branco, null, true, PrimitiveType.Cylinder);
        for (int i = 0; i < 6; i++)
        {
            var d = Quaternion.Euler(0, i * 60, 0) * Vector3.forward * 2.6f;
            Bloco(new Vector3(d.x, 1.8f, 2 + d.z), new Vector3(.2f, 3, .2f), amarelo);
        }
        Bloco(new Vector3(0, 3.5f, 2), new Vector3(6.5f, .4f, 6.5f), barro);

        // Casarões com becos entre eles
        Color[] portas = { new Color(.1f, .25f, .6f), new Color(.1f, .4f, .2f), new Color(.6f, .1f, .1f) };
        for (int lado = -1; lado <= 1; lado += 2)
            for (int i = 0; i < 4; i++)
            {
                float z = -18 + i * 11;
                Bloco(new Vector3(lado * 23, 2.5f, z), new Vector3(7, 5, 8), branco);
                Bloco(new Vector3(lado * 23, 5.3f, z), new Vector3(8, .6f, 9), barro);
                Bloco(new Vector3(lado * 19.4f, 1.3f, z), new Vector3(.2f, 2.6f, 1.4f), portas[i % 3]);
            }

        // Carros abandonados
        Bloco(new Vector3(-9, .7f, -6), new Vector3(2, 1.4f, 4), portas[2]);
        Bloco(new Vector3(10, .7f, 9), new Vector3(4, 1.4f, 2), portas[0]);

        // Postes
        for (int x = -12; x <= 12; x += 24)
            for (int z = -12; z <= 12; z += 24)
            {
                Bloco(new Vector3(x, 2.5f, z), new Vector3(.25f, 5, .25f), Color.black);
                var l = new GameObject("Luz").AddComponent<Light>();
                l.transform.position = new Vector3(x + .5f, 4.8f, z);
                l.color = new Color(1, .7f, .35f);
                l.range = 16;
                l.intensity = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null ? 2.5f : 25;
            }

        // Limites invisíveis
        for (int s = -1; s <= 1; s += 2)
        {
            Destroy(Bloco(new Vector3(s * 30, 2, 0), new Vector3(1, 4, 60), pedra).GetComponent<Renderer>());
            Destroy(Bloco(new Vector3(0, 2, s * 30), new Vector3(60, 4, 1), pedra).GetComponent<Renderer>());
        }
    }

    class Fogo : MonoBehaviour
    {
        public Light luz; public float forca;
        void Update() { luz.intensity = forca * (.7f + Mathf.PerlinNoise(Time.time * 8, transform.position.x) * .6f); }
    }

    void Chama(Vector3 p)
    {
        var f = new GameObject("Fogo").AddComponent<Fogo>();
        f.transform.position = p + Vector3.up;
        f.luz = f.gameObject.AddComponent<Light>();
        f.luz.color = new Color(1, .45f, .1f);
        f.luz.range = 9;
        f.forca = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null ? 3 : 18;
        for (int i = 0; i < 5; i++)
        {
            var m = Bloco(p + new Vector3(Random.Range(-.5f, .5f), .35f, Random.Range(-.5f, .5f)),
                          new Vector3(.25f, Random.Range(.5f, 1.1f), .25f), Color.black, null, false).GetComponent<Renderer>().material;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(2.5f, Random.Range(.5f, 1.2f), 0));
        }
    }

    void Ambientar()
    {
        Color entulho = new Color(.3f, .24f, .2f), ferro = new Color(.15f, .16f, .17f), saco = new Color(.45f, .4f, .27f),
              alerta = new Color(.95f, .75f, .05f), serra = new Color(.02f, .05f, .05f);

        // destroços (sem colisão, para ninguém ficar preso)
        for (int i = 0; i < 160; i++)
        {
            var g = Bloco(new Vector3(Random.Range(-19f, 19f), .05f, Random.Range(-28f, 16f)),
                new Vector3(Random.Range(.1f, .7f), Random.Range(.05f, .2f), Random.Range(.1f, .5f)), entulho * Random.Range(.5f, 1.3f), null, false);
            g.transform.rotation = Quaternion.Euler(Random.Range(-15, 15), Random.Range(0, 360), Random.Range(-15, 15));
        }
        Chama(new Vector3(-9, 1.2f, -6));
        Chama(new Vector3(12, 0, 14));
        Chama(new Vector3(-13, 0, 13));

        // janelas escuras pregadas com tábuas, mercadinho e bar
        for (int lado = -1; lado <= 1; lado += 2)
            for (int i = 0; i < 4; i++)
                for (int j = -1; j <= 1; j += 2)
                {
                    var p = new Vector3(lado * 19.45f, 2.6f, -18 + i * 11 + j * 2.4f);
                    Bloco(p, new Vector3(.1f, 1.2f, 1.2f), Color.black, null, false);
                    Bloco(p - Vector3.right * lado * .08f, new Vector3(.05f, .18f, 1.5f), entulho, null, false)
                        .transform.rotation = Quaternion.Euler(Random.Range(-35, 35), 0, 0);
                }
        Bloco(new Vector3(-19, 3.6f, -7), new Vector3(1.2f, .2f, 5), new Color(.1f, .35f, .2f), null, false); // mercadinho
        Bloco(new Vector3(19, 3.6f, 4), new Vector3(1.2f, .2f, 5), new Color(.5f, .1f, .1f), null, false);   // bar

        // posto fortificado
        for (int x = 2; x <= 12; x += 10) Bloco(new Vector3(x, 2, -25), new Vector3(.4f, 4, .4f), ferro);
        Bloco(new Vector3(7, 4.2f, -25), new Vector3(12, .5f, 6), new Color(.5f, .1f, .08f));
        for (int x = 5; x <= 9; x += 4) Bloco(new Vector3(x, .8f, -25), new Vector3(.7f, 1.6f, .5f), Color.gray);
        for (int i = 0; i < 9; i++)
            if (i != 4) Bloco(new Vector3(3 + i, .35f, -21.5f), new Vector3(.95f, .7f, .6f), saco);

        // torre de vigia
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Bloco(new Vector3(-9 + x * 1.2f, 3, -25 + z * 1.2f), new Vector3(.25f, 6, .25f), ferro);
        Bloco(new Vector3(-9, 6, -25), new Vector3(3.4f, .25f, 3.4f), ferro);
        Bloco(new Vector3(-9, 7.8f, -25), new Vector3(3.8f, .2f, 3.8f), entulho);

        // placa de risco biológico
        Bloco(new Vector3(-5, 1.8f, -21), new Vector3(1.6f, 1.6f, .1f), alerta);
        for (int i = 0; i < 3; i++)
        {
            var d = Quaternion.Euler(0, 0, i * 120) * Vector3.up * .35f;
            Bloco(new Vector3(-5, 1.8f, -20.92f) + d, new Vector3(.4f, .4f, .05f), Color.black, null, false, PrimitiveType.Sphere);
        }

        // serras ao redor
        for (int i = 0; i < 14; i++)
        {
            var d = Quaternion.Euler(0, i * 26, 0) * Vector3.forward * 62;
            Bloco(d, new Vector3(34, Random.Range(18, 34), 24), serra, null, false, PrimitiveType.Sphere);
        }
    }

    CharacterController Personagem(string nome, Vector3 pos, Color cor, bool zumbi)
    {
        var g = new GameObject(nome);
        g.transform.position = pos;
        var cc = g.AddComponent<CharacterController>();
        cc.radius = .4f;
        var pele = zumbi ? new Color(.45f, .55f, .4f) : new Color(.7f, .5f, .4f);
        Bloco(new Vector3(0, .15f, 0), new Vector3(.65f, .8f, .35f), cor, g.transform, false);
        Bloco(new Vector3(0, .78f, 0), Vector3.one * .42f, pele, g.transform, false, PrimitiveType.Sphere);
        var an = g.AddComponent<Anda>();
        an.membros = new Transform[4];
        an.base_ = new float[] { 0, 0, zumbi ? -80 : 0, zumbi ? -80 : -80 };
        for (int i = 0; i < 4; i++)
        {
            bool perna = i < 2;
            var junta = new GameObject("Junta").transform;
            junta.SetParent(g.transform, false);
            junta.localPosition = new Vector3((i % 2 == 0 ? -1 : 1) * (perna ? .18f : .43f), perna ? -.25f : .45f, 0);
            Bloco(new Vector3(0, -.37f, 0), new Vector3(perna ? .26f : .18f, .75f, perna ? .28f : .18f),
                  perna ? cor * .5f : pele, junta, false);
            an.membros[i] = junta;
        }
        return cc;
    }

    void CriarArmas()
    {
        Color metal = new Color(.12f, .12f, .14f), madeira = new Color(.4f, .2f, .08f);
        for (int i = 0; i < 3; i++)
        {
            armas[i] = new GameObject(nomes[i]);
            armas[i].transform.SetParent(jogador.transform, false);
            armas[i].transform.localPosition = new Vector3(.43f, .58f, .75f);
        }
        void Peca(int i, float x, float y, float z, float lx, float ly, float lz, Color c) =>
            Bloco(new Vector3(x, y, z), new Vector3(lx, ly, lz), c, armas[i].transform, false);
        // revólver: cano, tambor, cabo
        Peca(0, 0, .04f, .2f, .06f, .06f, .3f, metal);
        Peca(0, 0, .02f, .03f, .12f, .12f, .12f, Color.gray);
        Peca(0, 0, -.1f, -.05f, .07f, .18f, .09f, madeira);
        // escopeta: dois canos e coronha
        Peca(1, -.04f, .04f, .35f, .07f, .07f, .8f, metal);
        Peca(1, .04f, .04f, .35f, .07f, .07f, .8f, metal);
        Peca(1, 0, -.03f, .2f, .14f, .07f, .3f, madeira);
        Peca(1, 0, -.04f, -.22f, .1f, .16f, .38f, madeira);
        // mini uzi: corpo, cano, pente
        Peca(2, 0, .03f, .08f, .1f, .13f, .36f, metal);
        Peca(2, 0, .05f, .32f, .05f, .05f, .14f, Color.gray);
        Peca(2, 0, -.17f, .04f, .07f, .3f, .08f, metal);
    }

    static AudioClip Gerar(float dur, System.Func<float, float> onda)
    {
        var d = new float[(int)(dur * 22050)];
        for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(onda(i / 22050f), -1, 1);
        var c = AudioClip.Create("som", d.Length, 1, 22050, false);
        c.SetData(d, 0);
        return c;
    }

    static float Chiado() => Random.Range(-1f, 1f);

    // estalo + pancada grave + eco
    AudioClip Disparo(float dur, float grave, float peso) => Gerar(dur, t =>
        Chiado() * Mathf.Exp(-60 * t) + Mathf.Sin(6.283f * grave * t * (1 - t)) * peso * Mathf.Exp(-14 * t)
        + Chiado() * .25f * Mathf.Exp(-6 * t / dur));

    // voz rouca: dente de serra tremido
    AudioClip Voz(float dur, float tom) => Gerar(dur, t =>
        (Mathf.Repeat(tom * t + Mathf.Sin(t * 23) * .6f, 1) - .5f + Chiado() * .2f) * Mathf.Sin(3.1416f * t / dur));

    AudioClip Som(float dur, float freq, float ruido, float decai)
    {
        var d = new float[(int)(dur * 22050)];
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / 22050f;
            d[i] = (Random.Range(-1f, 1f) * ruido + Mathf.Sin(6.283f * freq * t) * (1 - ruido)) * Mathf.Exp(-decai * t);
        }
        var c = AudioClip.Create("som", d.Length, 1, 22050, false);
        c.SetData(d, 0);
        return c;
    }

    void CriarSons()
    {
        tiro = new[] { Disparo(.45f, 120, .8f), Disparo(.8f, 70, 1), Disparo(.16f, 180, .5f) };
        rec = new[] { Som(.08f, 900, .4f, 40), Som(.2f, 300, .5f, 15), Som(.12f, 600, .5f, 25) };
        gemido = Voz(1.1f, 75);
        rugido = Voz(1.8f, 42);
        ataque = Voz(.35f, 130);
        morte = Som(.7f, 60, .35f, 4);
        passo = Som(.07f, 100, .9f, 60);
        tambor = Som(.5f, 55, .05f, 9);
        // vento e grilos em repetição
        var d = new float[22050 * 4];
        float vento = 0;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / 22050f;
            vento = Mathf.Lerp(vento, Random.Range(-1f, 1f), .02f);
            float grilo = t % 1 < .25f && t % .06f < .03f ? Mathf.Sin(6.283f * 4200 * t) * .04f : 0;
            d[i] = vento * .3f + grilo;
        }
        var clip = AudioClip.Create("noite", d.Length, 1, 22050, false);
        clip.SetData(d, 0);
        fx = gameObject.AddComponent<AudioSource>();
        ambiente = gameObject.AddComponent<AudioSource>();
        ambiente.clip = clip;
        ambiente.loop = true;
        ambiente.Play();
    }

    void Tocar(AudioClip c, Vector3 pos) { if (efeitos) AudioSource.PlayClipAtPoint(c, pos, .7f); }
    void Tocar(AudioClip c, float vol = .6f) { if (efeitos) fx.PlayOneShot(c, vol); }

    void Update()
    {
        if (editando) { ArrastarHud(); return; }
        if (vida <= 0) { if (Input.GetMouseButtonDown(0)) Reiniciar(); return; }
        float dt = Time.deltaTime;
        LerToques();

        var teclas = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        var m = Vector2.ClampMagnitude(mover + teclas, 1);
        var giro = Quaternion.Euler(0, yaw, 0);
        float vel = correr || Input.GetKey(KeyCode.LeftShift) ? 7 : 4;
        jogador.SimpleMove(giro * new Vector3(m.x, 0, m.y) * vel);
        jogador.transform.rotation = giro;

        cadencia -= dt;
        for (int i = 0; i < 3; i++) armas[i].SetActive(i == arma);
        if (Input.GetKeyDown(KeyCode.R)) Recarregar();
        for (int i = 0; i < 3; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Trocar(i);
        if (recarregando && (recarga -= dt) <= 0)
        {
            carga[arma] = arma == 0 ? carga[0] + 1 : pente[arma];
            Tocar(rec[arma]);
            recarga = tempoRec[arma];
            recarregando = carga[arma] < pente[arma];
        }
        if (atirando || Input.GetKey(KeyCode.Space)) Atirar();

        if (!tem[1] && Vector3.Distance(jogador.transform.position, escopeta.transform.position) < 2)
        {
            tem[1] = true; escopeta.SetActive(false); Trocar(1);
        }
        if (m.magnitude > .2f && (tPasso -= dt) <= 0) { Tocar(passo, .3f); tPasso = 2f / vel; }
        if (musica && (faltam > 0 || zumbis.Count > 0) && (tTambor -= dt) <= 0)
        {
            fx.PlayOneShot(tambor, .5f);
            tTambor = Mathf.Max(.4f, 1.2f - onda * .08f);
        }
        if (zumbis.Count > 0 && (tGemido -= dt) <= 0)
        {
            Tocar(gemido, zumbis[Random.Range(0, zumbis.Count)].cc.transform.position);
            tGemido = Random.Range(.8f, 2.5f);
        }

        Ondas(dt);

        var foco = jogador.transform.position + Vector3.up * 1.2f;
        var desejo = foco + giro * new Vector3(.9f, .8f, -4.5f);
        if (Physics.Linecast(foco, desejo, out var h)) desejo = Vector3.Lerp(foco, h.point, .9f);
        cam.transform.position = desejo;
        cam.transform.rotation = Quaternion.Euler(8, yaw, 0);
    }

    void LerToques()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.GetTouch(i);
            var p = t.position;
            int id = t.fingerId;
            if (t.phase == TouchPhase.Began)
            {
                if (Vector2.Distance(p, Pos(0)) < Raio(0) * 1.2f) { dedoTiro = id; ultimoTiro = p; atirando = true; }
                else if (Vector2.Distance(p, Pos(1)) < Raio(1) * 1.2f) Recarregar();
                else if (Vector2.Distance(p, Pos(2)) < Raio(2) * 1.1f) correr = !correr;
                else if (Vector2.Distance(p, Pos(3)) < Raio(3) * 1.2f || p.x < Screen.width * .4f) { dedoMover = id; origemMover = p; }
                else { dedoCam = id; ultimoCam = p; }
            }
            bool fim = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
            if (id == dedoMover)
            {
                mover = fim ? Vector2.zero : Vector2.ClampMagnitude((p - origemMover) / Raio(3), 1);
                if (fim) dedoMover = -1;
            }
            if (id == dedoTiro)
            {
                yaw += (p.x - ultimoTiro.x) / Screen.width * 180;
                ultimoTiro = p;
                if (fim) { dedoTiro = -1; atirando = false; }
            }
            if (id == dedoCam)
            {
                yaw += (p.x - ultimoCam.x) / Screen.width * 180;
                ultimoCam = p;
                if (fim) dedoCam = -1;
            }
        }
    }

    void Trocar(int i) { if (tem[i]) { arma = i; recarregando = false; } }

    void Recarregar()
    {
        if (carga[arma] < pente[arma] && !recarregando) { recarregando = true; recarga = tempoRec[arma]; }
    }

    void Atirar()
    {
        if (cadencia > 0 || (recarregando && arma != 0)) return;
        if (carga[arma] == 0) { Recarregar(); return; }
        recarregando = false;
        carga[arma]--;
        cadencia = ritmo[arma];
        Tocar(tiro[arma]);
        var clarao = new GameObject("Clarao").AddComponent<Light>();
        clarao.transform.position = armas[arma].transform.position + jogador.transform.forward * .7f;
        clarao.color = new Color(1, .7f, .3f);
        clarao.intensity = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null ? 3 : 12;
        clarao.range = 8;
        Destroy(clarao.gameObject, .05f);

        var origem = jogador.transform.position + Vector3.up * .4f;
        var frente = jogador.transform.forward;
        var mira = frente;
        float melhor = 15; // graus da mira assistida
        foreach (var z in zumbis)
        {
            var d = z.cc.transform.position - origem;
            float a = Vector3.Angle(frente, new Vector3(d.x, 0, d.z));
            if (a < melhor && Physics.Raycast(origem, d, out var v) && v.collider == z.cc) { melhor = a; mira = d.normalized; }
        }

        int projeteis = arma == 1 ? 7 : 1;
        for (int n = 0; n < projeteis; n++)
        {
            var dir = arma == 1 ? (mira + Random.insideUnitSphere * .09f).normalized : mira;
            float alcance = arma == 1 ? 18 : 40;
            var fim = origem + dir * alcance;
            if (Physics.Raycast(origem, dir, out var h, alcance))
            {
                fim = h.point;
                var alvo = zumbis.Find(z => z.cc == h.collider);
                if (alvo != null && --alvo.vida <= 0) Matar(alvo);
            }
            var rastro = Bloco((origem + fim) / 2, new Vector3(.03f, .03f, Vector3.Distance(origem, fim)), Color.yellow, null, false);
            rastro.transform.rotation = Quaternion.LookRotation(dir);
            Destroy(rastro, .05f);
        }
    }

    void Matar(Zumbi z)
    {
        zumbis.Remove(z);
        var t = z.cc.transform;
        Tocar(morte, t.position);
        z.cc.enabled = false;
        t.Rotate(-85, 0, 0);
        t.position += Vector3.down * .7f;
        Destroy(t.gameObject, 3);
        pontos += z.chefe ? 500 : 25;
    }

    void Ondas(float dt)
    {
        if (faltam == 0 && zumbis.Count == 0)
        {
            if ((intervalo -= dt) <= 0) { onda++; faltam = 4 + onda * 2; intervalo = 5; if (onda % 5 == 0) CriarChefe(); }
        }
        if (faltam > 0 && zumbis.Count < 15 && (nascer -= dt) <= 0)
        {
            nascer = 1;
            faltam--;
            bool corredor = onda >= 3 && Random.value < .3f;
            var pos = new Vector3(Random.value < .5f ? -16 : 16, 1, Random.Range(-25f, 15f));
            var cc = Personagem("Zumbi", pos, corredor ? new Color(.6f, .2f, .2f) : new Color(.25f, .25f, .35f), true);
            Enfeitar(cc.transform, corredor);
            zumbis.Add(new Zumbi { cc = cc, vida = corredor ? 2 : 3, vel = corredor ? 5 : 2 });
        }
        foreach (var z in zumbis)
        {
            var d = jogador.transform.position - z.cc.transform.position;
            d.y = 0;
            z.espera -= dt;
            if (d != Vector3.zero) z.cc.transform.rotation = Quaternion.LookRotation(d);
            if (d.magnitude > (z.chefe ? 2.1f : 1.2f))
            {
                var dir = d.normalized;
                // desvio simples de obstáculos
                if ((z.cc.collisionFlags & CollisionFlags.Sides) != 0) dir = Quaternion.Euler(0, 70, 0) * dir;
                z.cc.SimpleMove(dir * z.vel);
            }
            else if (z.espera <= 0) { vida -= z.chefe ? 25 : 10; z.espera = 1.2f; Tocar(ataque, z.cc.transform.position); }
        }
    }

    void Enfeitar(Transform t, bool corredor)
    {
        var olho = corredor ? Color.red : Color.yellow;
        for (int x = -1; x <= 1; x += 2)
        {
            var o = Bloco(new Vector3(x * .09f, .82f, .2f), Vector3.one * .07f, olho, t, false).GetComponent<Renderer>().material;
            o.EnableKeyword("_EMISSION");
            o.SetColor("_EmissionColor", olho * 3);
        }
        var sangue = new Color(.3f, .02f, .02f);
        Bloco(new Vector3(Random.Range(-.2f, .2f), Random.Range(0, .35f), .18f), new Vector3(.25f, .3f, .02f), sangue, t, false);
        Bloco(new Vector3(0, .68f, .2f), new Vector3(.18f, .07f, .03f), sangue, t, false);
    }

    void CriarChefe()
    {
        var cc = Personagem("Colosso", new Vector3(-15, 2.4f, 0), new Color(.3f, .22f, .2f), true);
        cc.transform.localScale = Vector3.one * 2.2f;
        Enfeitar(cc.transform, true);
        Bloco(new Vector3(0, .45f, -.05f), new Vector3(1.1f, .45f, .55f), new Color(.4f, .25f, .25f), cc.transform, false, PrimitiveType.Sphere);
        for (int x = -1; x <= 1; x += 2)
            Bloco(new Vector3(x * .42f, .65f, 0), Vector3.one * .38f, new Color(.45f, .3f, .3f), cc.transform, false, PrimitiveType.Sphere);
        int hp = 30 + onda * 2;
        zumbis.Add(new Zumbi { cc = cc, vida = hp, max = hp, vel = 1.8f, chefe = true });
        Tocar(rugido, 1);
    }

    void Reiniciar()
    {
        foreach (var z in zumbis) Destroy(z.cc.gameObject);
        zumbis.Clear();
        vida = 100; arma = 0; tem[1] = tem[2] = false; escopeta.SetActive(true); pente.CopyTo(carga, 0); pontos = onda = faltam = 0; intervalo = 3;
        recarregando = atirando = correr = false;
        dedoMover = dedoTiro = dedoCam = -1;
        mover = Vector2.zero;
        jogador.enabled = false;
        jogador.transform.position = new Vector3(0, 1, -12);
        jogador.enabled = true;
    }

    void Botao(Vector2 p, float raio, string texto)
    {
        GUI.Box(new Rect(p.x - raio, Screen.height - p.y - raio, raio * 2, raio * 2), texto);
    }

    void OnGUI()
    {
        GUI.skin.box.fontSize = GUI.skin.label.fontSize = (int)(4 * U);
        GUI.skin.box.alignment = TextAnchor.MiddleCenter;
        // barra de vida
        var v = Pos(4);
        float l = 24 * U * esc, al = 6 * U * esc;
        var barra = new Rect(v.x - l / 2, Screen.height - v.y - al / 2, l, al);
        GUI.Box(barra, "");
        GUI.color = Color.red;
        GUI.DrawTexture(new Rect(barra.x, barra.y, l * Mathf.Clamp01(vida / 100), al), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(barra, $" VIDA {Mathf.Max(0, (int)vida)}");

        GUI.Label(new Rect(Screen.width / 2 - 25 * U, 2 * U, 50 * U, 8 * U), $"ONDA {onda}   PONTOS {pontos}");
        GUI.Label(new Rect(Screen.width - 25 * U, 2 * U, 25 * U, 8 * U), $"{nomes[arma]}  {carga[arma]}/∞");
        Botao(Pos(0), Raio(0), "ATIRAR");
        Botao(Pos(1), Raio(1), "REC");
        Botao(Pos(2), Raio(2), correr ? "CORRENDO" : "CORRER");
        Botao(dedoMover >= 0 ? origemMover : Pos(3), Raio(3), "MOVER");

        var chefe = zumbis.Find(z => z.chefe);
        if (chefe != null)
        {
            var area = new Rect(Screen.width / 2 - 30 * U, 31 * U, 60 * U, 4 * U);
            GUI.Box(area, "");
            GUI.color = new Color(.7f, 0, .1f);
            GUI.DrawTexture(new Rect(area.x, area.y, area.width * chefe.vida / chefe.max, area.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(area.x, area.yMax, area.width, 7 * U), "COLOSSO");
        }

        GUI.skin.button.fontSize = (int)(3.5f * U);
        if (!editando)
        {
            float bx = Screen.width / 2 - 30 * U;
            for (int i = 0; i < 3; i++)
                if (tem[i] && GUI.Button(new Rect(bx + i * 21 * U, 9 * U, 19 * U, 8 * U), nomes[i])) Trocar(i);
            if (!tem[2] && Vector3.Distance(jogador.transform.position, carroGangue) < 4 &&
                GUI.Button(new Rect(bx, 20 * U, 61 * U, 9 * U), "COMPRAR MINI UZI (1500)") && pontos >= 1500)
            {
                pontos -= 1500; tem[2] = true; Trocar(2);
            }
            if (GUI.Button(new Rect(Screen.width - 25 * U, 21 * U, 22 * U, 8 * U), efeitos ? "EFEITOS ✓" : "EFEITOS ✗"))
            {
                efeitos = !efeitos;
                if (efeitos) ambiente.Play(); else ambiente.Stop();
            }
            if (GUI.Button(new Rect(Screen.width - 25 * U, 31 * U, 22 * U, 8 * U), musica ? "MÚSICA ✓" : "MÚSICA ✗")) musica = !musica;
            if (GUI.Button(new Rect(Screen.width - 25 * U, 11 * U, 22 * U, 8 * U), "AJUSTAR")) Editar(true);
        }
        else
        {
            float x = Screen.width / 2 - 33 * U, y = 30 * U;
            GUI.Box(new Rect(x, y - 10 * U, 66 * U, 8 * U), "Arraste os itens");
            if (GUI.Button(new Rect(x, y, 15 * U, 10 * U), "MENOR")) esc = Mathf.Max(.7f, esc - .1f);
            if (GUI.Button(new Rect(x + 17 * U, y, 15 * U, 10 * U), "MAIOR")) esc = Mathf.Min(1.4f, esc + .1f);
            if (GUI.Button(new Rect(x + 34 * U, y, 15 * U, 10 * U), "PADRÃO")) { padrao.CopyTo(hud, 0); esc = 1; }
            if (GUI.Button(new Rect(x + 51 * U, y, 15 * U, 10 * U), "PRONTO")) Editar(false);
        }
        if (vida <= 0) GUI.Box(new Rect(Screen.width / 2 - 30 * U, 40 * U, 60 * U, 16 * U), "VOCÊ CAIU\ntoque para reiniciar");
    }
}
