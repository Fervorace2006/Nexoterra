using System.Collections.Generic;
using UnityEngine;
namespace Nexoterra.World
{
    public static class SlugGoldVisual
    {
        static readonly Color GoldColor=new Color(1f,.67f,.12f,1f);
        static readonly Color GoldEmission=new Color(.18f,.075f,.006f,1f);
        public static void Apply(GameObject target)
        {
            if(!target)return;
            foreach(var renderer in target.GetComponentsInChildren<Renderer>(true))
            {
                var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);
                block.SetColor("_Color",GoldColor);block.SetColor("_BaseColor",GoldColor);block.SetColor("_EmissionColor",GoldEmission);
                renderer.SetPropertyBlock(block);
            }
        }
    }
    public sealed class WildSlug : MonoBehaviour
    {
        public static readonly HashSet<WildSlug> Active=new HashSet<WildSlug>();
        public string species;
        public float roamRadius=4,hopHeight=.32f,hopDuration=.55f,hopDistance=.85f;
        public bool adopted;
        public bool golden;
        Rect habitat;
        bool freeRoaming;
        public void SetHabitat(Rect bounds,bool roam){habitat=bounds;freeRoaming=roam;}
        public void SetGolden(bool value){golden=value;if(golden)SlugGoldVisual.Apply(gameObject);}
        Vector3 home,target,hopStart,hopEnd,visualScale;
        float changeAt,pause,hopTime;
        Transform visual;
        Animator animator;
        bool moving,hopping;
        void Awake()
        {
            var stats=GetComponentInChildren<SlugPrefabStats>();if(stats){hopHeight=stats.hopHeight;hopDuration=stats.hopDuration;hopDistance=stats.hopDistance;}
            home=transform.position;target=home;animator=GetComponentInChildren<Animator>();
            if(transform.childCount>0){visual=transform.GetChild(0);Fit(transform,visual);visualScale=visual.localScale;}
            pause=Random.Range(.1f,1.2f);
        }
        // Every slug in the world uses the same size as the ones released from the inventory.
        public const float Height=.35f;
        public static void Fit(Transform root,Transform visual)
        {
            Bounds b=default;bool any=false;
            foreach(var r in visual.GetComponentsInChildren<Renderer>())
            {
                if(!r.enabled||r is ParticleSystemRenderer||r is TrailRenderer||r is LineRenderer)continue;
                if(!any){b=r.bounds;any=true;}else b.Encapsulate(r.bounds);
            }
            if(!any||b.size.y<.001f)return;
            // Scale about the visual's pivot, then move it so the bottom-center sits on the root.
            float k=Height/b.size.y;Vector3 pivot=visual.position,bottom=new Vector3(b.center.x,b.min.y,b.center.z);
            visual.localScale*=k;
            visual.position+=root.position-(pivot+(bottom-pivot)*k);
        }
        void OnEnable(){Active.Add(this);SlugAmbientSoundManager.Register(transform);}
        void OnDisable(){Active.Remove(this);SlugAmbientSoundManager.Unregister(transform);}
        void Update(){Advance(Time.deltaTime);}
        public void Advance(float dt)
        {
            if(adopted)return;
            if(!hopping&&Time.time>changeAt)
            {
                Vector2 offset=Random.insideUnitCircle*(freeRoaming?18f:roamRadius);
                target=(freeRoaming?transform.position:home)+new Vector3(offset.x,0,offset.y);
                if(freeRoaming){target.x=Mathf.Clamp(target.x,habitat.xMin,habitat.xMax);target.z=Mathf.Clamp(target.z,habitat.yMin,habitat.yMax);}
                moving=Random.value>.2f;changeAt=Time.time+Random.Range(3,6);
                if(animator&&animator.runtimeAnimatorController)animator.CrossFade(moving?"Walk":"Idle",.15f);
            }
            if(!hopping)
            {
                pause-=dt;if(!moving||pause>0)return;
                Vector3 delta=target-transform.position;delta.y=0;
                if(delta.magnitude<.2f){moving=false;return;}
                if(!SlugHop.Plan(transform.position,target,hopDistance,hopHeight,0,out hopEnd)){moving=false;changeAt=0;return;}
                // Keep wild creatures out of the lake beds.
                if((hopEnd.y<-.15f&&!GetComponent<EnemySlugLoot>()) || (freeRoaming && !habitat.Contains(new Vector2(hopEnd.x,hopEnd.z))) || (!freeRoaming && Vector2.Distance(new Vector2(hopEnd.x,hopEnd.z),new Vector2(home.x,home.z))>roamRadius)){moving=false;return;}
                hopStart=transform.position;hopTime=0;hopping=true;
                var direction=hopEnd-hopStart;direction.y=0;transform.rotation=Quaternion.LookRotation(direction);
            }
            hopTime+=dt;float t=Mathf.Clamp01(hopTime/hopDuration);
            transform.position=SlugHop.Sample(hopStart,hopEnd,t,hopHeight);
            if(visual){float squash=1-.15f*Mathf.Abs(2*t-1);visual.localScale=Vector3.Scale(visualScale,new Vector3(1/squash,squash,1/squash));}
            if(t>=1){hopping=false;pause=Random.Range(.12f,.45f);if(visual)visual.localScale=visualScale;}
        }
        public void Adopt(){adopted=true;Active.Remove(this);gameObject.SetActive(false);}
    }
}
