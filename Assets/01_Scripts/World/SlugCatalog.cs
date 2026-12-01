using System;
using UnityEngine;

namespace Nexoterra.World
{
    [Serializable]
    public sealed class SlugDefinition
    {
        public string id, displayName;
        public GameObject normal, transformed;
        public Texture2D portrait;
        public Color accent=Color.cyan;
        public bool unique;
        public bool IsElemental=>SlugCatalog.BaseSpecies(id).StartsWith("Elemental_");
        public SlugCombatProfile combat;
        public bool combatConfigured;
        public bool usePrefabCombat=true;
        public float ImpactDamage(bool golden=false){return Combat.impactDamage*(golden?1.1f:1f);}
        public SlugCombatProfile Combat
        {
            get
            {
                var stats=usePrefabCombat&&normal?normal.GetComponent<SlugPrefabStats>():null;
                var configured=stats&&stats.combat!=null?stats.combat:combatConfigured&&combat!=null?combat:SlugCombatProfile.Default(id);
                var profile=configured.WithDamageMultiplier(1f);
                string species=SlugCatalog.BaseSpecies(id);
                if(species.StartsWith("Elemental_"))profile.impactDamage=species=="Elemental_Energia"?35f:45f;
                else
                {
                    profile.impactDamage=30f;
                }
                if(id.StartsWith("Malvada_"))profile.impactDamage+=5f;
                return profile;
            }
        }
    }

    [CreateAssetMenu(menuName="Nexoterra/Catalogo de babosas")]
    public sealed class SlugCatalog : ScriptableObject
    {
        public SlugDefinition[] species=Array.Empty<SlugDefinition>();
        public static string BaseSpecies(string id)=>Canonical(id.Replace("Malvada_",""));
        public static string Canonical(string id)=>id=="Burpy"?"Infierno":id=="Malvada_Elemental_Energia"?"Elemental_Energia":id;
        public SlugDefinition Find(string id)=>Array.Find(species,s=>s.id==Canonical(id));
    }
}
