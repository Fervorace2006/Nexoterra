using UnityEngine;
namespace Nexoterra.World
{
 public sealed class NativeEnemyAnimation : MonoBehaviour
 {
  public float walkReferenceSpeed=2.2f;float aimWeight;
  public Animator animator;public Vector3 grip;public Quaternion gripRotation=Quaternion.identity;public Vector3 weaponSocketOffset=new Vector3(0,-.025f,.04f);
  public bool copyPlayerGrip=true;
  Transform weaponSocket,hips,spine;
  bool backpedalling;
  float strideYaw,animationMotionSpeed;
  EnemyShooter ai;EnemyCombatant health;CharacterController motor;string state;float dodge,ready,reloadRemaining;Vector3 direction;
  public bool IsDodging=>dodge>0;
  string pending;float pendingSince;Vector3 travelDir;float nextThreatScan;
  void Start()
  {
   ai=GetComponent<EnemyShooter>();health=GetComponent<EnemyCombatant>();motor=GetComponent<CharacterController>();
   if(!animator)animator=GetComponentInChildren<Animator>(true);
   if(animator)animator.applyRootMotion=false;
   if(animator&&animator.isHuman){hips=animator.GetBoneTransform(HumanBodyBones.Hips);spine=animator.GetBoneTransform(HumanBodyBones.Spine);}
   AttachWeapon();
  }
  public void CancelReload(){reloadRemaining=0;if(!animator)return;int upper=animator.GetLayerIndex("AimUpperBody");if(upper>=0)animator.CrossFadeInFixedTime("AimPose",.1f,upper);}
  public void Reload(){reloadRemaining=1.67f;if(!animator)return;int layer=animator.GetLayerIndex("AimUpperBody");if(layer>=0){animator.SetLayerWeight(layer,1);animator.CrossFadeInFixedTime("ReloadUpper",.09f,layer);}}
  void Update()
  {
   if(!animator||GameSession.Blocked)return;
   if(!health.CanMove)dodge=0;
   if(reloadRemaining>0){reloadRemaining=Mathf.Max(0,reloadRemaining-Time.deltaTime);if(reloadRemaining==0){int upper=animator.GetLayerIndex("AimUpperBody");if(upper>=0)animator.CrossFadeInFixedTime("AimPose",.12f,upper);}}
   // Only the boss may evade; regular soldiers never enter a roll state.
   if((ai.boss||name.Contains("Secuaz"))&&health.CanMove&&Time.time>=ready&&dodge<=0)
   {
    // Bosses and the minion roll away from an incoming player slug (reaction window ~0.25 s).
    if(Time.time>=nextThreatScan){nextThreatScan=Time.time+.1f;
      foreach(var shot in SlugProjectile.ActiveInFlight){
      if(!shot||shot.Hostile||shot.IsReturning)continue;var to=transform.position+Vector3.up-shot.transform.position;
      if(to.magnitude<7&&Vector3.Dot(shot.Direction,to.normalized)>.82f&&Random.value<.8f){
       var side=Vector3.Cross(Vector3.up,shot.Direction).normalized*(Random.value>.5f?1:-1);
       direction=side;dodge=PlayerAbilities.QuickRollDuration;ready=Time.time+13.5f;if((name.Contains("Sir Black")||name.Contains("Sir_Black"))&&!name.Contains("Secuaz"))TechShield.Activate(transform,1.4f,1.1f);break;}}}
   }
   if(dodge>0){motor.Move(direction*(3.675f*Mathf.Min(Time.deltaTime,dodge)/PlayerAbilities.QuickRollDuration));dodge=Mathf.Max(0,dodge-Time.deltaTime);}
   // Smooth the controller's frame-to-frame velocity noise before choosing and pacing locomotion.
   // CharacterController contact and tactical stops can otherwise flicker Idle/Walk and jerk the gait.
   animationMotionSpeed=Mathf.MoveTowards(animationMotionSpeed,ai.MotionSpeed,Mathf.Max(.1f,walkReferenceSpeed*8f)*Time.deltaTime);
   bool incapacitated=health.IsKnockedDown||health.IsStunned;
   bool resistingWind=health.Controls&&health.Controls.WindRemaining>0&&ai.IsPursuing;
   string movement=resistingWind?"Run":animationMotionSpeed<=.12f?"Idle":ai.IsPursuing && health.SpeedMultiplier>=.99f?"Run":"Walk";
   float desiredYaw=0;
   if(ai.IsPursuing && !resistingWind && animationMotionSpeed>.12f)
   {
    // Low-pass the travel direction: hits, knockback and tactic changes made it jump frame to frame.
    var v=ai.MotionVelocity;v.y=0;if(v.sqrMagnitude>.04f)travelDir=Vector3.Slerp(travelDir.sqrMagnitude>.01f?travelDir:v.normalized,v.normalized,1-Mathf.Exp(-6f*Time.deltaTime));
    Vector3 local=transform.InverseTransformDirection(travelDir.sqrMagnitude>.01f?travelDir.normalized:transform.forward);
    if(local.z<-.32f)backpedalling=true;
    else if(local.z>-.08f)backpedalling=false;
    if(backpedalling){movement="WalkBack";local=-local;}
    desiredYaw=Mathf.Clamp(Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg,-70f,70f);
   }
   else backpedalling=false;
   string knockdown=health.Controls?health.Controls.KnockdownPose:null;
   string next=health.IsDead?"Death":knockdown!=null?knockdown:incapacitated?"Idle":IsDodging?(Vector3.Dot(direction,transform.right)<0?"RollLeft":"RollRight"):movement;
   bool stepping=next=="Walk"||next=="WalkBack"||next=="Run";
   // Ease the hip twist in and out (never snap), so stops and hits do not jerk the body.
   strideYaw=Mathf.MoveTowardsAngle(strideYaw,ai.IsPursuing&&stepping&&!health.IsDead?desiredYaw:0,240f*Time.deltaTime);
   aimWeight=Mathf.MoveTowards(aimWeight,ai.IsAiming&&!health.IsDead&&!incapacitated&&!IsDodging?1:0,Time.deltaTime/.2f);int aimLayer=animator.GetLayerIndex("AimUpperBody");if(aimLayer>=0)animator.SetLayerWeight(aimLayer,incapacitated?0:Mathf.Max(aimWeight,reloadRemaining>0?1:0));
   // Hysteresis: Idle/Walk/Run/WalkBack must hold for 0.18 s before switching, so speed noise
   // (steering, slopes) does not restart the clip every few frames and make the walk stutter.
   bool loco=next=="Idle"||next=="Walk"||next=="Run"||next=="WalkBack";
   bool locoNow=state=="Idle"||state=="Walk"||state=="Run"||state=="WalkBack";
   if(next!=pending){pending=next;pendingSince=Time.time;}
   bool settle=!(loco&&locoNow)||Time.time-pendingSince>=.18f;
   if(next!=state&&settle){animator.CrossFadeInFixedTime(next,.15f);state=next;}
   animator.speed=knockdown!=null?1:health.Controls&&health.Controls.FreezeRemaining>0?0:next.StartsWith("Roll")?(40f/30f)/PlayerAbilities.QuickRollDuration:reloadRemaining>0?1:(state=="Walk"||state=="WalkBack")?Mathf.Clamp(animationMotionSpeed/Mathf.Max(.1f,walkReferenceSpeed),.25f,1.8f):1;
  }
  void LateUpdate()
  {
   // Turn the animated stride into the travel direction while retaining the aiming pose.
   if(hips&&spine&&Mathf.Abs(strideYaw)>.01f&&!GameSession.Blocked&&animator.speed>0)
   {
    Quaternion upperPose=spine.rotation;
    hips.rotation=Quaternion.AngleAxis(strideYaw,Vector3.up)*hips.rotation;
    spine.rotation=upperPose;
   }
   if(!animator||!ai||!ai.weapon)return;var hand=animator.GetBoneTransform(HumanBodyBones.RightHand);if(!hand)return;
   if(!weaponSocket||weaponSocket.parent!=hand)AttachWeapon();if(!weaponSocket)return;
  }
  void AttachWeapon()
  {
   if(!animator||!ai||!ai.weapon)return;var hand=animator.GetBoneTransform(HumanBodyBones.RightHand);if(!hand)return;
   Vector3 scale=ai.weapon.lossyScale;weaponSocket=hand.Find("BlasterSocket");
   if(!weaponSocket){var socket=new GameObject("BlasterSocket");weaponSocket=socket.transform;weaponSocket.SetParent(hand,false);}
   weaponSocket.localScale=Vector3.one;
   weaponSocket.localPosition=grip;
   weaponSocket.localRotation=gripRotation;
   var player=FindAnyObjectByType<NativePlayerAnimation>();
   if(copyPlayerGrip && player && player.maleMuzzle && player.maleGrip.sqrMagnitude>.000001f)
   {
    // The installer calibrates every wrist against the same aim pose and offset.
    // Transfer the edited weapon transform between those wrist coordinate systems.
    var reference=player.maleMuzzle.parent;
    Quaternion wristBasis=gripRotation*Quaternion.Inverse(player.maleGripRotation);
    float wristScale=grip.magnitude/player.maleGrip.magnitude;
    weaponSocket.localPosition=wristBasis*(reference.localPosition*wristScale);
    weaponSocket.localRotation=wristBasis*reference.localRotation;
   }
   ai.weapon.SetParent(weaponSocket,false);ai.weapon.localPosition=Vector3.zero;ai.weapon.localRotation=Quaternion.identity;
   Vector3 s=weaponSocket.lossyScale;ai.weapon.localScale=new Vector3(scale.x/Mathf.Max(.001f,s.x),scale.y/Mathf.Max(.001f,s.y),scale.z/Mathf.Max(.001f,s.z));
  }
 }
}

