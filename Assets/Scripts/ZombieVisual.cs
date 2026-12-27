using System.Collections.Generic;
using UnityEngine;

// Modelo humanoide procedural provisório com silhuetas e roupas por arquétipo.
public class ZombieVisual : MonoBehaviour {
  static Dictionary<Color,Material> sharedMaterials=new Dictionary<Color,Material>();
  readonly Dictionary<Collider,float> hitMultipliers=new Dictionary<Collider,float>();
  public Collider[] Hitboxes { get; private set; } = new Collider[0];
  Transform body,leftArm,rightArm,leftLeg,rightLeg;
  bool runner,brute,boss,attacking;
  float staggerUntil,bodyLean;

  Material MaterialFor(Color c,Material source) {
    if(!sharedMaterials.TryGetValue(c,out var m)) { m=new Material(source); m.color=c; sharedMaterials[c]=m; }
    return m;
  }
  GameObject Part(Transform parent,PrimitiveType type,Vector3 local,Vector3 scale,
    Color color,Material source,float multiplier=1f,bool hitbox=true) {
    var part=GameObject.CreatePrimitive(type); part.name="Zombie_"+type;
    part.transform.SetParent(parent,false); part.transform.localPosition=local; part.transform.localScale=scale;
    part.GetComponent<Renderer>().sharedMaterial=MaterialFor(color,source);
    var col=part.GetComponent<Collider>();
    if(col) { col.isTrigger=true; if(hitbox) hitMultipliers[col]=multiplier; else Destroy(col); }
    return part;
  }
  Transform Limb(Transform parent,string name,Vector3 local,Vector3 size,Color color,Material source,float multiplier) {
    var pivot=new GameObject(name).transform; pivot.SetParent(parent,false); pivot.localPosition=local;
    Part(pivot,PrimitiveType.Capsule,new Vector3(0,-size.y*.46f,0),size,color,source,multiplier);
    return pivot;
  }

  public void Initialize(Transform root,bool isBoss,bool isBrute,bool isRunner,Material source,int variant=0) {
    boss=isBoss; brute=isBrute; runner=isRunner; hitMultipliers.Clear();
    float stature=boss?1.34f:brute?1.17f:runner?.96f:1f;
    float width=boss?1.34f:brute?1.42f:runner?.78f:1f;
    bodyLean=runner?19f:brute?8f:boss?5f:12f;
    Color[] skins={new Color(.36f,.39f,.29f),new Color(.46f,.33f,.27f),new Color(.31f,.34f,.31f),new Color(.52f,.41f,.32f)};
    Color[] outfits={new Color(.13f,.19f,.17f),new Color(.22f,.16f,.13f),new Color(.16f,.19f,.25f),new Color(.31f,.25f,.13f)};
    Color skin=boss?new Color(.24f,.29f,.22f):brute?new Color(.35f,.32f,.25f):skins[Mathf.Abs(variant)%skins.Length];
    Color clothes=boss?new Color(.19f,.065f,.055f):brute?new Color(.12f,.14f,.15f):outfits[Mathf.Abs(variant)%outfits.Length];
    Color pants=variant%2==0?new Color(.12f,.13f,.12f):new Color(.22f,.18f,.15f);
    Color dark=new Color(.055f,.045f,.04f),wound=new Color(.28f,.035f,.025f);

    body=new GameObject("Corpo infectado").transform; body.SetParent(root,false);
    body.localScale=new Vector3(width,stature,width);
    Part(body,PrimitiveType.Capsule,new Vector3(0,1.08f,0),new Vector3(.61f,.82f,.37f),clothes,source,1f);
    Part(body,PrimitiveType.Sphere,new Vector3(0,1.48f,.005f),new Vector3(.3f,.28f,.28f),skin,source,.9f,false);
    Part(body,PrimitiveType.Sphere,new Vector3(0,1.78f,.015f),new Vector3(.43f,.47f,.4f),skin,source,2.35f);
    Part(body,PrimitiveType.Cube,new Vector3(0,1.62f,.22f),new Vector3(.25f,.075f,.09f),dark,source,.9f,false);
    Part(body,PrimitiveType.Sphere,new Vector3(-.105f,1.84f,.195f),new Vector3(.075f,.065f,.045f),new Color(.78f,.08f,.045f),source,2.35f,false);
    Part(body,PrimitiveType.Sphere,new Vector3(.105f,1.84f,.195f),new Vector3(.075f,.065f,.045f),new Color(.78f,.08f,.045f),source,2.35f,false);
    Part(body,PrimitiveType.Capsule,new Vector3(0,2.02f,-.02f),new Vector3(.45f,.16f,.43f),variant%2==0?dark:clothes,source,1f,false);
    Part(body,PrimitiveType.Cube,new Vector3(0,1.43f,.02f),new Vector3(.49f,.23f,.4f),variant%2==0?dark:clothes,source,1f,false);
    Part(body,PrimitiveType.Cube,new Vector3(0,.78f,.015f),new Vector3(.65f,.13f,.39f),new Color(.16f,.12f,.085f),source,.8f,false);
    Part(body,PrimitiveType.Cube,new Vector3(-.22f,1.16f,.195f),new Vector3(.13f,.24f,.035f),wound,source,.8f,false);
    if(variant%3==0||boss) Part(body,PrimitiveType.Cube,new Vector3(.33f,1.31f,0),new Vector3(.2f,.34f,.48f),brute||boss?dark:new Color(.29f,.12f,.08f),source,.9f,false);

    float aw=brute||boss?.31f:runner?.16f:.22f;
    leftArm=Limb(body,"Braco_E",new Vector3(-.39f,1.38f,0),new Vector3(aw,.7f,aw),skin,source,.68f);
    rightArm=Limb(body,"Braco_D",new Vector3(.39f,1.38f,0),new Vector3(aw,.7f,aw),skin,source,.68f);
    Part(leftArm,PrimitiveType.Capsule,new Vector3(0,-.48f,.015f),new Vector3(aw*.95f,.42f,aw*.95f),clothes,source,.68f,false);
    Part(rightArm,PrimitiveType.Capsule,new Vector3(0,-.48f,.015f),new Vector3(aw*.95f,.42f,aw*.95f),clothes,source,.68f,false);
    Part(body,PrimitiveType.Sphere,new Vector3(-.4f,.92f,.025f),new Vector3(.18f,.2f,.18f),skin,source,.7f);
    Part(body,PrimitiveType.Sphere,new Vector3(.4f,.92f,.025f),new Vector3(.18f,.2f,.18f),skin,source,.7f);

    float lw=runner?.18f:brute||boss?.31f:.24f;
    leftLeg=Limb(body,"Perna_E",new Vector3(-.17f,.68f,0),new Vector3(lw,.73f,lw),pants,source,.72f);
    rightLeg=Limb(body,"Perna_D",new Vector3(.17f,.68f,0),new Vector3(lw,.73f,lw),pants,source,.72f);
    Part(body,PrimitiveType.Cube,new Vector3(-.17f,.12f,.09f),new Vector3(.29f,.2f,.43f),dark,source,.7f,false);
    Part(body,PrimitiveType.Cube,new Vector3(.17f,.12f,.09f),new Vector3(.29f,.2f,.43f),dark,source,.7f,false);
    if(brute||boss) {
      Part(body,PrimitiveType.Sphere,new Vector3(-.38f,1.56f,0),new Vector3(.48f,.32f,.48f),dark,source,1f,false);
      Part(body,PrimitiveType.Sphere,new Vector3(.38f,1.56f,0),new Vector3(.48f,.32f,.48f),dark,source,1f,false);
      Part(body,PrimitiveType.Cube,new Vector3(0,1.23f,-.22f),new Vector3(.74f,.55f,.16f),boss?wound:new Color(.2f,.19f,.17f),source,1f,false);
    }
    if(runner) Part(body,PrimitiveType.Cube,new Vector3(0,1.08f,-.2f),new Vector3(.48f,.58f,.12f),dark,source,1f,false);
    if(variant==1&&!boss) Part(body,PrimitiveType.Capsule,new Vector3(0,1.98f,-.12f),new Vector3(.48f,.2f,.5f),new Color(.08f,.075f,.07f),source,1f,false);
    Hitboxes=body.GetComponentsInChildren<Collider>();
  }

  public float DamageMultiplier(Collider hit) {
    if(hit&&hitMultipliers.TryGetValue(hit,out float value)) return value;
    return 1f;
  }
  public void SetAttacking(bool value) { attacking=value; }
  public void ReactToHit() { staggerUntil=Time.time+(boss?.05f:brute?.08f:.18f); }
  public void Animate(float time,float speed,bool attack=false) {
    if(!body) return;
    float gait=time*(runner?14f:brute?4.2f:boss?3.3f:7.2f);
    float movement=Mathf.Clamp01(speed/3f),swing=Mathf.Sin(gait)*movement;
    bool stagger=Time.time<staggerUntil;
    float sway=Mathf.Sin(time*25f)*(stagger?.12f:.025f);
    leftLeg.localRotation=Quaternion.Euler(swing*52f,0,0);
    rightLeg.localRotation=Quaternion.Euler(-swing*52f,0,0);
    if(attack||attacking) {
      leftArm.localRotation=Quaternion.Euler(-68f,0,-10f);
      rightArm.localRotation=Quaternion.Euler(-82f,0,12f);
    } else {
      leftArm.localRotation=Quaternion.Euler(-swing*35f,0,0);
      rightArm.localRotation=Quaternion.Euler(swing*35f,0,0);
    }
    body.localRotation=Quaternion.Euler(bodyLean+(stagger?-7f:0f)+sway*18f,0,Mathf.Sin(time*2.4f)*3.5f);
    body.localPosition=new Vector3(0,Mathf.Abs(Mathf.Sin(gait*2f))*.035f*movement,0);
  }
}
