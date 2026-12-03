using UnityEngine;
namespace Nexoterra.World
{
 // Red canister of dark water dropped by defeated enemies (campaign level 3 onward, ~35 %).
 // Walking over it adds one dark water (used with J to turn a slug evil).
 public sealed class DarkWaterPickup : MonoBehaviour
 {
  public const float DropChance=.35f;public const int FirstLevelIndex=2;   // third level (Galería acuática)
  Vector3 basePos;float born;Transform player;SlugInventory inventory;
  public static void TryDrop(Vector3 position)
  {
   var level=CampaignLevel.Current;
   if(!level||level.index<FirstLevelIndex||ArenaSession.Current||Random.value>DropChance)return;
   var prefab=Resources.Load<GameObject>("Nexoterra/Pickups/AguaOscura");if(!prefab)return;
   // Snap to the real ground: skip the dead enemy's own colliders and anything that is not terrain-like.
   foreach(var hit in System.Linq.Enumerable.OrderBy(Physics.RaycastAll(position+Vector3.up*3,Vector3.down,12,SlugHop.WorldMask,QueryTriggerInteraction.Ignore),h=>h.distance))
   {if(hit.collider.GetComponentInParent<EnemyCombatant>()||hit.collider.GetComponentInParent<CharacterController>()||hit.normal.y<.5f)continue;position=hit.point;break;}
   Instantiate(prefab,position+Vector3.up*.3f,Quaternion.Euler(0,Random.Range(0,360f),0)).name="Agua oscura (recogible)";
  }
  void Start()
  {
   basePos=transform.position;born=Time.time;
   var p=FindAnyObjectByType<NexoterraThirdPerson>();if(p){player=p.transform;inventory=p.GetComponent<SlugInventory>();}
   Destroy(gameObject,90);   // does not litter the level forever
  }
  void Update()
  {
   transform.position=basePos+Vector3.up*(Mathf.Sin((Time.time-born)*2.4f)*.12f);
   transform.Rotate(0,70*Time.deltaTime,0,Space.World);
   if(!player||!inventory||Time.time-born<.6f)return;
   var d=transform.position-player.position;
   if(new Vector2(d.x,d.z).magnitude<1.6f&&d.y>-1.5f&&d.y<2.5f)
   {
    inventory.darkWater++;NexoAudio.Play("slug_ready",1f,.02f);
    player.GetComponent<NexoterraThirdPerson>().Notify("Agua oscura +1  ·  total "+inventory.darkWater);
    Destroy(gameObject);
   }
  }
 }
}
