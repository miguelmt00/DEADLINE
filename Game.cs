using System.Collections.Generic;
using UnityEngine;

public class Game : MonoBehaviour {
  class Gun { public string name, icon; public int price, dmg; public float rate; public bool owned; }
  Gun[] guns = {
    new Gun{name="2x Uzi",icon="uzi",dmg=12,rate=.07f,owned=true},
    new Gun{name="AK-47",icon="ak47",price=1500,dmg=34,rate=.11f},
    new Gun{name="Minigun",icon="minigun",price=5000,dmg=28,rate=.04f}};
  class Zombie { public CharacterController cc; public int hp; public float speed, nextHit; }
  List<Zombie> zombies = new List<Zombie>();
  CharacterController player; Camera cam; Material baseMat; LineRenderer tracer;
  int gun, points, wave, toSpawn, moveId=-1, lookId=-1;
  float hp=100, yaw, nextShot, nextSpawn, pause=3;
  Vector2 origin, move; bool firing;

  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot() =>
    UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s,m) => new GameObject("Game").AddComponent<Game>();

  GameObject Box(PrimitiveType t, Vector3 p, Vector3 s, Color c, float rx=0) {
    var g = GameObject.CreatePrimitive(t);
    g.transform.position=p; g.transform.localScale=s; g.transform.rotation=Quaternion.Euler(rx,0,0);
    var m = new Material(baseMat); m.color=c; g.GetComponent<Renderer>().material=m;
    return g;
  }
  void Cube(float x,float y,float z,float w,float h,float d,Color c,float rx=0) =>
    Box(PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),c,rx);

  void Start() {
    Application.targetFrameRate=60;
    baseMat = Resources.Load<Material>("Base");
    RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Exponential; RenderSettings.fogDensity=.035f;
    RenderSettings.fogColor=new Color(.09f,.11f,.15f);
    RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
    RenderSettings.ambientLight=new Color(.25f,.28f,.38f);
    var moon=new GameObject("Lua").AddComponent<Light>();
    moon.type=LightType.Directional; moon.intensity=.5f; moon.color=new Color(.6f,.7f,1);
    moon.transform.rotation=Quaternion.Euler(50,30,0);
    Map();
    player=Actor(Vector3.up, new Color(.2f,.35f,.7f));
    cam=new GameObject("Cam").AddComponent<Camera>();
    cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=RenderSettings.fogColor;
    tracer=gameObject.AddComponent<LineRenderer>();
    tracer.material=new Material(baseMat){color=Color.yellow}; tracer.widthMultiplier=.05f; tracer.enabled=false;
  }

  void Map() {
    Color stone=new Color(.3f,.3f,.32f), white=new Color(.85f,.82f,.75f), blue=new Color(.15f,.25f,.55f),
      red=new Color(.6f,.12f,.1f), roof=new Color(.45f,.2f,.12f);
    Cube(0,-.5f,0, 90,1,90, new Color(.16f,.16f,.17f));
    Cube(0,.02f,0, 22,.05f,22, stone);                       // praça
    // igreja: nave, duas torres, porta e cruz
    Cube(0,4,19, 10,8,8, white);
    foreach(int s in new[]{-1,1}) { Cube(s*6.5f,6,17, 3,12,3, white); Cube(s*6.5f,12.5f,17, 3.4f,1,3.4f, roof); }
    Cube(0,1.6f,14.9f, 2.2f,3.2f,.2f, blue);
    Cube(0,9.5f,15, .3f,2.5f,.3f, roof); Cube(0,9.9f,15, 1.4f,.3f,.3f, roof);
    // ladeira até a rua de cima (leste)
    Cube(28,1.85f,-4, 10,.4f,16.5f, stone, -14);
    Cube(28,2,14, 10,4,20.4f, stone);
    for(int i=0;i<3;i++) { Cube(36,6,7+i*7, 5,4,5.5f, i==1?blue:white); Cube(36,8.4f,7+i*7, 5.6f,.8f,6, roof); }
    // posto de gasolina (oeste)
    Cube(-27,5,-8, 14,.6f,10, red);
    foreach(int x in new[]{-33,-21}) foreach(int z in new[]{-12,-4}) Cube(x,2.4f,z, .4f,4.8f,.4f, white);
    foreach(int x in new[]{-30,-24}) Cube(x,.9f,-8, 1,1.8f,.7f, red);
    Lamp(new Vector3(-27,4.3f,-8));
    // casario e postes
    for(int i=-3;i<=3;i++) { Cube(i*9,2,-33, 7,4,6, i%2==0?white:blue); Cube(i*9,4.4f,-33, 7.6f,.8f,6.6f, roof); }
    foreach(int x in new[]{-11,11}) foreach(int z in new[]{-11,11}) { Cube(x,2,z, .2f,4,.2f, stone); Lamp(new Vector3(x,4.2f,z)); }
    foreach(int s in new[]{-1,1}) { Cube(s*44,3,0, 1,8,90, stone); Cube(0,3,s*44, 90,8,1, stone); }
  }
  void Lamp(Vector3 p) {
    var l=new GameObject("Poste").AddComponent<Light>();
    l.type=LightType.Point; l.range=14; l.intensity=4; l.color=new Color(1,.7f,.35f); l.transform.position=p;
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
    if(hp<=0) return;
    Touches();
    yaw += Input.GetAxis("Horizontal")*(Application.isEditor?120*Time.deltaTime:0);
    if(Application.isEditor) { move.y=Input.GetAxis("Vertical"); firing=Input.GetKey(KeyCode.Space); }
    var rot=Quaternion.Euler(0,yaw,0);
    player.transform.rotation=rot;
    player.SimpleMove(rot*new Vector3(move.x,0,move.y)*6);
    Waves(); Zombies();
    tracer.enabled &= Time.time<nextShot-guns[gun].rate*.5f;
    if(firing && Time.time>=nextShot) Shoot();
  }
  void LateUpdate() {
    var head=player.transform.position+Vector3.up*1.4f;
    var want=head+Quaternion.Euler(12,yaw,0)*new Vector3(.8f,.3f,-5);
    if(Physics.Linecast(head,want,out var h)) want=h.point+h.normal*.2f;
    cam.transform.position=want; cam.transform.rotation=Quaternion.Euler(12,yaw,0);
  }

  Rect FireRect => new Rect(Screen.width*.80f,Screen.height*.62f,Screen.height*.28f,Screen.height*.28f);
  Rect ShopRect(int i) => new Rect(Screen.width*(.3f+i*.14f),Screen.height*.02f,Screen.width*.13f,Screen.height*.16f);

  void Touches() {
    firing=false;
    foreach(var t in Input.touches) {
      var p=new Vector2(t.position.x,Screen.height-t.position.y);
      bool end=t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled;
      if(FireRect.Contains(p)) firing|=!end;
      if(t.phase==TouchPhase.Began) {
        for(int i=0;i<3;i++) if(ShopRect(i).Contains(p)) Pick(i);
        if(p.x<Screen.width*.4f) { moveId=t.fingerId; origin=t.position; }
        else if(p.y>Screen.height*.2f) lookId=t.fingerId;
      }
      if(t.fingerId==moveId) move=end?Vector2.zero:Vector2.ClampMagnitude((t.position-origin)/(Screen.height*.12f),1);
      if(t.fingerId==lookId) yaw+=t.deltaPosition.x/Screen.width*220;
      if(end) { if(t.fingerId==moveId) moveId=-1; if(t.fingerId==lookId) lookId=-1; }
    }
  }
  void Pick(int i) {
    if(!guns[i].owned) { if(points<guns[i].price) return; points-=guns[i].price; guns[i].owned=true; }
    gun=i;
  }

  void Waves() {
    if(toSpawn==0 && zombies.Count==0) {
      pause-=Time.deltaTime;
      if(pause<=0) { wave++; toSpawn=4+wave*3; pause=5; }
    }
    if(toSpawn>0 && zombies.Count<25 && Time.time>nextSpawn) {
      nextSpawn=Time.time+.6f; toSpawn--;
      Vector3[] spots={new Vector3(-40,1,30),new Vector3(-40,1,-24),new Vector3(20,1,-24),new Vector3(12,1,38),new Vector3(28,5,20)};
      zombies.Add(new Zombie{cc=Actor(spots[Random.Range(0,spots.Length)],new Color(.3f,.5f,.25f)),
        hp=50+wave*12, speed=Mathf.Min(2+wave*.2f,5)});
    }
  }
  void Zombies() {
    foreach(var z in zombies) {
      var d=player.transform.position-z.cc.transform.position;
      var flat=new Vector3(d.x,0,d.z).normalized;
      if((z.cc.collisionFlags&CollisionFlags.Sides)!=0) flat=(flat+Vector3.Cross(Vector3.up,flat)).normalized; // contorna
      z.cc.transform.forward=flat==Vector3.zero?Vector3.forward:flat;
      z.cc.SimpleMove(flat*z.speed);
      if(d.magnitude<1.5f && Time.time>z.nextHit) { z.nextHit=Time.time+1; hp-=10; }
    }
  }
  void Shoot() {
    var g=guns[gun]; nextShot=Time.time+g.rate;
    var from=player.transform.position+Vector3.up*.4f;
    var dir=player.transform.forward; float best=12;
    foreach(var z in zombies) {   // mira assistida
      var d=z.cc.transform.position-from; float a=Vector3.Angle(player.transform.forward,d);
      if(a<best) { best=a; dir=d.normalized; }
    }
    var end=from+dir*50;
    if(Physics.Raycast(from,dir,out var h,50)) {
      end=h.point;
      var z=zombies.Find(x=>x.cc==h.collider);
      if(z!=null && (z.hp-=g.dmg)<=0) { points+=100; zombies.Remove(z); Destroy(z.cc.gameObject); }
    }
    tracer.enabled=true; tracer.SetPosition(0,from+player.transform.forward*.6f); tracer.SetPosition(1,end);
  }

  void OnGUI() {
    GUI.skin.label.fontSize=GUI.skin.button.fontSize=Screen.height/28;
    GUI.Label(new Rect(Screen.width*.03f,10,Screen.width*.27f,Screen.height*.3f),
      $"DEADLINE\nVida: {Mathf.Max(0,hp):0}\nPontos: {points}\nOnda: {wave}");
    for(int i=0;i<3;i++) {
      var g=guns[i]; var r=ShopRect(i);
      GUI.Box(r, i==gun?"▼":"");
      var icon=Resources.Load<Texture2D>("Icons/"+g.icon);
      if(icon) GUI.DrawTexture(r,icon,ScaleMode.ScaleToFit);
      GUI.Label(r, g.owned?g.name:$"{g.name}\n{g.price}");
    }
    GUI.Box(FireRect,"FOGO");
    if(hp<=0 && GUI.Button(new Rect(Screen.width*.3f,Screen.height*.4f,Screen.width*.4f,Screen.height*.2f),$"Você caiu na onda {wave}. Jogar de novo")) {
      UnityEngine.SceneManagement.SceneManager.LoadScene(0);
    }
  }
}
