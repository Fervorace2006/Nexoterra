using UnityEngine;

namespace Nexoterra.World
{
 [CreateAssetMenu(menuName="Nexoterra/Avatares disponibles",fileName="PlayableAvatarCatalog")]
 public sealed class PlayableAvatarCatalog : ScriptableObject
 {
  public const float GameplayWeaponLength=.61f,PreviewWeaponLength=.65f;
  public string[] displayNames={"LANZADOR","COMANDO","ENEMIGO I","ENEMIGO II","SECUAZ","SIR BLACK","SIR BLACK II"};
  public GameObject[] models;
  public Texture2D[] portraits;
  public string[] weaponDisplayNames={"BLASTER NEXOTERRA","BLASTER ENEMIGO","BLASTER SIR BLACK"};
  public GameObject[] weaponModels;
  public Material[] weaponMaterials;
  public RuntimeAnimatorController previewController;
  static PlayableAvatarCatalog cached;
  public static PlayableAvatarCatalog Current=>cached?cached:cached=Resources.Load<PlayableAvatarCatalog>("Nexoterra/PlayableAvatarCatalog");
  public static int Count=>Current?Mathf.Min(Current.displayNames?.Length??0,Current.models?.Length??0):2;
  public static string[] Names
  {
   get{if(!Current||Current.displayNames==null)return new[]{"LANZADOR","COMANDO"};var names=new string[Count];for(int i=0;i<names.Length;i++)names[i]=Current.displayNames[i];return names;}
  }
  public static GameObject Model(int index)=>Current&&Current.models!=null&&index>=0&&index<Current.models.Length?Current.models[index]:null;
  public static Texture2D Portrait(int index)=>Current&&Current.portraits!=null&&index>=0&&index<Current.portraits.Length?Current.portraits[index]:null;
  public static int WeaponCount=>Current&&Current.weaponModels!=null?Mathf.Min(Current.weaponDisplayNames?.Length??0,Current.weaponModels.Length):1;
  public static string WeaponName(int index)=>Current&&Current.weaponDisplayNames!=null&&index>=0&&index<Current.weaponDisplayNames.Length?Current.weaponDisplayNames[index]:"BLASTER NEXOTERRA";
  public static GameObject WeaponModel(int index)=>Current&&Current.weaponModels!=null&&index>=0&&index<Current.weaponModels.Length?Current.weaponModels[index]:null;
  public static Material WeaponMaterial(int index)=>Current&&Current.weaponMaterials!=null&&index>=0&&index<Current.weaponMaterials.Length?Current.weaponMaterials[index]:null;
  public static void ApplyWeaponMaterial(GameObject visual,int index)
  {
   var material=WeaponMaterial(index);if(!visual||!material)return;
   foreach(var renderer in visual.GetComponentsInChildren<Renderer>(true))if(renderer){var materials=renderer.sharedMaterials;for(int i=0;i<materials.Length;i++)materials[i]=material;renderer.sharedMaterials=materials;}
  }
  public static void FitWeaponScale(GameObject visual,float targetLength)
  {
   if(!visual)return;Bounds bounds=default;bool found=false;foreach(var renderer in visual.GetComponentsInChildren<Renderer>(true))if(renderer&&renderer.enabled){if(!found){bounds=renderer.bounds;found=true;}else bounds.Encapsulate(renderer.bounds);}if(!found)return;
   float size=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));if(size>.001f)visual.transform.localScale*=targetLength/size;
  }
  // Pose of the authored blaster relative to the protagonist's palm, in metres.
  // Finger landmarks give every humanoid the same axes even when wrist bones differ.
  public static void PlaceWeaponSocket(Transform socket,Animator animator,bool female)
  {
   var hand=animator.GetBoneTransform(HumanBodyBones.RightHand);
   var middle=animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
   var index=animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
   var little=animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
   if(!middle||!index||!little)return;
   var forward=middle.position-hand.position;
   var palm=Quaternion.LookRotation(forward,Vector3.Cross(forward,index.position-little.position));
   var offset=female?new Vector3(-.16210f,-.05469f,.26403f):new Vector3(-.13956f,.00525f,.26296f);
   var rotation=female?new Quaternion(.11139f,-.03571f,-.61420f,.78043f):new Quaternion(-.03571f,.02754f,-.66580f,.74476f);
   socket.SetPositionAndRotation(hand.position+palm*offset,palm*rotation);
  }
  // The three imported meshes are one unit long, muzzle along +Z.
  public static Vector3 GripCorrection(int style)
  {
   if(style==1)return new Vector3(0,-.025f,.018f);
   if(style==2)return new Vector3(0,-.034f,-.029f);
   return Vector3.zero;
  }
  public static GameObject AttachWeaponVisual(Animator animator,int index,bool female,float targetLength=GameplayWeaponLength)
  {
   var model=WeaponModel(index);if(!animator||!model)return null;var hand=animator.GetBoneTransform(HumanBodyBones.RightHand);if(!hand)return null;
   var socket=new GameObject("Arma cosmética").transform;socket.SetParent(hand,false);PlaceWeaponSocket(socket,animator,female);
   var scale=socket.lossyScale;socket.localScale=new Vector3(1f/scale.x,1f/scale.y,1f/scale.z);
   var visual=Instantiate(model,socket);visual.name=WeaponName(index);visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=Quaternion.identity;ApplyWeaponMaterial(visual,index);
   foreach(var behaviour in visual.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;foreach(var collider in visual.GetComponentsInChildren<Collider>(true))collider.enabled=false;
   visual.transform.localScale=Vector3.one*targetLength;
   visual.transform.localPosition=GripCorrection(index)*targetLength;
   return socket.gameObject;
  }
 }
}
