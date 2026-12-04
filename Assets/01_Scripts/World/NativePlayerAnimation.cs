using UnityEngine;
using UnityEngine.InputSystem;

namespace Nexoterra.World
{
 [DefaultExecutionOrder(100)]
 public sealed class NativePlayerAnimation : MonoBehaviour
 {
  public Animator male,female;
  public RuntimeAnimatorController playerController;
  public float walkReferenceSpeed=2.8f,runReferenceSpeed=3.8f,rollClipDuration=40f/30f;
  public Transform weapon;
  public Transform maleMuzzle,femaleMuzzle;
  public Vector3 maleGrip,femaleGrip;
  public Quaternion maleGripRotation=Quaternion.identity,femaleGripRotation=Quaternion.identity;
  public float gripHeightCorrection=.09f;
  public WaterAnimationSensor waterSensor;
  public float forwardRollClipDuration=1.0f;
  public bool HasDance=>current&&current.HasState(0,Animator.StringToHash("Dance1"));
  public float reloadDuration=1.1f,shootDuration=.32f;
  public Vector3 weaponSocketOffset=new Vector3(0,-.025f,.04f);
  public float AimWeight {get;private set;}
  public bool IsReloading=>reloadRemaining>0;
  // Each species keeps its own loaded state, so switching slots never forces a new reload.
  // The blaster holds ONE load: once loaded (with any slug) it stays loaded until fired, whatever slot you switch to.
  bool gunLoaded,restartReloadAfterRoll;string reloadingSpecies,lastSelected;
  public bool IsLoaded {get{var inventory=GetComponent<SlugInventory>();var selected=inventory?inventory.SelectedDefinition():null;return gunLoaded&&selected!=null&&!inventory.SelectedBusy;}}
  Vector3 weaponScale;Transform weaponSocket,baseWeaponVisual;Renderer[] baseWeaponRenderers;bool[] baseWeaponRendererStates;GameObject selectedWeaponVisual;int appliedWeaponStyle=-1;
  NexoterraThirdPerson player;CharacterController motor;PlayerHealth health;PlayerAbilities abilities;
  bool wasAirborne;float landRemaining,airTime,jumpWeight;string jumpState;
  string state,upperState;Animator current;float reloadRemaining,shootRemaining;
  void Awake(){if(!GetComponent<PlayerEmotes>())gameObject.AddComponent<PlayerEmotes>();player=GetComponent<NexoterraThirdPerson>();motor=GetComponent<CharacterController>();health=GetComponent<PlayerHealth>();abilities=GetComponent<PlayerAbilities>();if(!waterSensor)waterSensor=GetComponent<WaterAnimationSensor>();if(weapon)weaponScale=weapon.lossyScale;CacheWeaponVisual();}
  void CacheWeaponVisual()
  {
   if(!weapon)return;baseWeaponVisual=weapon.Find("Blast");if(!baseWeaponVisual){var filter=weapon.GetComponentInChildren<MeshFilter>(true);if(filter)baseWeaponVisual=filter.transform;}if(!baseWeaponVisual)return;
   baseWeaponRenderers=baseWeaponVisual.GetComponentsInChildren<Renderer>(true);baseWeaponRendererStates=System.Array.ConvertAll(baseWeaponRenderers,r=>r&&r.enabled);
  }
  public void SetWeaponStyle(int style){appliedWeaponStyle=-1;ApplyWeaponStyle(style);}
  public void BeginReload(float duration)
  {
   if(IsReloading||IsLoaded)return;
   var inventory=GetComponent<SlugInventory>();var selected=inventory?inventory.SelectedDefinition():null;
   if(selected==null||inventory.SelectedBusy)return;
   reloadingSpecies=selected.id;reloadRemaining=Mathf.Max(.1f,duration);shootRemaining=0;
   // Manual and automatic reloads share this validated entry point, so the sound plays once
   // regardless of whether the player is standing, walking, or running.
   upperState=null;NexoAudio.Play("slug_reload",.85f,.025f);
  }
  public bool TryAutoReload(bool enabled)
  {
   if(!enabled||GameSession.Blocked||IsReloading||IsLoaded||!current)return false;
   var inventory=GetComponent<SlugInventory>();var slug=inventory?inventory.SelectedDefinition():null;
   if(!inventory||inventory.IsOpen||slug==null||inventory.SelectedBusy)return false;
   var emotes=GetComponent<PlayerEmotes>();if(emotes&&(emotes.IsDancing||emotes.IsOpen))return false;
   var controls=GetComponent<EnemyControlEffects>();
   if((health&&health.IsDead)||(controls&&!controls.CanShoot)||(abilities&&abilities.IsDodging))return false;
   var driver=GetComponent<PlayerAnimationDriver>();BeginReload(driver?driver.reloadDuration:reloadDuration);return IsReloading;
  }
  public void PlayShot(){var inventory=GetComponent<SlugInventory>();var selected=inventory?inventory.SelectedDefinition():null;gunLoaded=false;shootRemaining=shootDuration;}
  void Update()
  {
   if(!player||!player.male||!player.female)return;
   var selected=player.CustomAvatarAnimator?player.CustomAvatarAnimator:player.female.activeSelf?female:male;if(!selected)return;
   if(!selected.runtimeAnimatorController&&playerController){selected.runtimeAnimatorController=playerController;selected.Rebind();selected.Update(0);state=null;upperState=null;}
   if(!selected.runtimeAnimatorController)return;
   if(current!=selected){current=selected;state=null;upperState=null;jumpState=null;AttachWeapon();}
   float speed=new Vector2(motor.velocity.x,motor.velocity.z).magnitude;
   bool roll=abilities&&abilities.IsDodging;
   bool dead=health&&health.IsDead;
   var effects=GetComponent<EnemyControlEffects>();
   string knockdown=effects?effects.KnockdownPose:null;
   // Jump/fall: ignore one-frame ground losses on steps and slopes; never while swimming.
   bool swimming=waterSensor&&waterSensor.Swimming;
   bool grounded=motor.isGrounded||swimming;
   airTime=grounded?0:airTime+Time.deltaTime;
   bool airborne=!grounded&&(motor.velocity.y>1f||airTime>.15f);
   if(airborne)wasAirborne=true;
   if(grounded&&wasAirborne){wasAirborne=false;if(!swimming)landRemaining=.18f;}
   if(!grounded)landRemaining=0;
   landRemaining=Mathf.Max(0,landRemaining-Time.deltaTime);
   var emotes=GetComponent<PlayerEmotes>();bool dancing=emotes&&emotes.IsDancing;
   if(dancing&&(speed>.15f||dead||roll||knockdown!=null||airborne||swimming||IsReloading||shootRemaining>0||GameSession.Blocked)){emotes.Cancel();dancing=false;}
   string next=dead?"Death":knockdown!=null?knockdown:roll?(abilities.DodgeAxis>0?"RollForward":abilities.DodgeLeft?"RollLeft":"RollRight"):dancing?"Dance1":speed>.15f?"Run":"Idle";
   // Jump clips play on a legs-only layer, so arms keep holding the pistol.
   int jumpLayer=current.GetLayerIndex("JumpLower");
   if(jumpLayer>=0){
    string jump=dancing||dead||roll||knockdown!=null||speed>3.4f?null:airborne?(motor.velocity.y>.5f?"JumpStart":"JumpFall"):landRemaining>0?"JumpLand":null;
    if(jump!=null&&jump!=jumpState)current.CrossFadeInFixedTime(jump,jump=="JumpLand"?.05f:.12f,jumpLayer);
    jumpState=jump;
    jumpWeight=Mathf.MoveTowards(jumpWeight,jump!=null?1:0,Time.deltaTime/(jump!=null?.08f:.12f));
    current.SetLayerWeight(jumpLayer,jumpWeight);
   }
   bool aim=!dancing&&knockdown==null&&!GameSession.Blocked&&!dead&&!roll&&(Mouse.current!=null&&Mouse.current.rightButton.isPressed||NexoInput.Aim)&&Cursor.lockState==CursorLockMode.Locked&&!(GetComponent<SlugInventory>()&&GetComponent<SlugInventory>().IsOpen);
   // A reload keeps going (walking, running, switching slots) unless frozen, electrocuted or knocked down
   // (Carnero, Armashelt, Demoledora) — those cancel it. The web only holds the feet.
   if(reloadRemaining>0&&(dead||knockdown!=null||(effects&&!effects.CanShoot))){reloadRemaining=0;upperState=null;}
   // Dodging interrupts the reload and restarts it from zero once the roll ends.
   if(reloadRemaining>0&&roll){reloadRemaining=0;upperState=null;restartReloadAfterRoll=true;}
   if(restartReloadAfterRoll&&!roll){restartReloadAfterRoll=false;if(!dead&&knockdown==null&&!(effects&&!effects.CanShoot)){var driver=GetComponent<PlayerAnimationDriver>();BeginReload(driver?driver.reloadDuration:reloadDuration);}}
   if(dead||knockdown!=null)restartReloadAfterRoll=false;
   if(reloadRemaining>0 && reloadRemaining<=Time.deltaTime&&reloadingSpecies!=null)gunLoaded=true;
   reloadRemaining=Mathf.Max(0,reloadRemaining-Time.deltaTime);shootRemaining=Mathf.Max(0,shootRemaining-Time.deltaTime);
   TryAutoReload(GameplayOptions.AutoReload);
   AimWeight=Mathf.MoveTowards(AimWeight,aim?1:0,Time.deltaTime/.2f);
   if(dancing)AimWeight=0;
   if(roll||dead||knockdown!=null){AimWeight=0;shootRemaining=0;}
   // Slot change: a loaded slug stays loaded until it is fired; firing always requires a new reload.
   {var inv=GetComponent<SlugInventory>();var sel=inv?inv.SelectedDefinition():null;string id=sel!=null?sel.id:null;
    // Leaving a loaded (not yet fired) slug, or arriving at one, plays the slot-change click: the load is kept.
    // Loaded and not fired: switching only plays the slot-change click (no reload). Empty: the reload sound handles it.
    if(id!=lastSelected){if(lastSelected!=null&&id!=null&&gunLoaded)NexoAudio.Play("slug_ready",.9f,.03f);lastSelected=id;}}
   int layer=current.GetLayerIndex("AimUpperBody");
   if(layer>=0){bool overridePose=reloadRemaining>0||shootRemaining>0;current.SetLayerWeight(layer,Mathf.Max(AimWeight,overridePose?1:0));
    string upper=reloadRemaining>0?"ReloadUpper":shootRemaining>0?"ShootUpper":aim?"AimPose":null;
    if(upper!=upperState&&upper!=null){current.CrossFadeInFixedTime(upper,.09f,layer);upperState=upper;}
    if(upper==null)upperState=null;
   }
   if(dancing||roll)current.applyRootMotion=false;
   if(next!=state){current.CrossFadeInFixedTime(next,next.StartsWith("Roll")?.05f:.18f,0);state=next;}
   current.speed=GameSession.Blocked||(effects&&effects.FreezeRemaining>0)?0:IsReloading?1:next=="Run"?Mathf.Clamp(speed/Mathf.Max(.1f,runReferenceSpeed),.35f,1.6f):next=="Walk"?Mathf.Clamp(speed/Mathf.Max(.1f,walkReferenceSpeed),.35f,1.6f):next.StartsWith("Roll")?(abilities.DodgeAxis>0?forwardRollClipDuration:rollClipDuration)/Mathf.Max(.1f,abilities.dodgeDuration):1;
  }
  void LateUpdate(){PositionWeapon();GroundModel();ApplyWeaponStyle(GameplayOptions.WeaponSelection);}
  void ApplyWeaponStyle(int style)
  {
   if(appliedWeaponStyle==style||!weapon)return;if(!baseWeaponVisual||baseWeaponVisual.parent!=weapon)CacheWeaponVisual();if(!baseWeaponVisual)return;
   var replacement=style>0?PlayableAvatarCatalog.WeaponModel(style):null;if(style>0&&!replacement)style=0;
   if(selectedWeaponVisual){Destroy(selectedWeaponVisual);selectedWeaponVisual=null;}
   if(baseWeaponRenderers!=null)for(int i=0;i<baseWeaponRenderers.Length;i++)if(baseWeaponRenderers[i])baseWeaponRenderers[i].enabled=style==0&&(baseWeaponRendererStates==null||i>=baseWeaponRendererStates.Length||baseWeaponRendererStates[i]);
   if(style>0)
   {
    var prefab=replacement;if(prefab)
    {
     selectedWeaponVisual=Instantiate(prefab,baseWeaponVisual.parent);selectedWeaponVisual.name="Blaster cosmético · "+PlayableAvatarCatalog.WeaponName(style);selectedWeaponVisual.transform.localPosition=baseWeaponVisual.localPosition;selectedWeaponVisual.transform.localRotation=baseWeaponVisual.localRotation;selectedWeaponVisual.transform.localScale=baseWeaponVisual.localScale;
     foreach(var behaviour in selectedWeaponVisual.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;foreach(var collider in selectedWeaponVisual.GetComponentsInChildren<Collider>(true))collider.enabled=false;
     selectedWeaponVisual.transform.localPosition+=baseWeaponVisual.localRotation*Vector3.Scale(baseWeaponVisual.localScale,PlayableAvatarCatalog.GripCorrection(style));
     PlayableAvatarCatalog.ApplyWeaponMaterial(selectedWeaponVisual,style);
    }
   }
   appliedWeaponStyle=style;
  }
  // The CharacterController hovers by its skin width and the imported models carry a lift,
  // so the soles floated ~20 cm. Measure each model once while standing idle and drop it onto the floor.
  readonly System.Collections.Generic.HashSet<Animator> grounded=new System.Collections.Generic.HashSet<Animator>();
  float idleSince;
  void GroundModel(){
   if(!current||!motor||grounded.Contains(current))return;
   if(state!="Idle"||!motor.isGrounded||jumpWeight>0){idleSince=Time.time;return;}
   if(Time.time-idleSince<.4f)return;
   float floor=transform.position.y+motor.center.y-motor.height*.5f-motor.skinWidth;
   float sole=float.MaxValue;var mesh=new Mesh();
   foreach(var skin in current.GetComponentsInChildren<SkinnedMeshRenderer>()){
    if(!skin.enabled)continue;skin.BakeMesh(mesh,false);var vertices=mesh.vertices;var m=skin.transform.localToWorldMatrix;
    for(int i=0;i<vertices.Length;i++){float y=m.MultiplyPoint3x4(vertices[i]).y;if(y<sole)sole=y;}
   }
   Destroy(mesh);grounded.Add(current);
   float lift=sole-floor;
   if(sole<float.MaxValue&&Mathf.Abs(lift)>.01f&&Mathf.Abs(lift)<.5f)current.transform.position-=Vector3.up*(lift-.01f);
  }
  void PositionWeapon(){
   if((current==male||current==female)&&maleMuzzle&&femaleMuzzle||!weapon||!current||!player||!player.visuals)return;
   var hand=current.GetBoneTransform(HumanBodyBones.RightHand);if(!hand)return;
   if(!weaponSocket||weaponSocket.parent!=hand)AttachWeapon();
  }

  void AttachWeapon(){
   if(maleMuzzle && femaleMuzzle&&(current==male||current==female)){
    player.muzzle=current==female?femaleMuzzle:maleMuzzle;
    weapon=player.muzzle.parent;
    return;
   }
   if(!weapon||!current)return;
   var hand=current.GetBoneTransform(HumanBodyBones.RightHand);if(!hand)return;
   weaponSocket=hand.Find("BlasterSocket");
   if(!weaponSocket){var socket=new GameObject("BlasterSocket");weaponSocket=socket.transform;weaponSocket.SetParent(hand,false);}
   PlayableAvatarCatalog.PlaceWeaponSocket(weaponSocket,current,current==female);
   weaponSocket.localScale=Vector3.one;
   weapon.SetParent(weaponSocket,false);weapon.localPosition=Vector3.zero;weapon.localRotation=Quaternion.identity;
   Vector3 scale=weaponSocket.lossyScale;
   weapon.localScale=new Vector3(weaponScale.x/(Mathf.Abs(scale.x)>.001f?scale.x:1f),weaponScale.y/(Mathf.Abs(scale.y)>.001f?scale.y:1f),weaponScale.z/(Mathf.Abs(scale.z)>.001f?scale.z:1f));

  }
 }
}
