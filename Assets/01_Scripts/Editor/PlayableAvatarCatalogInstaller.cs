#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using Nexoterra.World;

namespace Nexoterra.Editor
{
 [InitializeOnLoad]
 static class PlayableAvatarCatalogInstaller
 {
  const string AssetPath="Assets/Resources/Nexoterra/PlayableAvatarCatalog.asset";
  static readonly string[] Prefabs={
   "Assets/02_Prefabs/Gameplay/Models/Player_Male.prefab",
   "Assets/02_Prefabs/Gameplay/Models/Player_Female.prefab",
   "Assets/02_Prefabs/Gameplay/Models/Enemy1.prefab",
   "Assets/02_Prefabs/Gameplay/Models/Enemy2.prefab",
   "Assets/02_Prefabs/Gameplay/Models/Secuaz_Sir_Black.prefab",
   "Assets/02_Prefabs/Gameplay/Models/Sir_Black.prefab",
   "Assets/02_Prefabs/Gameplay/Models/Sir_Black_2.prefab"
  };
  static readonly string[] Portraits={
   "Assets/Resources/Nexoterra/UI/Player_Male.png",
   "Assets/Resources/Nexoterra/UI/Player_Female.png",
   "Assets/Resources/Nexoterra/UI/Enemy1.png",
   "Assets/Resources/Nexoterra/UI/Enemy2.png",
   "Assets/Resources/Nexoterra/UI/Secuaz_Sir_Black.png",
   "Assets/Resources/Nexoterra/UI/Sir_Black.png",
   "Assets/Resources/Nexoterra/UI/Sir_Black_2.png"
  };
  static readonly string[] WeaponModels={
   "Assets/03_Models/Blast/Blast.fbx",
   "Assets/03_Models/Weapons/Enemies_Blast/tripo_convert_4f205bce-49e3-4c5d-b4ea-1a24e189bd92.fbx",
   "Assets/03_Models/Weapons/Sir_Blast/tripo_convert_7d5f2eca-6b6e-4382-b4fc-25831be78ef2.fbx"
  };
  static readonly string[] WeaponMaterials={
   "Assets/03_Models/Blast/Materials/Blast.mat",
   "Assets/03_Models/Weapons/Enemies_Blast/Blaster.mat",
   "Assets/03_Models/Weapons/Sir_Blast/Blaster.mat"
  };
  static readonly string[] WeaponNames={"BLASTER NEXOTERRA","BLASTER ENEMIGO","BLASTER SIR BLACK"};
  const string PreviewController="Assets/NexoterraWorld/Locomotion/Imported/Player_Animations.controller";
  static PlayableAvatarCatalogInstaller(){EditorApplication.delayCall+=Ensure;}
  static void Ensure()
  {
   if(EditorApplication.isCompiling||EditorApplication.isPlayingOrWillChangePlaymode)return;
   var catalog=AssetDatabase.LoadAssetAtPath<PlayableAvatarCatalog>(AssetPath);bool created=!catalog;
   if(created){Directory.CreateDirectory("Assets/Resources/Nexoterra");catalog=ScriptableObject.CreateInstance<PlayableAvatarCatalog>();}
   if(catalog.models==null||catalog.models.Length!=Prefabs.Length){catalog.models=new GameObject[Prefabs.Length];for(int i=0;i<Prefabs.Length;i++)catalog.models[i]=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs[i]);}
   if(catalog.portraits==null||catalog.portraits.Length!=Portraits.Length){catalog.portraits=new Texture2D[Portraits.Length];for(int i=0;i<Portraits.Length;i++)catalog.portraits[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(Portraits[i]);}
   if(catalog.weaponModels==null||catalog.weaponModels.Length!=WeaponModels.Length){catalog.weaponModels=new GameObject[WeaponModels.Length];for(int i=0;i<WeaponModels.Length;i++)catalog.weaponModels[i]=AssetDatabase.LoadAssetAtPath<GameObject>(WeaponModels[i]);}
   if(catalog.weaponMaterials==null||catalog.weaponMaterials.Length!=WeaponMaterials.Length)catalog.weaponMaterials=new Material[WeaponMaterials.Length];for(int i=0;i<WeaponMaterials.Length;i++)catalog.weaponMaterials[i]=AssetDatabase.LoadAssetAtPath<Material>(WeaponMaterials[i]);
   catalog.weaponDisplayNames=(string[])WeaponNames.Clone();catalog.previewController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(PreviewController);
   if(System.Array.Exists(catalog.models,p=>!p)||System.Array.Exists(catalog.portraits,p=>!p)||System.Array.Exists(catalog.weaponModels,p=>!p)||System.Array.Exists(catalog.weaponMaterials,p=>!p)||!catalog.previewController){Debug.LogWarning("No se generó el catálogo: falta un modelo/retrato/avatar, material de blaster o controlador de animación.");if(created)Object.DestroyImmediate(catalog);return;}
   if(created)AssetDatabase.CreateAsset(catalog,AssetPath);else EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
  }
 }
}
#endif
