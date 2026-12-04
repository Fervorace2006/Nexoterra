using UnityEngine;
using UnityEngine.InputSystem;

namespace Nexoterra.World
{
 public sealed class AvatarCarouselPreview : MonoBehaviour
 {
  const int PreviewLayer=31,WeaponPreviewLayer=30;
  static AvatarCarouselPreview current;
  Camera previewCamera,weaponCamera;RenderTexture texture,weaponTexture;Transform stage,turntable,weaponStage,weaponTurntable;GameObject avatar,weaponPreview;
  Animator animator;float lastSeen,pitch;bool shown,draggingWeapon;int displayedAvatar=-1,displayedWeapon=-1;
  public static Texture Texture=>current?current.texture:null;
  public static Texture WeaponTexture=>current?current.weaponTexture:null;
  public static bool IsDragging{get;private set;}

  public static void Show(int avatarIndex,int weaponIndex)
  {
   if(!current)
   {
    current=FindAnyObjectByType<AvatarCarouselPreview>();
    if(!current)current=new GameObject("Vista previa de avatar").AddComponent<AvatarCarouselPreview>();
    current.Initialize();
   }
   current.shown=true;current.lastSeen=Time.unscaledTime;current.previewCamera.enabled=true;current.weaponCamera.enabled=true;
   current.SetAvatar(avatarIndex);current.SetWeapon(weaponIndex);
  }
  public static void Hide(){IsDragging=false;if(current){current.shown=false;if(current.previewCamera)current.previewCamera.enabled=false;if(current.weaponCamera)current.weaponCamera.enabled=false;}}
  public static void KeepAlive(){if(current){current.shown=true;current.lastSeen=Time.unscaledTime;if(current.previewCamera)current.previewCamera.enabled=true;if(current.weaponCamera)current.weaponCamera.enabled=true;}}
  public static void RotateBy(float degrees){if(!current)return;var target=current.draggingWeapon?current.weaponTurntable:current.turntable;if(target)target.Rotate(Vector3.up,degrees,Space.World);}
  public static void BeginDrag(bool weapon=false){IsDragging=true;if(current)current.draggingWeapon=weapon;}
  public static void EndDrag(){IsDragging=false;}

  void Initialize()
  {
   gameObject.hideFlags=HideFlags.HideInHierarchy;stage=new GameObject("Escenario de avatar").transform;stage.SetParent(transform,false);stage.position=new Vector3(0,-5000,0);stage.gameObject.layer=PreviewLayer;
   turntable=new GameObject("Plataforma giratoria").transform;turntable.SetParent(stage,false);turntable.localPosition=Vector3.up*.82f;turntable.gameObject.layer=PreviewLayer;
   var cameraObject=new GameObject("Cámara de avatar");cameraObject.transform.SetParent(stage,false);cameraObject.gameObject.layer=PreviewLayer;previewCamera=cameraObject.AddComponent<Camera>();previewCamera.clearFlags=CameraClearFlags.SolidColor;previewCamera.backgroundColor=new Color(.018f,.045f,.055f,1);previewCamera.cullingMask=1<<PreviewLayer;previewCamera.nearClipPlane=.05f;previewCamera.farClipPlane=12;previewCamera.fieldOfView=29;previewCamera.allowHDR=false;previewCamera.allowMSAA=true;previewCamera.depth=-50;previewCamera.enabled=false;
   texture=new RenderTexture(512,640,16,RenderTextureFormat.ARGB32){name="Vista previa avatar",antiAliasing=2,filterMode=FilterMode.Bilinear};texture.Create();previewCamera.targetTexture=texture;
   var key=CreateLight("Luz principal",new Vector3(-1.8f,2.8f,-1.8f),new Color(.73f,.88f,1f),1.25f,stage,PreviewLayer);key.transform.rotation=Quaternion.Euler(35,-28,0);
   var fill=CreateLight("Luz de relleno",new Vector3(2.2f,1.5f,-.8f),new Color(.3f,.82f,1f),.6f,stage,PreviewLayer);fill.transform.rotation=Quaternion.Euler(20,125,0);
   var rim=CreateLight("Luz de borde",new Vector3(0,2.3f,1.8f),new Color(1f,.48f,.19f),.8f,stage,PreviewLayer);rim.transform.rotation=Quaternion.Euler(15,180,0);
   weaponStage=new GameObject("Escenario del bláster").transform;weaponStage.SetParent(transform,false);weaponStage.position=new Vector3(20,-5000,0);weaponStage.gameObject.layer=WeaponPreviewLayer;
   weaponTurntable=new GameObject("Plataforma del bláster").transform;weaponTurntable.SetParent(weaponStage,false);weaponTurntable.localPosition=Vector3.up*.55f;weaponTurntable.gameObject.layer=WeaponPreviewLayer;
   var weaponCameraObject=new GameObject("Cámara del bláster");weaponCameraObject.transform.SetParent(weaponStage,false);weaponCameraObject.gameObject.layer=WeaponPreviewLayer;weaponCamera=weaponCameraObject.AddComponent<Camera>();weaponCamera.clearFlags=CameraClearFlags.SolidColor;weaponCamera.backgroundColor=new Color(.018f,.045f,.055f,1);weaponCamera.cullingMask=1<<WeaponPreviewLayer;weaponCamera.nearClipPlane=.05f;weaponCamera.farClipPlane=8;weaponCamera.fieldOfView=30;weaponCamera.allowHDR=false;weaponCamera.allowMSAA=true;weaponCamera.depth=-49;weaponCamera.enabled=false;
   weaponTexture=new RenderTexture(384,480,16,RenderTextureFormat.ARGB32){name="Vista previa bláster",antiAliasing=2,filterMode=FilterMode.Bilinear};weaponTexture.Create();weaponCamera.targetTexture=weaponTexture;UpdateWeaponCamera();
   var weaponKey=CreateLight("Luz principal del bláster",new Vector3(-1.5f,2.2f,-1.8f),new Color(.73f,.88f,1f),1.25f,weaponStage,WeaponPreviewLayer);weaponKey.transform.rotation=Quaternion.Euler(35,-28,0);
   var weaponFill=CreateLight("Luz de relleno del bláster",new Vector3(2.2f,1.4f,-.8f),new Color(.3f,.82f,1f),.6f,weaponStage,WeaponPreviewLayer);weaponFill.transform.rotation=Quaternion.Euler(20,125,0);
   var weaponRim=CreateLight("Luz de borde del bláster",new Vector3(0,1.8f,1.8f),new Color(1f,.48f,.19f),.8f,weaponStage,WeaponPreviewLayer);weaponRim.transform.rotation=Quaternion.Euler(15,180,0);
   UpdateCamera();
  }
  Light CreateLight(string name,Vector3 position,Color color,float intensity,Transform parent,int layer)
  {
   var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;go.layer=layer;var light=go.AddComponent<Light>();light.type=LightType.Directional;light.color=color;light.intensity=intensity;light.cullingMask=1<<layer;light.shadows=LightShadows.None;return light;
  }
  void Update()
  {
   if(!shown){if(Time.unscaledTime-lastSeen>1.2f){if(previewCamera)previewCamera.enabled=false;if(weaponCamera)weaponCamera.enabled=false;}return;}
   var look=NexoInput.Look;if(look.sqrMagnitude>.015f){turntable.Rotate(Vector3.up,look.x*150f*Time.unscaledDeltaTime,Space.World);weaponTurntable.Rotate(Vector3.up,look.x*150f*Time.unscaledDeltaTime,Space.World);pitch=Mathf.Clamp(pitch-look.y*35f*Time.unscaledDeltaTime,-12,18);UpdateCamera();}
  }
  void UpdateCamera()
  {
   if(!previewCamera||!turntable)return;var offset=Quaternion.Euler(pitch,0,0)*new Vector3(0,0,-3.7f);previewCamera.transform.position=turntable.position+offset;previewCamera.transform.rotation=Quaternion.LookRotation(turntable.position-previewCamera.transform.position,Vector3.up);
  }
  void UpdateWeaponCamera()
  {
   if(!weaponCamera||!weaponTurntable)return;var offset=new Vector3(0,.18f,-2.1f);weaponCamera.transform.position=weaponTurntable.position+offset;weaponCamera.transform.rotation=Quaternion.LookRotation(weaponTurntable.position+Vector3.up*.08f-weaponCamera.transform.position,Vector3.up);
  }
  void SetAvatar(int index)
  {
   if(displayedAvatar==index&&avatar)return;displayedAvatar=index;if(avatar)Destroy(avatar);avatar=null;animator=null;if(!stage||!turntable)return;
   var source=PlayableAvatarCatalog.Model(index);if(!source)return;
   turntable.localRotation=Quaternion.identity;pitch=0;UpdateCamera();avatar=Instantiate(source,stage);avatar.name="Modelo seleccionado";avatar.SetActive(true);avatar.transform.rotation=Quaternion.Euler(0,180,0);
   foreach(var behaviour in avatar.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;
   foreach(var collider in avatar.GetComponentsInChildren<Collider>(true))collider.enabled=false;
   foreach(var body in avatar.GetComponentsInChildren<Rigidbody>(true)){body.isKinematic=true;body.detectCollisions=false;}
   animator=avatar.GetComponentInChildren<Animator>(true);
   if(animator)
   {
    if(PlayableAvatarCatalog.Current&&PlayableAvatarCatalog.Current.previewController)animator.runtimeAnimatorController=PlayableAvatarCatalog.Current.previewController;
    animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.updateMode=AnimatorUpdateMode.UnscaledTime;animator.Rebind();animator.Update(0);
    int idle=Animator.StringToHash("Idle");if(animator.HasState(0,idle))animator.CrossFadeInFixedTime(idle,.08f,0);
   }
   SetLayerRecursively(avatar,PreviewLayer);var bounds=RendererBounds(avatar);
   if(bounds.HasValue&&bounds.Value.size.y>.01f)
   {
    float scale=Mathf.Clamp(1.72f/bounds.Value.size.y,.05f,10f);avatar.transform.localScale*=scale;bounds=RendererBounds(avatar);
    if(bounds.HasValue)avatar.transform.position+=new Vector3(stage.position.x-bounds.Value.center.x,stage.position.y-bounds.Value.min.y,stage.position.z-bounds.Value.center.z);
   }
   avatar.transform.SetParent(turntable,true);
  }
  void SetWeapon(int index)
  {
   if(displayedWeapon==index&&weaponPreview)return;displayedWeapon=index;
   if(weaponPreview)Destroy(weaponPreview);weaponPreview=null;AttachWeapon(index);
  }
  void AttachWeapon(int index)
  {
   if(!weaponStage||!weaponTurntable)return;var model=PlayableAvatarCatalog.WeaponModel(index);if(!model)return;
   weaponPreview=Instantiate(model,weaponTurntable);weaponPreview.name=PlayableAvatarCatalog.WeaponName(index);weaponPreview.SetActive(true);weaponPreview.transform.localPosition=Vector3.zero;weaponPreview.transform.localRotation=Quaternion.Euler(-8,20,0);
   foreach(var behaviour in weaponPreview.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;foreach(var collider in weaponPreview.GetComponentsInChildren<Collider>(true))collider.enabled=false;
   PlayableAvatarCatalog.ApplyWeaponMaterial(weaponPreview,index);SetLayerRecursively(weaponPreview,WeaponPreviewLayer);PlayableAvatarCatalog.FitWeaponScale(weaponPreview,PlayableAvatarCatalog.PreviewWeaponLength);
   var bounds=RendererBounds(weaponPreview);if(bounds.HasValue)weaponPreview.transform.position+=weaponTurntable.position-bounds.Value.center;UpdateWeaponCamera();
  }
  static Bounds? RendererBounds(GameObject root)
  {
   Bounds bounds=default;bool found=false;foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))if(renderer&&renderer.enabled){if(!found){bounds=renderer.bounds;found=true;}else bounds.Encapsulate(renderer.bounds);}return found?(Bounds?)bounds:null;
  }
  static void SetLayerRecursively(GameObject root,int layer){root.layer=layer;foreach(Transform child in root.transform)SetLayerRecursively(child.gameObject,layer);}
  void OnDestroy(){if(texture){previewCamera.targetTexture=null;texture.Release();Destroy(texture);}if(weaponTexture){weaponCamera.targetTexture=null;weaponTexture.Release();Destroy(weaponTexture);}if(current==this)current=null;}
 }
}
