using System.Collections.Generic;
using UnityEngine;

public class Game : MonoBehaviour {
  class Gun { public string name, icon; public int price, dmg, mag, ammo, reserve, pellets=1; public float spread, reload; public float rate; public bool owned; }
  Gun[] guns = {
    new Gun{name="Revólver .38",icon="revolver",dmg=40,rate=.45f,mag=6,ammo=6,reserve=30,reload=1.25f,owned=true},
    new Gun{name="Cano duplo",icon="escopeta",dmg=22,rate=.35f,mag=2,ammo=2,reserve=10,reload=2,pellets=8,spread=5},
    new Gun{name="Mini Uzi",icon="miniuzi",price=1500,dmg=14,rate=.07f,mag=32,ammo=32,reserve=96,reload=1.5f,spread=2}};
  GameObject shotgunItem; string msg; float msgUntil;
  void Say(string text,float secs=5) { msg=text; msgUntil=Time.time+secs; }
  class Zombie { public CharacterController cc; public int hp; public float speed,nextGroan,nextAttack,windupEnd,staggerUntil; public ZombieVisual visual; public bool runner,brute,boss,winding; public int variant; }
  class AmmoPickup { public GameObject go; public int amount; }
  List<Zombie> zombies = new List<Zombie>();
  List<AmmoPickup> ammoPickups = new List<AmmoPickup>();
  Dictionary<Collider,Zombie> hitOwners = new Dictionary<Collider,Zombie>();
  AudioSource audioSource, ambienceSource;
  AudioClip shotClip,reloadClip,stepClip,groanClip,ambienceClip;
  float nextStep; int missionKills; string missionText="Elimine os infectados";
  Dictionary<Color,Material> mats = new Dictionary<Color,Material>();
  CharacterController player; Camera cam; Material baseMat; LineRenderer tracer;
  PlayerVisual playerVisual;
  float nextPlayerDamage,damageFlashUntil;
  int gun, points, wave, toSpawn, moveId=-1, lookId=-1;
  float hp=100, yaw, nextShot, nextSpawn, pause=3;
  Vector2 origin, move; bool firing, running, paused;
  int fireId=-1; float pitch=12, reloadEnd;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot() =>
    UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s,m) => new GameObject("Game").AddComponent<Game>();

  GameObject Box(PrimitiveType t, Vector3 p, Vector3 s, Color c, float rx=0) {
    var g = GameObject.CreatePrimitive(t);
    g.transform.position=p; g.transform.localScale=s; g.transform.rotation=Quaternion.Euler(rx,0,0);
    if(!mats.TryGetValue(c,out var m)) mats[c]=m=new Material(baseMat){color=c};
    g.GetComponent<Renderer>().sharedMaterial=m;
    return g;
  }
  void Cube(float x,float y,float z,float w,float h,float d,Color c,float rx=0) =>
    Box(PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),c,rx);

  void Start() {
    Application.targetFrameRate=60; Time.timeScale=1;
    baseMat = Resources.Load<Material>("Base");
    RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Exponential; RenderSettings.fogDensity=.022f;
    RenderSettings.fogColor=new Color(.09f,.11f,.15f);
    RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
    RenderSettings.ambientLight=new Color(.25f,.28f,.38f);
    var moon=new GameObject("Lua").AddComponent<Light>();
    moon.type=LightType.Directional; moon.intensity=.55f; moon.color=new Color(.62f,.7f,1);
    moon.shadows=LightShadows.Soft; moon.shadowStrength=.78f; moon.transform.rotation=Quaternion.Euler(50,30,0);
    QualitySettings.shadowDistance=55; QualitySettings.shadowResolution=ShadowResolution.High; QualitySettings.antiAliasing=2;
    SetupAudio();
    Map();
    player=Actor(Vector3.zero,new Color(.2f,.35f,.7f));
    playerVisual=player.gameObject.AddComponent<PlayerVisual>();
    playerVisual.Initialize(player.transform,baseMat);
    cam=new GameObject("Cam").AddComponent<Camera>();
    cam.tag="MainCamera"; // necessário para Camera.main, skybox e pós-processamento URP
    cam.gameObject.AddComponent<AudioListener>();
    cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=RenderSettings.fogColor;
    tracer=gameObject.AddComponent<LineRenderer>();
    tracer.material=new Material(baseMat){color=Color.yellow}; tracer.widthMultiplier=.05f; tracer.enabled=false;
    shotgunItem=Box(PrimitiveType.Cube,new Vector3(-31,.9f,13),new Vector3(1.4f,.2f,.2f),Color.yellow);
    Destroy(shotgunItem.GetComponent<Collider>()); Lamp(new Vector3(-31,2.5f,13));
    CreateAmmoBox(new Vector3(-8,.5f,7),18); CreateAmmoBox(new Vector3(20,.5f,-16),24); CreateAmmoBox(new Vector3(-28,.5f,-5),18);
    Say("RÁDIO: \"Moradores de Santa Helena do Vale, o prazo para evacuação está terminando.\"",8);
  }

  // enfeite sem colisão
  void Deco(PrimitiveType t,float x,float y,float z,float w,float h,float d,Color c,float rx=0) =>
    Destroy(Box(t,new Vector3(x,y,z),new Vector3(w,h,d),c,rx).GetComponent<Collider>());

  void House(float x,float y,float z,float w,float h,float d,Color trim,int front) {
    Color wall=new Color(.76f,.72f,.64f),roof=new Color(.39f,.16f,.105f);
    Cube(x,y+h/2,z,w,h,d,wall);
    Deco(PrimitiveType.Cube,x,y+h+.18f,z-d*.22f,w+.8f,.28f,d*.62f,roof,-25);
    Deco(PrimitiveType.Cube,x,y+h+.18f,z+d*.22f,w+.8f,.28f,d*.62f,roof,25);
    Deco(PrimitiveType.Cube,x,y+h+.43f,z,w+.35f,.22f,.28f,new Color(.28f,.12f,.08f));
    float f=z+front*(d/2+.07f);
    Deco(PrimitiveType.Cube,x,y+1.05f,f,1.15f,2.1f,.12f,new Color(.24f,.13f,.09f));
    Deco(PrimitiveType.Cube,x,y+1.02f,f+front*.075f,.86f,1.86f,.08f,trim);
    Deco(PrimitiveType.Sphere,x+.29f,y+1f,f+front*.13f,.07f,.07f,.07f,new Color(.78f,.58f,.22f));
    Deco(PrimitiveType.Cube,x,y+.08f,f+front*.28f,1.55f,.16f,.62f,new Color(.43f,.4f,.35f));
    foreach(int side in new[]{-1,1}) {
      float wx=x+side*w*.29f;
      Deco(PrimitiveType.Cube,wx,y+2.05f,f,1.08f,1.25f,.1f,new Color(.13f,.2f,.23f));
      Deco(PrimitiveType.Cube,wx,y+2.05f,f+front*.075f,1.22f,1.4f,.07f,trim);
      Deco(PrimitiveType.Cube,wx,y+2.05f,f+front*.12f,.07f,1.28f,.035f,new Color(.76f,.68f,.52f));
      Deco(PrimitiveType.Cube,wx,y+2.05f,f+front*.12f,1.1f,.07f,.035f,new Color(.76f,.68f,.52f));
      Deco(PrimitiveType.Cube,wx,y+1.34f,f+front*.12f,1.35f,.13f,.32f,wall);
    }
    Deco(PrimitiveType.Cube,x,y+h-.12f,f+front*.07f,w+.12f,.18f,.12f,trim);
    Deco(PrimitiveType.Cube,x,y+.16f,f+front*.05f,w,.22f,.12f,new Color(.43f,.36f,.27f));
    Deco(PrimitiveType.Sphere,x+w*.5f,y+2.58f,f+front*.18f,.22f,.22f,.12f,new Color(1f,.68f,.28f));
  }

  void StreetTree(float x,float z,int variant) {
    float h=variant%3==0?4.8f:3.9f;
    Deco(PrimitiveType.Cylinder,x,h*.43f,z,.48f,h*.86f,.48f,new Color(.25f,.14f,.08f));
    Color leaves=variant%2==0?new Color(.12f,.23f,.12f):new Color(.16f,.27f,.14f);
    Deco(PrimitiveType.Sphere,x,h*.92f,z,3.2f,3f,3f,leaves);
    Deco(PrimitiveType.Sphere,x-.7f,h*.72f,z+.25f,2.1f,2.1f,2.1f,leaves);
    Deco(PrimitiveType.Sphere,x+.72f,h*.74f,z-.25f,2f,2.2f,2f,leaves);
  }

  void RoadMark(float x,float z,float w,float d) =>
    Deco(PrimitiveType.Cube,x,.045f,z,w,.025f,d,new Color(.72f,.68f,.54f));

  void Map() {
    Color dirt=new Color(.17f,.145f,.12f),white=new Color(.82f,.79f,.71f),
      yellow=new Color(.82f,.59f,.18f),blue=new Color(.12f,.23f,.42f),
      green=new Color(.16f,.29f,.17f),red=new Color(.43f,.105f,.08f),
      stone=new Color(.29f,.28f,.26f),asphalt=new Color(.105f,.11f,.115f),
      curb=new Color(.48f,.44f,.37f);
    Color[] cobble={new Color(.34f,.32f,.3f),new Color(.26f,.25f,.24f),new Color(.4f,.36f,.31f)};
    Color[] trims={blue,green,red,yellow};
    Cube(0,-.5f,0,90,1,90,dirt);
    // Ruas asfaltadas com meio-fio e sinalização simples.
    Cube(0,.005f,-26,86,.045f,7.2f,asphalt);
    Cube(0,.04f,-30,86,.12f,.28f,curb);
    Cube(0,.04f,-22,86,.12f,.28f,curb);
    for(float x=-39;x<40;x+=7.2f) RoadMark(x,-26,3.1f,.12f);
    Cube(-38,.005f,0,6.6f,.045f,86,asphalt);
    Cube(-41.35f,.04f,0,.25f,.12f,86,curb);
    Cube(-34.65f,.04f,0,.25f,.12f,86,curb);
    for(float z=-39;z<40;z+=7.2f) RoadMark(-38,z,.12f,3.1f);

    // Praça central de pedra.
    for(float x=-11;x<=11;x+=1.3f) for(float z=-11;z<=14;z+=1.3f)
      Deco(PrimitiveType.Cube,x+Random.Range(-.1f,.1f),.025f,z,1.15f,.09f,1.15f,cobble[Random.Range(0,3)]);
    for(int i=-4;i<=4;i++) RoadMark(i*1.25f,11,.72f,.22f);
    Cube(0,.03f,14.9f,27,.12f,.35f,curb);
    Cube(0,.03f,-12.1f,27,.12f,.35f,curb);

    // Igreja matriz, com portal, rosácea e torres.
    Cube(0,4,20,9,8,9,white);
    Cube(0,1.85f,24.65f,2.3f,3.7f,.28f,new Color(.29f,.12f,.075f));
    Deco(PrimitiveType.Cube,0,3.8f,24.82f,3f,.22f,.24f,yellow);
    Deco(PrimitiveType.Sphere,0,6.5f,24.7f,2.2f,2.2f,.25f,new Color(.22f,.36f,.47f));
    Deco(PrimitiveType.Sphere,0,6.5f,24.86f,1.55f,1.55f,.12f,new Color(.55f,.67f,.69f));
    foreach(int side in new[]{-1,1}) {
      Cube(side*5.8f,5.1f,17.2f,3f,10.2f,3f,white);
      Deco(PrimitiveType.Cube,side*5.8f,10.4f,15.62f,3.25f,.32f,3.25f,yellow);
      Deco(PrimitiveType.Sphere,side*5.8f,12f,17.2f,2.5f,3.1f,2.5f,new Color(.36f,.17f,.11f));
      Deco(PrimitiveType.Cube,side*5.8f,14f,17.2f,.14f,1.3f,.14f,yellow);
      Deco(PrimitiveType.Cube,side*5.8f,14.35f,17.2f,.85f,.13f,.13f,yellow);
      Deco(PrimitiveType.Cube,side*5.8f,6.4f,15.58f,1f,2f,.15f,new Color(.18f,.3f,.39f));
    }
    Deco(PrimitiveType.Cube,0,8.1f,15.4f,9.2f,.35f,.4f,yellow);
    Cube(0,.25f,25.25f,5.5f,.5f,1f,stone);

    // Casario colonial e estabelecimentos.
    for(int i=0;i<3;i++) House(37,0,7+i*7,5,3.7f,5.5f,trims[i],-1);
    for(int i=-3;i<=3;i++) House(i*8.5f,0,-33,7.5f,3.6f+(i&1)*.6f,6,trims[(i+3)%4],1);
    House(-22,0,18,8,4,6,blue,-1);
    House(-31,0,18,8,4,6,green,-1);
    Cube(-27,4.8f,-8,14,.5f,10,stone);
    foreach(int side in new[]{-1,1}) {
      Cube(-27+side*6.2f,2.35f,-8,.5f,4.7f,.5f,white);
      Deco(PrimitiveType.Cube,-27+side*6.2f,4.75f,-8,.7f,.25f,.7f,yellow);
    }
    Deco(PrimitiveType.Cube,-27,5.8f,-8,4.8f,1.2f,.34f,red);
    Deco(PrimitiveType.Cube,-27,5.8f,-7.78f,3.4f,.55f,.08f,white);
    foreach(int x in new[]{-31,-27,-23}) {
      Cube(x,.8f,-5.5f,1f,1.6f,.8f,red);
      Deco(PrimitiveType.Cube,x,1.55f,-5.5f,.8f,.12f,.68f,white);
    }
    House(18,0,-18,7,3.6f,6,green,1);
    House(-17,0,-20,7,3.6f,6,red,1);
    Deco(PrimitiveType.Cube,18,3f,-14.4f,7,.18f,1.4f,green,15);
    Deco(PrimitiveType.Cube,-17,3f,-16.4f,7,.18f,1.4f,red,15);

    // Coreto, bancos e canteiros.
    Cube(-6,.15f,-4,5,.3f,5,stone);
    foreach(int a in new[]{-1,1}) foreach(int b in new[]{-1,1}) {
      Cube(-6+a*2.2f,1.8f,-4+b*2.2f,.2f,3,.2f,white);
      Cube(-6+a*2.2f,.45f,-4+b*2.2f,.65f,.12f,.65f,stone);
    }
    Deco(PrimitiveType.Cube,-6,3.4f,-4,5.4f,.3f,5.4f,green);
    Deco(PrimitiveType.Sphere,-6,4.1f,-4,3.8f,1.4f,3.8f,green);
    foreach(int side in new[]{-1,1}) {
      Cube(side*8,.35f,-4,3.8f,.55f,.55f,new Color(.35f,.21f,.12f));
      Cube(side*8,.62f,-4,3.8f,.12f,.62f,new Color(.4f,.27f,.16f));
    }

    Car(14,-24,Color.black); Car(6,-18,red); Car(-13,6,blue); Car(15,4,white);
    for(int i=0;i<22;i++) {
      float a=i*Mathf.PI*2/22f;
      StreetTree(Mathf.Cos(a)*41f,Mathf.Sin(a)*41f,i);
    }
    foreach(int x in new[]{-11,11}) foreach(int z in new[]{-11,11}) {
      Cube(x,2,z,.18f,4,.18f,stone); Lamp(new Vector3(x,4.15f,z));
    }
    for(int i=0;i<7;i++) {
      float x=-34+i*10.5f;
      Deco(PrimitiveType.Cube,x,.22f,-31.5f,Random.Range(.35f,.8f),.35f,Random.Range(.3f,.7f),stone,Random.Range(-18,18));
    }
    Cube(0,1.65f,42.4f,12,3.3f,.45f,new Color(.25f,.22f,.17f));
    Deco(PrimitiveType.Cube,0,1.65f,42.68f,11.2f,2.65f,.12f,new Color(.12f,.19f,.17f));
    var sign=new GameObject("Placa Santa Helena do Vale");
    sign.transform.position=new Vector3(0,2f,42.78f);
    var signText=sign.AddComponent<TextMesh>();
    signText.text="SANTA HELENA DO VALE"; signText.characterSize=.35f;
    signText.fontSize=48; signText.anchor=TextAnchor.MiddleCenter;
    signText.alignment=TextAlignment.Center; signText.color=new Color(.9f,.79f,.52f);

    foreach(int side in new[]{-1,1}) {
      Box(PrimitiveType.Cube,new Vector3(side*44,3,0),new Vector3(1,8,90),stone).GetComponent<Renderer>().enabled=false;
      Box(PrimitiveType.Cube,new Vector3(0,3,side*44),new Vector3(90,8,1),stone).GetComponent<Renderer>().enabled=false;
    }
  }

  void Car(float x,float z,Color c) {
    Cube(x,.78f,z,4,.85f,2,c);
    Deco(PrimitiveType.Cube,x-.25f,1.42f,z,2.1f,.62f,1.78f,c);
    Deco(PrimitiveType.Cube,x-.25f,1.48f,z+1.01f,1.65f,.48f,.07f,new Color(.12f,.18f,.2f));
    Deco(PrimitiveType.Cube,x-.25f,1.48f,z-.94f,1.65f,.48f,.07f,new Color(.12f,.18f,.2f));
    foreach(int a in new[]{-1,1}) foreach(int b in new[]{-1,1}) {
      Deco(PrimitiveType.Cylinder,x+a*1.28f,.43f,z+b*.92f,.76f,.3f,.76f,Color.black,90);
      Deco(PrimitiveType.Sphere,x+a*1.98f,1f,z+b*.62f,.16f,.18f,.24f,a<0?new Color(.85f,.72f,.42f):new Color(.42f,.045f,.025f));
    }
    Deco(PrimitiveType.Cube,x,1.02f,z+1.08f,3.6f,.18f,.16f,new Color(.29f,.28f,.26f));
  }
  void Lamp(Vector3 p) {
    Deco(PrimitiveType.Cylinder,p.x,p.y-.18f,p.z,.16f,.34f,.16f,new Color(.25f,.23f,.2f));
    Deco(PrimitiveType.Sphere,p.x,p.y,p.z,.32f,.22f,.32f,new Color(1f,.72f,.38f));
    var l=new GameObject("Luz de poste").AddComponent<Light>();
    l.type=LightType.Point; l.range=11; l.intensity=2.4f;
    l.shadows=LightShadows.None; l.color=new Color(1f,.69f,.39f); l.transform.position=p;
  }

  void SetupAudio() {
    audioSource=gameObject.AddComponent<AudioSource>(); audioSource.playOnAwake=false;
    shotClip=MakeClip("Tiro",110,.12f,.55f,true); reloadClip=MakeClip("Recarga",380,.2f,.22f,false);
    stepClip=MakeClip("Passos",65,.1f,.2f,true); groanClip=MakeClip("Gemido",48,.7f,.3f,true);
    ambienceClip=MakeClip("Noite",38,3f,.1f,true);
    ambienceSource=gameObject.AddComponent<AudioSource>(); ambienceSource.clip=ambienceClip;
    ambienceSource.loop=true; ambienceSource.volume=.2f; ambienceSource.Play();
  }
  AudioClip MakeClip(string name,float frequency,float duration,float volume,bool noise) {
    int rate=22050,count=Mathf.CeilToInt(rate*duration); float[] data=new float[count];
    for(int i=0;i<count;i++) { float t=i/(float)rate; float env=Mathf.Clamp01(Mathf.Min(t*30,(duration-t)*10));
      float v=Mathf.Sin(2*Mathf.PI*frequency*t); if(noise) v=v*.4f+(Random.value*2-1)*.6f; data[i]=v*env*volume; }
    var clip=AudioClip.Create(name,count,1,rate,false); clip.SetData(data,0); return clip;
  }
  void Play(AudioClip clip,float volume=1) { if(audioSource && clip) audioSource.PlayOneShot(clip,volume); }
  void CreateAmmoBox(Vector3 p,int amount) {
    var box=Box(PrimitiveType.Cube,p,new Vector3(.65f,.48f,.55f),new Color(.68f,.38f,.12f)); box.name="Caixa de munição";
    ammoPickups.Add(new AmmoPickup{go=box,amount=amount});
  }
  void Pickups() {
    for(int i=ammoPickups.Count-1;i>=0;i--) {
      var item=ammoPickups[i]; if(!item.go) { ammoPickups.RemoveAt(i); continue; }
      item.go.transform.Rotate(0,45*Time.deltaTime,0);
      if(Vector3.Distance(player.transform.position,item.go.transform.position)<1.8f) {
        var w=guns[gun]; int n=Mathf.Min(item.amount,w.mag*5-w.reserve);
        if(n>0) { w.reserve+=n; Say("Munição coletada: +"+n); Play(reloadClip,.5f); Destroy(item.go); ammoPickups.RemoveAt(i); }
      }
    }
  }

  CharacterController Actor(Vector3 p,Color c) {
    var actor=new GameObject("Actor"); actor.transform.position=p;
    var cc=actor.AddComponent<CharacterController>();
    cc.height=2f; cc.radius=.42f; cc.center=Vector3.up;
    cc.slopeLimit=50; cc.stepOffset=.35f;
    return cc;
  }

  void Update() {
    if(hp<=0 || paused) return;
    Touches();
    yaw += Input.GetAxis("Horizontal")*(Application.isEditor?120*Time.deltaTime:0);
    if(Application.isEditor) { move.y=Input.GetAxis("Vertical"); firing=Input.GetKey(KeyCode.Space); }
    var rot=Quaternion.Euler(0,yaw,0);
    player.transform.rotation=rot;
    player.SimpleMove(rot*new Vector3(move.x,0,move.y)*(running?9:5));
    var w=guns[gun];
    if(reloadEnd>0 && Time.time>=reloadEnd) { int n=Mathf.Min(w.mag-w.ammo,w.reserve); w.ammo+=n; w.reserve-=n; reloadEnd=0; }
    Find(); Pickups(); Waves(); Zombies();
    if(playerVisual) playerVisual.Animate(Time.time,move.magnitude,running);
    if(playerVisual) playerVisual.Animate(Time.time,move.magnitude,running);
    if((move.sqrMagnitude>.12f || running) && Time.time>nextStep) { nextStep=Time.time+(running?.3f:.5f); Play(stepClip,running?1:.55f); }
    tracer.enabled &= Time.time<nextShot-guns[gun].rate*.5f;
    if(firing && reloadEnd==0 && w.ammo>0 && Time.time>=nextShot) Shoot();
    else if(firing && w.ammo==0) StartReload();
  }
  void LateUpdate() {
    var head=player.transform.position+Vector3.up*1.4f;
    var want=head+Quaternion.Euler(pitch,yaw,0)*new Vector3(.8f,.3f,-5);
    if(Physics.Linecast(head,want,out var h)) want=h.point+h.normal*.2f;
    cam.transform.position=want; cam.transform.rotation=Quaternion.Euler(pitch,yaw,0);
  }

  // tela de 390 de altura, igual ao desenho
  float S => Screen.height/390f;
  float W => Screen.width/S;
  Rect Stick => new Rect(40,238,128,128);
  Rect Run => new Rect(184,226,68,68);
  Rect Fire => new Rect(W-136,254,112,112);
  Rect Reload => new Rect(W-222,298,68,68);
  Rect Pause => new Rect(W-68,14,48,48);
  Rect Shop(int i) => new Rect(W/2-160+i*110,12,100,48);

  void Touches() {
    foreach(var t in Input.touches) {
      var p=new Vector2(t.position.x,Screen.height-t.position.y)/S;
      bool end=t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled;
      if(t.phase==TouchPhase.Began) {
        if(Pause.Contains(p)) { paused=true; Time.timeScale=0; Release(); return; }
        int shop=-1; for(int i=0;i<3;i++) if(Shop(i).Contains(p)) shop=i;
        if(shop>=0) Pick(shop);
        else if(Run.Contains(p)) running=!running;
        else if(Reload.Contains(p)) StartReload();
        else if(Fire.Contains(p)) fireId=t.fingerId;
        else if(p.x<W*.4f) { moveId=t.fingerId; origin=t.position; }
        else lookId=t.fingerId;
      }
      if(t.fingerId==moveId) move=end?Vector2.zero:Vector2.ClampMagnitude((t.position-origin)/(50*S),1);
      if(t.fingerId==lookId || t.fingerId==fireId) {
        yaw+=t.deltaPosition.x/S*.25f;
        pitch=Mathf.Clamp(pitch-t.deltaPosition.y/S*.15f,-15,35);
      }
      if(end) { if(t.fingerId==moveId) moveId=-1; if(t.fingerId==lookId) lookId=-1; if(t.fingerId==fireId) fireId=-1; }
    }
    firing=fireId>=0;
  }
  void Release() { moveId=lookId=fireId=-1; move=Vector2.zero; firing=false; }
  void StartReload() { var w=guns[gun]; if(reloadEnd==0 && w.ammo<w.mag && w.reserve>0) { reloadEnd=Time.time+w.reload; Play(reloadClip,.5f); } else if(w.reserve==0 && w.ammo==0) Say("Sem munição! Procure caixas pelo mapa.",2); }
  void Pick(int i) {
    if(!guns[i].owned) return;
    if(gun!=i) reloadEnd=0;
    gun=i;
  }
  void Find() {
    var pos=player.transform.position;
    if(!guns[1].owned && Vector3.Distance(pos,new Vector3(-31,1,13))<2.5f) {
      guns[1].owned=true; Destroy(shotgunItem); Say("Você achou uma escopeta de cano duplo.");
    }
    if(!guns[2].owned && Vector3.Distance(pos,new Vector3(14,1,-24))<3.5f) {
      if(points>=guns[2].price) { points-=guns[2].price; guns[2].owned=true; Say("Mini Uzi comprada no carro da gangue."); }
      else Say("Carro da gangue: a Mini Uzi custa 1500 pontos.",2);
    }
  }

  void Waves() {
    if(toSpawn==0 && zombies.Count==0) {
      pause-=Time.deltaTime;
      if(pause<=0) { wave++; toSpawn=4+wave*3; pause=5; }
    }
    if(toSpawn>0 && zombies.Count<25 && Time.time>nextSpawn) {
      nextSpawn=Time.time+.6f; toSpawn--;
      Vector3[] spots={new Vector3(-40,0,30),new Vector3(-40,0,-24),new Vector3(20,0,-24),new Vector3(12,0,38),new Vector3(28,4,20)};
      bool boss=wave>=5 && wave%5==0 && toSpawn==4+wave*3-1;
      bool runner=!boss && wave>=3 && Random.value<.27f;
      bool brute=!boss && !runner && wave>=4 && Random.value<.22f;
      var root=Actor(spots[Random.Range(0,spots.Length)],Color.clear);
      int variant=Random.Range(0,4);
      var visual=root.gameObject.AddComponent<ZombieVisual>();
      visual.Initialize(root.transform,boss,brute,runner,baseMat,variant);
      var z=new Zombie{cc=root,visual=visual,hp=boss?650:brute?190:runner?42:60,
        speed=boss?1.55f:brute?1.2f:runner?5.7f:Mathf.Min(1.85f+wave*.13f,3.2f),
        boss=boss,brute=brute,runner=runner,variant=variant,
        nextGroan=Time.time+Random.Range(4f,9f),
        nextAttack=Time.time+Random.Range(.45f,1.2f)};
      foreach(var hit in visual.Hitboxes) if(hit) hitOwners[hit]=z;
      zombies.Add(z); if(boss) Say("ALERTA: UM TANQUE INFECTADO ESTÁ CHEGANDO!",5);
    }
  }
  void TakePlayerDamage(int amount) {
    if(hp<=0 || Time.time<nextPlayerDamage) return;
    hp=Mathf.Max(0,hp-amount);
    nextPlayerDamage=Time.time+.58f;
    damageFlashUntil=Time.time+.24f;
    if(playerVisual) playerVisual.ReactToHit();
  }

  void Zombies() {
    for(int i=zombies.Count-1;i>=0;i--) {
      var z=zombies[i];
      if(!z.cc) { zombies.RemoveAt(i); continue; }
      Vector3 delta=player.transform.position-z.cc.transform.position;
      Vector3 flat=new Vector3(delta.x,0,delta.z);
      float distance=flat.magnitude;
      Vector3 toward=distance>.001f?flat/distance:Vector3.forward;
      float range=z.boss?2.35f:z.brute?1.9f:z.runner?1.55f:1.65f;
      z.cc.transform.forward=toward;

      if(Time.time<z.staggerUntil && !z.boss && !z.brute) z.cc.SimpleMove(Vector3.zero);
      else if(distance>range) {
        z.winding=false; z.visual.SetAttacking(false);
        z.cc.SimpleMove(toward*z.speed);
      } else {
        z.cc.SimpleMove(Vector3.zero);
        if(!z.winding && Time.time>=z.nextAttack) {
          z.winding=true;
          float windup=z.boss ? .95f : z.brute ? .82f : z.runner ? .32f : .58f;
          z.windupEnd=Time.time+windup;
          z.visual.SetAttacking(true);
        }
        if(z.winding && Time.time>=z.windupEnd) {
          z.winding=false; z.visual.SetAttacking(false);
          z.nextAttack=Time.time+(z.boss?2.25f:z.brute?1.75f:z.runner?1.3f:1.55f);
          if(distance<=range+.28f) TakePlayerDamage(z.boss?24:z.brute?18:z.runner?9:8);
        }
      }
      z.visual.Animate(Time.time,z.speed,z.winding);
      if(Time.time>z.nextGroan) {
        z.nextGroan=Time.time+Random.Range(5f,11f);
        Play(groanClip,z.boss?.9f:.5f);
      }
    }
  }

  void KillZombie(Zombie z) {
    if(z==null || !z.cc) return;
    Vector3 dropPosition=z.cc.transform.position+Vector3.up*.25f;
    foreach(var hit in z.visual.Hitboxes) if(hit) hitOwners.Remove(hit);
    zombies.Remove(z);
    points+=z.boss?250:z.brute?60:25; missionKills++;
    z.cc.enabled=false; Destroy(z.cc.gameObject);
    if(Random.value<(z.boss?.9f:.28f)) CreateAmmoBox(dropPosition,Random.Range(10,25));
    if(z.boss) Say("CHEFE ELIMINADO! +250 PONTOS",4);
  }

  void DamageZombie(Zombie z,Collider hit,float baseDamage,float distance) {
    if(z==null || !z.cc || z.hp<=0) return;
    float multiplier=z.visual?z.visual.DamageMultiplier(hit):1f;
    float falloff=Mathf.Lerp(1f,.72f,Mathf.Clamp01(distance/50f));
    int damage=Mathf.Max(1,Mathf.RoundToInt(baseDamage*multiplier*falloff));
    z.hp-=damage;
    if(z.visual) z.visual.ReactToHit();
    z.staggerUntil=Time.time+(z.boss?.04f:z.brute?.07f:.16f);
    if(multiplier>=2f && z.hp>0) Say("TIRO NA CABEÇA!",.7f);
    if(z.hp<=0) KillZombie(z);
  }

  void Shoot() {
    var weapon=guns[gun];
    if(weapon.ammo<=0) { StartReload(); return; }
    nextShot=Time.time+weapon.rate;
    Play(shotClip,gun==1?1.2f:1f);
    weapon.ammo--; if(weapon.ammo<=0) StartReload();

    // O tiro segue o retículo; sem puxar a mira para o inimigo mais próximo.
    Vector3 view=cam.transform.forward,aimPoint=cam.transform.position+view*55f;
    if(Physics.Raycast(cam.transform.position,view,out var cameraHit,55f,
      Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) aimPoint=cameraHit.point;
    Vector3 muzzle=player.transform.position+Vector3.up*1.32f+player.transform.forward*.28f;
    Vector3 baseDirection=(aimPoint-muzzle).normalized,tracerEnd=muzzle+baseDirection*55f;

    for(int pellet=0;pellet<weapon.pellets;pellet++) {
      Vector3 direction=Quaternion.Euler(Random.Range(-weapon.spread,weapon.spread),
        Random.Range(-weapon.spread,weapon.spread),0)*baseDirection;
      var hits=Physics.RaycastAll(muzzle,direction,55f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
      System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
      foreach(var hit in hits) {
        if(!hit.collider || hit.collider==player) continue;
        tracerEnd=hit.point;
        if(hitOwners.TryGetValue(hit.collider,out var target)) {
          DamageZombie(target,hit.collider,weapon.dmg,hit.distance); break;
        }
        if(!hit.collider.isTrigger) break;
      }
    }
    tracer.enabled=true;
    tracer.SetPosition(0,muzzle+player.transform.forward*.35f);
    tracer.SetPosition(1,tracerEnd);
  }

  void FillRect(Rect r,Color color) {
    var previous=GUI.color;
    GUI.color=color;
    GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill);
    GUI.color=previous;
  }
  void Button(Rect r,string text,Color c,float round=12) {
    var previous=GUI.color;
    GUI.color=c;
    GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill);
    GUI.color=previous;
    GUI.Label(r,text);
  }
  void OnGUI() {
    GUI.matrix=Matrix4x4.Scale(new Vector3(S,S,1));
    GUI.skin.label.fontSize=GUI.skin.button.fontSize=14; GUI.skin.label.wordWrap=true;
    GUI.skin.label.alignment=TextAnchor.MiddleCenter;
    Color dark=new Color(0,0,0,.55f), on=new Color(.8f,.5f,.1f,.8f);
    Button(new Rect(16,14,190,58),"",dark);
    GUI.Label(new Rect(25,16,170,20),$"♥ {Mathf.Max(0,hp):0}/100   ONDA {wave}");
    FillRect(new Rect(26,42,158,12),new Color(.2f,.05f,.05f));
    FillRect(new Rect(26,42,158*Mathf.Clamp01(hp/100f),12),new Color(.75f,.12f,.1f));
    Button(new Rect(W-188,72,172,54),"",dark);
    GUI.Label(new Rect(W-184,74,164,20),missionText);
    GUI.Label(new Rect(W-184,96,164,22),$"☠ {missionKills} / {10+wave*3}");
    FillRect(new Rect(W-178,120,152,7),new Color(.15f,.15f,.15f));
    FillRect(new Rect(W-178,120,152*Mathf.Clamp01(missionKills/(float)(10+wave*3)),7),new Color(.85f,.55f,.12f));
    for(int i=0;i<3;i++) {
      var g=guns[i]; var r=Shop(i);
      Button(r,"",i==gun?on:dark);
      var icon=Resources.Load<Texture2D>("Icons/"+g.icon);
      if(icon) GUI.DrawTexture(r,icon,ScaleMode.ScaleToFit);
      GUI.Label(r,g.owned?g.name:i==1?"Procure nos\ncasarões":"Carro da\ngangue: 1500");
    }
    Button(Pause,"II",dark);
    Button(Stick,"",new Color(1,1,1,.1f),64);
    Button(new Rect(76+move.x*36,274-move.y*36,56,56),"ANDAR",new Color(1,1,1,.3f),28);
    Button(Run,"➤  CORRER",running?on:dark,34);
    Button(Fire,"◉\nATIRAR",new Color(.75f,.15f,.1f,.85f),56);
    Button(Reload,reloadEnd>0?"…":"↻  RECARGA",dark,34);
    Button(new Rect(W-116,148,92,44),$"▣ {guns[gun].ammo} / {guns[gun].reserve}",dark);
    GUI.Label(new Rect(W/2-20,Screen.height/S/2-20,40,40),"+");
    if(Time.time<damageFlashUntil) {
      float alpha=.18f*Mathf.Clamp01((damageFlashUntil-Time.time)/.24f);
      FillRect(new Rect(0,0,W,Screen.height/S),new Color(.65f,.02f,.02f,alpha));
    }
    if(Time.time<damageFlashUntil) {
      float alpha=.18f*Mathf.Clamp01((damageFlashUntil-Time.time)/.24f);
      FillRect(new Rect(0,0,W,Screen.height/S),new Color(.65f,.02f,.02f,alpha));
    }
    if(Time.time<msgUntil) Button(new Rect(W/2-220,68,440,40),msg,dark);
    var mid=new Rect(W/2-160,150,320,70);
    if(paused && GUI.Button(mid,"Continuar")) { paused=false; Time.timeScale=1; }
    if(hp<=0 && GUI.Button(mid,$"Você caiu na onda {wave}. Jogar de novo")) UnityEngine.SceneManagement.SceneManager.LoadScene(0);
  }
}
