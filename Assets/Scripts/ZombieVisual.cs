using System.Collections.Generic;
using UnityEngine;
using System.Collections.Generic;

// Visual procedural humanoid used by the runtime zombie spawner.
public class ZombieVisual : MonoBehaviour {
  static Dictionary<Color,Material> sharedMaterials=new Dictionary<Color,Material>();
  public Collider[] Hitboxes { get; private set; } = new Collider[0];
  Transform body, leftArm, rightArm, leftLeg, rightLeg;
  bool runner, brute, boss;

  GameObject Part(Transform parent, PrimitiveType type, Vector3 local, Vector3 scale, Color color, Material source) {
    var part=GameObject.CreatePrimitive(type);
    part.name="Zombie_"+type;
    part.transform.SetParent(parent,false);
    part.transform.localPosition=local;
    part.transform.localScale=scale;
    var renderer=part.GetComponent<Renderer>();
    if(!sharedMaterials.TryGetValue(color,out var material)) { material=new Material(source); material.color=color; sharedMaterials[color]=material; }
    renderer.sharedMaterial=material;
    var collider=part.GetComponent<Collider>();
    if(collider) collider.isTrigger=true;
    return part;
  }

  Transform Limb(Transform parent, Vector3 local, Vector3 size, Color color, Material source) {
    var pivot=new GameObject("Junta").transform;
    pivot.SetParent(parent,false); pivot.localPosition=local;
    Part(pivot,PrimitiveType.Capsule,new Vector3(0,-size.y*.48f,0),size,color,source);
    return pivot;
  }

  public void Initialize(Transform root, bool isBoss, bool isBrute, bool isRunner, Material source) {
    boss=isBoss; brute=isBrute; runner=isRunner;
    foreach(var existing in root.GetComponentsInChildren<Renderer>()) existing.enabled=false;
    body=new GameObject("Modelo humanoide").transform;
    body.SetParent(root,false);
    Color skin=boss?new Color(.25f,.31f,.22f):brute?new Color(.38f,.34f,.25f):runner?new Color(.48f,.32f,.25f):new Color(.34f,.43f,.29f);
    Color clothes=boss?new Color(.22f,.08f,.08f):brute?new Color(.18f,.19f,.2f):runner?new Color(.28f,.12f,.1f):new Color(.13f,.2f,.16f);
    float k=boss?1.32f:brute?1.14f:1f;
    Part(body,PrimitiveType.Cube,new Vector3(0,1.02f,0),new Vector3(.62f,.78f,.34f)*k,clothes,source);
    Part(body,PrimitiveType.Sphere,new Vector3(0,1.65f,.015f),Vector3.one*.43f*k,skin,source);
    Part(body,PrimitiveType.Cube,new Vector3(0,1.56f,.2f),new Vector3(.24f,.07f,.08f)*k,new Color(.12f,.035f,.025f),source);
    Part(body,PrimitiveType.Sphere,new Vector3(-.095f,1.69f,.2f),Vector3.one*.055f,Color.red,source);
    Part(body,PrimitiveType.Sphere,new Vector3(.095f,1.69f,.2f),Vector3.one*.055f,Color.red,source);
    leftArm=Limb(body,new Vector3(-.39f,1.32f,0),new Vector3(.22f,.62f,.22f)*k,skin,source);
    rightArm=Limb(body,new Vector3(.39f,1.32f,0),new Vector3(.22f,.62f,.22f)*k,skin,source);
    leftLeg=Limb(body,new Vector3(-.17f,.7f,0),new Vector3(.25f,.72f,.25f)*k,clothes,source);
    rightLeg=Limb(body,new Vector3(.17f,.7f,0),new Vector3(.25f,.72f,.25f)*k,clothes,source);
    Part(body,PrimitiveType.Cube,new Vector3(-.17f,.12f,.08f),new Vector3(.28f,.18f,.42f)*k,Color.black,source);
    Part(body,PrimitiveType.Cube,new Vector3(.17f,.12f,.08f),new Vector3(.28f,.18f,.42f)*k,Color.black,source);
    Hitboxes=body.GetComponentsInChildren<Collider>();
    // Triggers are queryable by weapon raycasts without blocking player movement.
    Physics.queriesHitTriggers=true;
  }

  public void Animate(float time,float speed) {
    if(!body) return;
    float gait=time*(runner?13f:brute?5f:boss?4f:8f);
    float swing=Mathf.Sin(gait)*(boss?.25f:.48f);
    leftLeg.localRotation=Quaternion.Euler(swing*55,0,0);
    rightLeg.localRotation=Quaternion.Euler(-swing*55,0,0);
    leftArm.localRotation=Quaternion.Euler(-swing*38,0,0);
    rightArm.localRotation=Quaternion.Euler(swing*38,0,0);
    body.localRotation=Quaternion.Euler(0,0,Mathf.Sin(time*2.5f)*5f);
    body.localPosition=new Vector3(0,Mathf.Abs(Mathf.Sin(gait*2))*.035f,0);
  }
}