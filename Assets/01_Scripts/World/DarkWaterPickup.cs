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
   if(Physics.Raycast(position+Vector3.up*2,Vector3.down,out var hit,6,SlugHop.WorldMask,QueryTriggerInteraction.Ignore))position=hit.point;
   Instantiate(prefab,position+Vector3.up*.55f,Quaternion.Euler(0,Random.Range(0,360f),0)).name="Agua oscura (recogible)";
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
   if(Vector3.Distance(player.position+Vector3.up*.6f,transform.position)<1.7f)
   {
    inventory.darkWater++;NexoAudio.Play("slug_ready",1f,.02f);
    player.GetComponent<NexoterraThirdPerson>().Notify("Agua oscura +1  ·  total "+inventory.darkWater);
    Destroy(gameObject);
   }
  }
 }
}
