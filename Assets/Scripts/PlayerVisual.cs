using System.Collections.Generic;
using UnityEngine;

// Sobrevivente humanoide provisório para substituir a cápsula do jogador.
public class PlayerVisual : MonoBehaviour {
  static Dictionary<Color,Material> sharedMaterials=new Dictionary<Color,Material>();
  Transform body,leftArm,rightArm,leftLeg,rightLeg;
  float hitUntil;
  GameObject Part(Transform parent,PrimitiveType type,Vector3 local,Vector3 scale,Color color,Material source) {
    var p=GameObject.CreatePrimitive(type); p.transform.SetParent(parent,false);
    p.transform.localPosition=local; p.transform.localScale=scale;
    var r=p.GetComponent<Renderer>();
    if(!sharedMaterials.TryGetValue(color,out var m)) { m=new Material(source); m.color=color; sharedMaterials[color]=m; }
    r.sharedMaterial=m; var c=p.GetComponent<Collider>(); if(c) Destroy(c);
    return p;
  }
  Transform Limb(Transform parent,string name,Vector3 local,Vector3 size,Color color,Material source) {
    var pivot=new GameObject(name).transform; pivot.SetParent(parent,false); pivot.localPosition=local;
    Part(pivot,PrimitiveType.Capsule,new Vector3(0,-size.y*.46f,0),size,color,source);
    return pivot;
  }
  public void Initialize(Transform root,Material source) {
    body=new GameObject("Sobrevivente").transform; body.SetParent(root,false);
    Color jacket=new Color(.17f,.23f,.28f),pants=new Color(.12f,.13f,.15f);
    Color skin=new Color(.58f,.42f,.31f),dark=new Color(.055f,.06f,.065f);
    Part(body,PrimitiveType.Capsule,new Vector3(0,1.05f,0),new Vector3(.58f,.8f,.36f),jacket,source);
    Part(body,PrimitiveType.Cube,new Vector3(0,1.25f,.19f),new Vector3(.36f,.55f,.07f),new Color(.25f,.28f,.28f),source);
    Part(body,PrimitiveType.Cube,new Vector3(0,.78f,.02f),new Vector3(.62f,.12f,.39f),dark,source);
    Part(body,PrimitiveType.Sphere,new Vector3(0,1.75f,.01f),new Vector3(.4f,.46f,.38f),skin,source);
    Part(body,PrimitiveType.Sphere,new Vector3(0,1.97f,-.035f),new Vector3(.43f,.18f,.4f),new Color(.13f,.12f,.105f),source);
    Part(body,PrimitiveType.Cube,new Vector3(0,1.64f,.18f),new Vector3(.2f,.045f,.04f),dark,source);
    Part(body,PrimitiveType.Capsule,new Vector3(-.33f,1.15f,-.16f),new Vector3(.28f,.62f,.3f),new Color(.11f,.16f,.19f),source);
    leftArm=Limb(body,"Braco esquerdo",new Vector3(-.37f,1.36f,0),new Vector3(.2f,.68f,.2f),jacket,source);
    rightArm=Limb(body,"Braco direito",new Vector3(.37f,1.36f,0),new Vector3(.2f,.68f,.2f),jacket,source);
    Part(body,PrimitiveType.Sphere,new Vector3(-.37f,.94f,.12f),new Vector3(.17f,.18f,.17f),skin,source);
    Part(body,PrimitiveType.Sphere,new Vector3(.37f,.94f,.12f),new Vector3(.17f,.18f,.17f),skin,source);
    leftLeg=Limb(body,"Perna esquerda",new Vector3(-.16f,.67f,0),new Vector3(.23f,.72f,.23f),pants,source);
    rightLeg=Limb(body,"Perna direita",new Vector3(.16f,.67f,0),new Vector3(.23f,.72f,.23f),pants,source);
    Part(body,PrimitiveType.Cube,new Vector3(-.16f,.11f,.08f),new Vector3(.28f,.19f,.42f),dark,source);
    Part(body,PrimitiveType.Cube,new Vector3(.16f,.11f,.08f),new Vector3(.28f,.19f,.42f),dark,source);
    var gun=new GameObject("Arma provisoria").transform; gun.SetParent(body,false); gun.localPosition=new Vector3(.36f,1.07f,.38f);
    Part(gun,PrimitiveType.Cube,new Vector3(0,0,.12f),new Vector3(.13f,.14f,.48f),dark,source);
    Part(gun,PrimitiveType.Cube,new Vector3(0,-.12f,-.02f),new Vector3(.1f,.22f,.13f),new Color(.26f,.18f,.12f),source);
  }
  public void ReactToHit() { hitUntil=Time.time+.2f; }
  public void Animate(float time,float movement,bool running) {
    if(!body) return;
    float intensity=Mathf.Clamp01(movement)*(running?1.35f:1f);
    float gait=time*(running?12f:7f),swing=Mathf.Sin(gait)*intensity;
    leftLeg.localRotation=Quaternion.Euler(swing*48f,0,0);
    rightLeg.localRotation=Quaternion.Euler(-swing*48f,0,0);
    leftArm.localRotation=Quaternion.Euler(-swing*18f,0,-8f);
    rightArm.localRotation=Quaternion.Euler(swing*12f,0,5f);
    float hurt=Time.time<hitUntil?7f:0f;
    body.localRotation=Quaternion.Euler(0,0,Mathf.Sin(time*3f)*1.5f+hurt);
    body.localPosition=new Vector3(0,Mathf.Abs(Mathf.Sin(gait*2f))*.025f*intensity,0);
  }
}
