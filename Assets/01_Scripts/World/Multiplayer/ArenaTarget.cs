using UnityEngine;
using System.Collections.Generic;
namespace Nexoterra.World
{
 public sealed class ArenaTarget : MonoBehaviour
 {
  public static readonly HashSet<ArenaTarget> Active=new HashSet<ArenaTarget>();
  public ulong clientId;
  void OnEnable(){Active.Add(this);}
  void OnDisable(){Active.Remove(this);}
 }
}
