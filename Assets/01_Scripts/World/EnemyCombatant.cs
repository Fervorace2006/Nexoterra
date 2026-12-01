using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
namespace Nexoterra.World
{
 public sealed class EnemyCombatant : MonoBehaviour, IDamageReceiver
 {
  public static readonly HashSet<EnemyCombatant> Active=new HashSet<EnemyCombatant>();
  [Min(1)] public float maxHealth=160;
  public string displayName="Enemigo";
  public Transform visualRoot;
  [Min(0)] public float corpseLifetime=8;
  public Texture2D portrait;
  public float LastDamageTime {get;private set;}=float.NegativeInfinity;
  float diedAt;
  Renderer[] hiddenRenderers;
  Collider[] hiddenColliders;
  public UnityEvent onDeath=new UnityEvent();
  public float Health {get;private set;}
  public bool IsDead=>Health<=0;
  public bool IsBurning=>burnRemaining>0&&!IsDead;
  public bool IsKnockedDown=>!IsDead&&(downRemaining>0||(Controls&&Controls.KnockdownPose!=null));
  public bool IsStunned=>stunRemaining>0&&!IsDead;
  public float SpeedMultiplier=>slowRemaining>0?slowFactor:1;
  public bool CanAct=>!IsDead&&!IsKnockedDown&&!IsStunned&&(!Controls||Controls.StoneRemaining<=0);
  public EnemyControlEffects Controls {get;private set;}
  public bool CanMove=>CanAct&&(!Controls||Controls.CanMove);
  public bool CanShoot=>CanAct&&(!Controls||Controls.CanShoot);
  float burnRemaining,burnRate,slowRemaining,slowFactor=1,downRemaining,stunRemaining;
  Vector3 knockVelocity;
  Quaternion upright;
  ParticleSystem status;GameObject burnVisual;bool corruptedBurn;
  int lastStatus;
  static GUIStyle label;
  Transform healthHead;
  Collider healthBody;CharacterController motor;NativeEnemyAnimation nativeAnimation;EnemyShooter shooter;

  void Start()
  {
   var animator=GetComponentInChildren<Animator>();
   if(animator && animator.isHuman) healthHead=animator.GetBoneTransform(HumanBodyBones.Head);
   healthBody=GetComponent<Collider>();
   motor=GetComponent<CharacterController>();nativeAnimation=GetComponent<NativeEnemyAnimation>();shooter=GetComponent<EnemyShooter>();
  }
  void Awake(){Controls=GetComponent<EnemyControlEffects>();if(!Controls)Controls=gameObject.AddComponent<EnemyControlEffects>();Health=maxHealth;upright=visualRoot?visualRoot.localRotation:Quaternion.identity;}
  void OnEnable(){Active.Add(this);}
  public void ReceiveSlug(SlugDefinition slug,Vector3 direction,bool transformed,bool golden=false)
  {
   if(IsDead||slug==null||TechShield.Protects(transform))return;
   if(SlugCatalog.BaseSpecies(slug.id)!="Elemental_Tierra")Controls.CancelStone();
   bool earth=SlugCatalog.BaseSpecies(slug.id)=="Elemental_Tierra";
   if(EnemyControlEffects.CausesKnockdown(slug.id)&&!earth)Controls.BeginKnockdown();
   float multiplier=golden?1.1f:1f;
   if(!transformed){Damage(Mathf.Max(0,slug.ImpactDamage(golden)));return;}
   Controls.Apply(slug.id,direction);if(earth)knockVelocity=Vector3.zero;var p=golden?slug.Combat.WithDamageMultiplier(multiplier):slug.Combat;Damage(Mathf.Max(0,slug.ImpactDamage(golden)));if(IsDead)return;
   if(p.burnDuration>0){corruptedBurn=slug.id.StartsWith("Malvada_");burnRemaining=Mathf.Max(burnRemaining,p.burnDuration);burnRate=Mathf.Max(burnRate,p.burnDamagePerSecond);}
   if(p.slowDuration>0){slowFactor=slowRemaining>0?Mathf.Min(slowFactor,p.slowMultiplier):p.slowMultiplier;slowRemaining=Mathf.Max(slowRemaining,p.slowDuration);}
   if(!earth)downRemaining=Mathf.Max(downRemaining,p.knockdownDuration);stunRemaining=Mathf.Max(stunRemaining,p.stunDuration);
   direction.y=0;if(direction.sqrMagnitude<.01f)direction=transform.forward;
   if(p.knockbackSpeed>0&&!earth)knockVelocity=direction.normalized*p.knockbackSpeed;
   RefreshVisuals();
  }
  public void ReceiveDamage(float amount){Damage(Mathf.Max(0,amount));}
  void Damage(float amount)
  {
   if(IsDead||TechShield.Protects(transform))return;if(amount>0)LastDamageTime=Time.time;Health=Mathf.Max(0,Health-amount);
   if(IsDead){diedAt=Time.time;burnRemaining=slowRemaining=downRemaining=stunRemaining=0;knockVelocity=Vector3.zero;RefreshVisuals();onDeath.Invoke();}
  }
  public void Advance(float dt)
  {
   dt=Mathf.Max(0,dt);if(IsDead)return;
   if(burnRemaining>0){float active=Mathf.Min(dt,burnRemaining);burnRemaining=Mathf.Max(0,burnRemaining-dt);Damage(active*burnRate);if(burnRemaining<=0)burnRate=0;}
   slowRemaining=Mathf.Max(0,slowRemaining-dt);downRemaining=Mathf.Max(0,downRemaining-dt);stunRemaining=Mathf.Max(0,stunRemaining-dt);
   if(knockVelocity.sqrMagnitude>.01f)
   {
    Vector3 delta=knockVelocity*((1-Mathf.Exp(-7*dt))/7);knockVelocity*=Mathf.Exp(-7*dt);
    float distance=delta.magnitude;
    if(motor&&motor.enabled)motor.Move(delta.normalized*distance);else transform.position+=delta.normalized*distance;
   }
   RefreshVisuals();
  }
  void Update(){Advance(Time.deltaTime);if(IsBurning&&!burnVisual)burnVisual=ImportedSlugVfx.BurningCharacter(transform);if(corruptedBurn&&burnVisual)ImportedSlugVfx.Tint(burnVisual,new Color(.15f,1,.55f));if(!IsBurning&&burnVisual)Destroy(burnVisual);}
  void LateUpdate()
  {
   if(visualRoot)visualRoot.localRotation=Quaternion.Slerp(visualRoot.localRotation,upright*Quaternion.Euler(0,0,(IsDead||IsKnockedDown)&&!nativeAnimation?82:0),1-Mathf.Exp(-12*Time.deltaTime));
  }
  void RefreshVisuals()
  {
   int current=IsBurning?1:SpeedMultiplier<1&&!IsDead?2:IsKnockedDown||IsStunned?3:0;if(current==lastStatus)return;lastStatus=current;
   if(status){status.Stop(true,ParticleSystemStopBehavior.StopEmitting);Destroy(status.gameObject,.7f);status=null;}
   if(current!=0)status=SlugFlightEffects.Status(transform,current==1?new Color(1,.3f,.04f):current==2?new Color(.25f,.75f,1):new Color(1,.85f,.25f));
  }
  public void Revive(){if(Controls)Controls.ResetEffects();Health=maxHealth;burnRemaining=slowRemaining=downRemaining=stunRemaining=burnRate=0;slowFactor=1;knockVelocity=Vector3.zero;RefreshVisuals();}
  void HideCorpse()
  {
   if(hiddenRenderers!=null)return;
   hiddenRenderers=System.Array.FindAll(GetComponentsInChildren<Renderer>(),r=>r.enabled);
   hiddenColliders=System.Array.FindAll(GetComponentsInChildren<Collider>(),c=>c.enabled);
   foreach(var r in hiddenRenderers)r.enabled=false;
   foreach(var c in hiddenColliders)c.enabled=false;
  }
  void FixedUpdate(){if(IsDead&&Time.time-diedAt>=corpseLifetime)HideCorpse();else if(!IsDead&&hiddenRenderers!=null){foreach(var r in hiddenRenderers)if(r)r.enabled=true;foreach(var c in hiddenColliders)if(c)c.enabled=true;hiddenRenderers=null;hiddenColliders=null;}}
  void DrawLegacyWorldBar()
  {
   if(GameSession.Blocked)return;if(shooter&&shooter.boss)return;
   var cam=Camera.main;if(!cam||Vector3.Distance(cam.transform.position,transform.position)>45)return;
   Vector3 anchor=transform.position+Vector3.up*1.9f;
   if(healthHead) anchor=healthHead.position+Vector3.up*.28f;
   else if(healthBody) anchor=new Vector3(healthBody.bounds.center.x,healthBody.bounds.max.y+.1f,healthBody.bounds.center.z);
   var p=cam.WorldToScreenPoint(anchor);if(p.z<=0)return;
   if(label==null)label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=12};
   float width=Mathf.Clamp(760f/p.z,44f,96f);float height=width>64?12:9;
   NexoHud.LifeBar(new Rect(p.x-width*.5f,Screen.height-p.y-height,width,height),Health/maxHealth,Health/maxHealth,IsBurning?new Color(1,.45f,.1f):NexoHud.EnemyLife);
  }
  void OnDisable(){Active.Remove(this);if(status)status.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
 }
}

