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
  class Zombie { public CharacterController cc; public int hp; public float speed,nextHit,nextGroan; public ZombieVisual visual; public bool runner,brute,boss; }
  class AmmoPickup { public GameObject go; public int amount; }
  List<Zombie> zombies = new List<Zombie>();
  List<AmmoPickup> ammoPickups = new List<AmmoPickup>();
  Dictionary<Collider,Zombie> hitOwners = new Dictionary<Collider,Zombie>();
  AudioSource audioSource, ambienceSource;
  AudioClip shotClip,reloadClip,stepClip,groanClip,ambienceClip;
  float nextStep; int missionKills; string missionText="Elimine os infectados";
  Dictionary<Color,Material> mats = new Dictionary<Color,Material>();
  CharacterController player; Camera cam; Material baseMat; LineRenderer tracer;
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
    player=Actor(Vector3.up, new Color(.2f,.35f,.7f));
    cam=new GameObject("Cam").AddComponent<Camera>();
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

  // casarão colonial: parede branca, telhado de duas águas, porta e janelas coloridas
  void House(float x,float y,float z,float w,float h,float d,Color trim,int front) {
    Color wall=new Color(.82f,.8f,.73f), tile=new Color(.5f,.22f,.12f);
    Cube(x,y+h/2,z, w,h,d, wall);
    foreach(int s in new[]{-1,1}) Deco(PrimitiveType.Cube,x,y+h+d*.14f,z+s*d*.25f, w+.6f,.25f,d*.65f, tile, s*30);
    float f=z+front*(d/2+.05f);
    Deco(PrimitiveType.Cube,x,y+1.2f,f, 1.2f,2.4f,.1f, trim);
    foreach(int s in new[]{-1,1}) Deco(PrimitiveType.Cube,x+s*w*.3f,y+2,f, 1.1f,1.5f,.1f, trim);
    Deco(PrimitiveType.Cube,x,y+.3f,f, w,.6f,.08f, trim);
  }

  void Map() {
    Color dirt=new Color(.2f,.16f,.13f), white=new Color(.85f,.83f,.76f), yellow=new Color(.85f,.62f,.12f),
      blue=new Color(.12f,.24f,.48f), green=new Color(.1f,.3f,.18f), red=new Color(.5f,.1f,.08f),
      tile=new Color(.5f,.22f,.12f), leaf=new Color(.07f,.18f,.1f), stone=new Color(.3f,.29f,.28f);
    Color[] cobble={new Color(.34f,.32f,.3f),new Color(.26f,.25f,.25f),new Color(.4f,.36f,.31f)}, trims={blue,green,red,yellow};
    Cube(0,-.5f,0, 90,1,90, dirt);
    // calçamento pé de moleque: praça e ladeira
    for(float x=-11;x<=11;x+=1.3f) for(float z=-11;z<=14;z+=1.3f)
      Deco(PrimitiveType.Cube,x+Random.Range(-.1f,.1f),.01f,z, 1.15f,.08f,1.15f, cobble[Random.Range(0,3)]);
    // matriz: fachada branca e amarela, duas torres com cúpula
    Cube(0,4,20, 9,8,9, white); House(0,0,28,8,6,7,blue,1);
    foreach(int s in new[]{-1,1}) {
      Cube(s*6,5.5f,17, 3.2f,11,3.2f, white);
      foreach(int e in new[]{-1,1}) Deco(PrimitiveType.Cube,s*6+e*1.6f,5.5f,15.35f, .35f,11,.2f, yellow);
      Deco(PrimitiveType.Cube,s*6,11,17, 3.6f,.4f,3.6f, yellow);
      Deco(PrimitiveType.Sphere,s*6,11.6f,17, 2.8f,3,2.8f, yellow);
      Deco(PrimitiveType.Cube,s*6,13.6f,17, .12f,1.4f,.12f, yellow);
      Deco(PrimitiveType.Cube,s*2,5.5f,15.4f, 1.2f,1.8f,.15f, blue);
    }
    Deco(PrimitiveType.Cube,0,8.1f,15.5f, 9,.4f,.3f, yellow);
    Deco(PrimitiveType.Sphere,0,8.2f,15.8f, 5,4,.6f, white);
    Deco(PrimitiveType.Cube,0,1.9f,15.4f, 2.4f,3.8f,.2f, red);
    Deco(PrimitiveType.Cube,0,11,16, .2f,1.8f,.2f, yellow); Deco(PrimitiveType.Cube,0,11.3f,16, 1,.2f,.2f, yellow);
    // ladeira de pedra até a rua de cima
    Cube(28,1.85f,-4, 10,.4f,16.5f, stone, -14);
    Cube(28,2,14, 10,4,20.4f, stone);
    for(float x=23.6f;x<33;x+=1.25f) for(float z=-11.4f;z<3.6f;z+=1.25f)
      Deco(PrimitiveType.Cube,x,.08f+(z+12)*.25f,z, 1.1f,.1f,1.15f, cobble[Random.Range(0,3)], -14);
    // casario
    for(int i=0;i<3;i++) House(37,4,7+i*7, 5,3.6f,5.5f, trims[i], -1);
    for(int i=-3;i<=3;i++) House(i*8.5f,0,-33, 7.5f,3.6f+(i&1)*.6f,6, trims[(i+3)%4], 1);
    foreach(int i in new[]{0,1}) House(-22-i*9,0,18, 8,4,6, trims[i], -1);
    // posto na neblina: cobertura com faixa de luz e letreiro vermelho
    Cube(-27,4.8f,-8, 14,.5f,10, stone);
    foreach(int s in new[]{-1,1}) Deco(PrimitiveType.Cube,-27,4.8f,-8+s*5.05f, 14,.2f,.1f, Color.white);
    foreach(int x in new[]{-32,-22}) Cube(x,2.3f,-8, .5f,4.6f,.5f, white);
    foreach(int x in new[]{-30,-24}) Cube(x,.9f,-8, 1,1.8f,.7f, red);
    Deco(PrimitiveType.Cube,-27,5.8f,-8, 4,1.2f,.3f, Color.red);
    Lamp(new Vector3(-30,4.2f,-8)); Lamp(new Vector3(-24,4.2f,-8));
    // postes da praça
    foreach(int x in new[]{-11,11}) foreach(int z in new[]{-11,11}) { Cube(x,2,z, .2f,4,.2f, stone); Lamp(new Vector3(x,4.2f,z)); }
    // mata e serras ao fundo
    for(int i=0;i<28;i++) {
      float a=i*Mathf.PI*2/28, cx=Mathf.Cos(a), cz=Mathf.Sin(a);
      Deco(PrimitiveType.Sphere,cx*43,3,cz*43, 7,Random.Range(6,10),7, leaf);
      if(i%3==0) Deco(PrimitiveType.Sphere,cx*70,0,cz*70, 40,Random.Range(20,34),40, leaf);
    }
    // coreto
    Cube(-6,.15f,-4, 5,.3f,5, stone);
    foreach(int a in new[]{-1,1}) foreach(int b in new[]{-1,1}) Cube(-6+a*2.2f,1.8f,-4+b*2.2f, .2f,3,.2f, white);
    Deco(PrimitiveType.Cube,-6,3.4f,-4, 5.4f,.3f,5.4f, green);
    Deco(PrimitiveType.Sphere,-6,3.7f,-4, 3.5f,1.6f,3.5f, green);
    // mercadinho e bar, com toldo
    House(18,0,-18, 7,3.6f,6, green,1); Deco(PrimitiveType.Cube,18,2.9f,-14.4f, 7,.15f,1.4f, green, 15);
    House(-17,0,-20, 7,3.6f,6, red,1); Deco(PrimitiveType.Cube,-17,2.9f,-16.4f, 7,.15f,1.4f, red, 15);
    // veículos abandonados (o preto é o da gangue)
    Car(14,-24,Color.black); Car(6,-18,red); Car(-13,6,blue); Car(15,4,white);
    // limites invisíveis
    foreach(int s in new[]{-1,1}) {
      Box(PrimitiveType.Cube,new Vector3(s*44,3,0),new Vector3(1,8,90),stone).GetComponent<Renderer>().enabled=false;
      Box(PrimitiveType.Cube,new Vector3(0,3,s*44),new Vector3(90,8,1),stone).GetComponent<Renderer>().enabled=false;
    }
  }
  void Car(float x,float z,Color c) {
    Cube(x,.8f,z, 4,.9f,2, c); Deco(PrimitiveType.Cube,x-.3f,1.55f,z, 2,.7f,1.9f, c);
    foreach(int a in new[]{-1,1}) foreach(int b in new[]{-1,1}) Deco(PrimitiveType.Sphere,x+a*1.3f,.4f,z+b, .8f,.8f,.4f, Color.black);
  }
  void Lamp(Vector3 p) {
    var l=new GameObject("Poste").AddComponent<Light>();
    l.type=LightType.Point; l.range=14; l.intensity=4; l.color=new Color(1,.7f,.35f); l.transform.position=p;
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

  CharacterController Actor(Vector3 p, Color c) {
    var g=Box(PrimitiveType.Capsule,p,Vector3.one,c);
    Destroy(g.GetComponent<Collider>());
    var cc=g.AddComponent<CharacterController>(); cc.slopeLimit=50; cc.stepOffset=.4f;
    var face=Box(PrimitiveType.Cube,p+new Vector3(0,.5f,.45f),new Vector3(.5f,.2f,.2f),Color.black);
    Destroy(face.GetComponent<Collider>()); face.transform.parent=g.transform;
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
      Vector3[] spots={new Vector3(-40,1,30),new Vector3(-40,1,-24),new Vector3(20,1,-24),new Vector3(12,1,38),new Vector3(28,5,20)};
      bool boss=wave>=5 && wave%5==0 && toSpawn==4+wave*3-1;
      bool runner=!boss && wave>=3 && Random.value<.27f;
      bool brute=!boss && !runner && wave>=4 && Random.value<.22f;
      var root=Actor(spots[Random.Range(0,spots.Length)],Color.clear);
      var visual=root.gameObject.AddComponent<ZombieVisual>(); visual.Initialize(root.transform,boss,brute,runner,baseMat);
      var z=new Zombie{cc=root,visual=visual,hp=boss?650:brute?150:runner?35:60,
        speed=boss?1.65f:brute?1.35f:runner?6.4f:Mathf.Min(2.15f+wave*.18f,4.2f),
        boss=boss,brute=brute,runner=runner,nextGroan=Time.time+Random.Range(4f,9f)};
      foreach(var hit in visual.Hitboxes) if(hit) hitOwners[hit]=z;
      zombies.Add(z); if(boss) Say("ALERTA: UM TANQUE INFECTADO ESTÁ CHEGANDO!",5);
    }
  }
  void Zombies() {
    for(int i=zombies.Count-1;i>=0;i--) {
      var z=zombies[i]; if(!z.cc) { zombies.RemoveAt(i); continue; }
      var d=player.transform.position-z.cc.transform.position; var flat=new Vector3(d.x,0,d.z).normalized;
      if((z.cc.collisionFlags&CollisionFlags.Sides)!=0) flat=(flat+Vector3.Cross(Vector3.up,flat)).normalized;
      z.cc.transform.forward=flat==Vector3.zero?Vector3.forward:flat; z.cc.SimpleMove(flat*z.speed);
      z.visual.Animate(Time.time,z.speed);
      if(Time.time>z.nextGroan) { z.nextGroan=Time.time+Random.Range(5f,11f); Play(groanClip,z.boss?.9f:.5f); }
      if(d.magnitude<(z.boss?2.1f:1.5f) && Time.time>z.nextHit) { z.nextHit=Time.time+1; hp-=z.boss?22:z.brute?16:10; }
    }
  }
  void Shoot() {
    var g=guns[gun]; nextShot=Time.time+g.rate; Play(shotClip,gun==1?1.2f:1f);
    var from=player.transform.position+Vector3.up*.4f;
    g.ammo--; if(g.ammo<=0) StartReload();
    var view=cam.transform.forward;
    var aim=cam.transform.position+view*50;
    if(Physics.Raycast(cam.transform.position,view,out var c,50)) aim=c.point;
    var dir=(aim-from).normalized; float best=8;
    var flat=new Vector3(view.x,0,view.z);
    foreach(var z in zombies) {   // mira assistida
      var d=z.cc.transform.position-from;
      float a=Vector3.Angle(flat,new Vector3(z.cc.transform.position.x-cam.transform.position.x,0,z.cc.transform.position.z-cam.transform.position.z));
      if(a<best) { best=a; dir=d.normalized; }
    }
    for(int i=0;i<g.pellets;i++) {
      var d=Quaternion.Euler(Random.Range(-g.spread,g.spread),Random.Range(-g.spread,g.spread),0)*dir;
      var end=from+d*50;
      if(Physics.Raycast(from,d,out var h,50)) {
        end=h.point;
        Zombie z; hitOwners.TryGetValue(h.collider,out z);
        if(z!=null && z.cc && (z.hp-=g.dmg)<=0) {
          points+=z.boss?250:z.brute?60:25; missionKills++;
          foreach(var hit in z.visual.Hitboxes) if(hit) hitOwners.Remove(hit);
          zombies.Remove(z); z.cc.enabled=false; Destroy(z.cc.gameObject);
          if(Random.value<(z.boss?.9f:.28f)) CreateAmmoBox(z.cc.transform.position+Vector3.up*.25f,Random.Range(10,25));
          if(z.boss) Say("CHEFE ELIMINADO! +250 PONTOS",4);
        }
      }
      tracer.enabled=true; tracer.SetPosition(0,from+player.transform.forward*.6f); tracer.SetPosition(1,end);
    }
  }

  void Button(Rect r,string text,Color c,float round=12) {
    GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,round);
    GUI.Label(r,text);
  }
  void OnGUI() {
    GUI.matrix=Matrix4x4.Scale(new Vector3(S,S,1));
    GUI.skin.label.fontSize=GUI.skin.button.fontSize=14; GUI.skin.label.wordWrap=true;
    GUI.skin.label.alignment=TextAnchor.MiddleCenter;
    Color dark=new Color(0,0,0,.55f), on=new Color(.8f,.5f,.1f,.8f);
    Button(new Rect(16,14,190,58),"",dark);
    GUI.Label(new Rect(25,16,170,20),$"♥ {Mathf.Max(0,hp):0}/100   ONDA {wave}");
    GUI.DrawTexture(new Rect(26,42,158,12),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.2f,.05f,.05f));
    GUI.DrawTexture(new Rect(26,42,158*Mathf.Clamp01(hp/100f),12),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.75f,.12f,.1f));
    Button(new Rect(W-188,72,172,54),"",dark);
    GUI.Label(new Rect(W-184,74,164,20),missionText);
    GUI.Label(new Rect(W-184,96,164,22),$"☠ {missionKills} / {10+wave*3}");
    GUI.DrawTexture(new Rect(W-178,120,152,7),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.15f,.15f,.15f));
    GUI.DrawTexture(new Rect(W-178,120,152*Mathf.Clamp01(missionKills/(float)(10+wave*3)),7),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.85f,.55f,.12f));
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
    if(Time.time<msgUntil) Button(new Rect(W/2-220,68,440,40),msg,dark);
    var mid=new Rect(W/2-160,150,320,70);
    if(paused && GUI.Button(mid,"Continuar")) { paused=false; Time.timeScale=1; }
    if(hp<=0 && GUI.Button(mid,$"Você caiu na onda {wave}. Jogar de novo")) UnityEngine.SceneManagement.SceneManager.LoadScene(0);
  }
}
