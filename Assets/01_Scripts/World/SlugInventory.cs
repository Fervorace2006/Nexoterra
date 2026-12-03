using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nexoterra.World
{
    public sealed class SlugInventory : MonoBehaviour
    {
        public SlugCatalog catalog;
        public float transformationDistance=8,projectileSpeed=24;
        public bool persist=true;
        public List<string> owned=new List<string>();
        public List<bool> goldenOwned=new List<bool>();
        public int[] equipped={-1,-1,-1,-1,-1,-1};
        public int selected;
        int lastSavedSelection=-1;
        public bool IsOpen { get; private set; }
        public bool PointerOverBar
        {
            get
            {
                var mouse=Mouse.current;if(mouse==null)return false;
                float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
                Vector2 p=mouse.position.ReadValue();p.y=Screen.height-p.y;p-=new Vector2((Screen.width-1280*scale)*.5f,(Screen.height-720*scale)*.5f);p/=scale;
                return new Rect(380,588,524,116).Contains(p)||new Rect(1070,654,190,48).Contains(p);
            }
        }
        [Min(.5f)] public float docHealingRadius=6;
        public int darkWater;
        public int Count=>owned.Count;
        readonly Dictionary<string,SlugProjectile> travelling=new Dictionary<string,SlugProjectile>();
        readonly RaycastHit[] targetHits=new RaycastHit[32];
        public bool IsBusy(string species)=>travelling.Values.Any(s=>s&&s.Species==species)||(GetComponent<CorruptionCompanion>()&&GetComponent<CorruptionCompanion>().IsLoose(species));
        public SlugProjectile Travelling(string species)=>travelling.Values.FirstOrDefault(s=>s&&s.Species==species);
        // Each owned copy is tracked on its own (key "o<ownedIndex>"), so identical slugs never share a return bar.
        static string OwnedKey(int ownedIndex)=>"o"+ownedIndex;
        public SlugProjectile TravellingOwned(int ownedIndex)=>ownedIndex>=0&&travelling.TryGetValue(OwnedKey(ownedIndex),out var s)&&s?s:null;
        public bool IsOwnedBusy(int ownedIndex)
        {
            if(ownedIndex<0||ownedIndex>=owned.Count)return false;if(TravellingOwned(ownedIndex))return true;
            var companion=GetComponent<CorruptionCompanion>();return companion&&companion.LooseOwnedIndex(ownedIndex);
        }
        public bool SelectedBusy=>selected>=0&&selected<equipped.Length&&IsOwnedBusy(equipped[selected]);
        public void ChangeTravellingSpecies(string previous,string next,SlugProjectile slug)
        {
            if(!travelling.Values.Contains(slug))return;
            var key=travelling.FirstOrDefault(pair=>pair.Value==slug).Key;
            if(key!=null&&key.StartsWith("o")&&int.TryParse(key.Substring(1),out int idx)&&idx<owned.Count){owned[idx]=next;return;}
            int index=owned.IndexOf(previous);if(index>=0)owned[index]=next;
            RemoveTravelling(slug);travelling[next+"#"+Guid.NewGuid().ToString("N")]=slug;
        }
        void RemoveTravelling(SlugProjectile slug)
        {
            foreach(var key in travelling.Where(pair=>pair.Value==slug).Select(pair=>pair.Key).ToArray())travelling.Remove(key);
        }
        public void Recover(string species,SlugProjectile slug)
        {
            if(!travelling.Values.Contains(slug))return;
            RemoveTravelling(slug);Status=(catalog.Find(species)?.displayName??species)+" ha regresado. Lista para lanzar.";
        }
        public void ReleaseLost(string species,SlugProjectile slug){RemoveTravelling(slug);}
        public string Status { get; private set; }="Alimenta una babosa con F para incorporarla.";
        NexoterraThirdPerson player;
        Vector2 scroll;bool onlyElementals;int previewIndex=-1;
        GUIStyle text,small,heading,center;
        Texture2D mushroomIcon,backpackIcon,darkWaterIcon;
        static readonly Color Ink=new Color(.025f,.065f,.085f,.97f),Teal=new Color(.02f,.35f,.40f),Gold=new Color(1,.62f,.13f);
        [Serializable] sealed class SaveData { public int version=1; public List<string> owned; public bool[] goldenOwned; public int[] equipped; public int selected; }
        string SavePath=>Path.Combine(Application.persistentDataPath,"nexoterra-slugs-v1.json");
        void Awake(){player=GetComponent<NexoterraThirdPerson>();if(persist&&!GetComponent<GameSession>())Load();}
        public void SetOpen(bool value)
        {
            IsOpen=value;
            Cursor.lockState=value?CursorLockMode.None:CursorLockMode.Locked;Cursor.visible=value;
        }
        void Update()
        {
            if(GameSession.Blocked)return;
            int selectionBefore=selected;
            var k=Keyboard.current;var m=Mouse.current;
            if(k!=null&&(k.leftAltKey.wasPressedThisFrame||k.rightAltKey.wasPressedThisFrame)||NexoInput.Backpack)SetOpen(!IsOpen);
            if(!GameSession.Current&&k!=null&&k.escapeKey.wasPressedThisFrame&&IsOpen){SetOpen(false);Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
            if(k!=null){var keys=new[]{k.digit1Key,k.digit2Key,k.digit3Key,k.digit4Key,k.digit5Key,k.digit6Key};for(int i=0;i<6;i++)if(keys[i].wasPressedThisFrame)selected=i;}
            if(IsOpen)PadBackpack();else padHeld=-1;
            if(!IsOpen&&NexoInput.Cycle!=0)selected=(selected+(NexoInput.Cycle>0?1:5))%6;
            if(!IsOpen&&NexoInput.Slot>=0)selected=NexoInput.Slot;
            if(!IsOpen&&m!=null&&Mathf.Abs(m.scroll.ReadValue().y)>.01f)selected=(selected+(m.scroll.ReadValue().y>0?5:1))%6;
            if(selected!=selectionBefore)Save();
        }
        public bool HasSpecies(string species)=>owned.Exists(id=>SlugCatalog.BaseSpecies(id)==SlugCatalog.BaseSpecies(species));
        public bool Add(string species,bool golden=false)
        {
            species=SlugCatalog.Canonical(species);
            var definition=catalog?catalog.Find(species):null;
            if(definition!=null&&definition.unique&&HasSpecies(species)){Status="Ya domesticaste esta criatura única.";return false;}
            if(catalog==null||catalog.Find(species)==null){Status="Esta especie aún no está registrada.";return false;}
            owned.Add(species);goldenOwned.Add(golden);int index=owned.Count-1;
            int empty=Array.IndexOf(equipped,-1);if(empty>=0){equipped[empty]=index;selected=empty;}
            Status=catalog.Find(species).displayName+(empty>=0?" equipada.":" guardada en la mochila.");if(!GameSession.Current)Save();return true;
        }
        public bool Equip(int ownedIndex,int slot)
        {
            if(ownedIndex<0||ownedIndex>=owned.Count||slot<0||slot>=6)return false;
            int previous=Array.IndexOf(equipped,ownedIndex),displaced=equipped[slot];
            if(previous>=0)equipped[previous]=displaced;
            equipped[slot]=ownedIndex;selected=slot;Status="Equipamiento actualizado.";Save();return true;
        }
        public SlugDefinition SelectedDefinition()
        {
            if(equipped==null||equipped.Length!=6||selected<0||selected>=6)return null;
            int index=equipped[selected];return index>=0&&index<owned.Count?catalog.Find(owned[index]):null;
        }
        // Enemy under the crosshair (screen center) within 60 m, used to lock the slug's homing.
        Transform TargetUnderCrosshair()
        {
            var cam=Camera.main;if(!cam)return null;
            var ray=cam.ViewportPointToRay(new Vector3(.5f,.5f));
            int count=Physics.SphereCastNonAlloc(ray,.6f,targetHits,60,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            Transform nearest=null;float targetDistance=float.PositiveInfinity,blockDistance=float.PositiveInfinity;
            for(int i=0;i<count;i++)
            {
                var hit=targetHits[i];var collider=hit.collider;if(!collider||collider.transform==transform||collider.transform.IsChildOf(transform))continue;
                var enemy=collider.GetComponentInParent<EnemyCombatant>();
                if(enemy&&!enemy.IsDead){if(hit.distance<targetDistance){nearest=enemy.transform;targetDistance=hit.distance;}continue;}
                var arena=collider.GetComponentInParent<ArenaTarget>();
                if(arena&&ArenaSession.Current&&arena.clientId!=ArenaSession.Current.LocalClientId){if(hit.distance<targetDistance){nearest=arena.transform;targetDistance=hit.distance;}continue;}
                if(hit.distance<blockDistance)blockDistance=hit.distance;
            }
            return targetDistance<=blockDistance+.2f?nearest:null;
        }
        public SlugProjectile Fire(Transform muzzle,Vector3 direction,Transform homingTarget=null)
        {
            if(GameSession.Blocked||IsOpen||!muzzle)return null;
            var definition=SelectedDefinition();
            if(definition==null){Status="Selecciona una babosa equipada (1–6).";return null;}
            if(SelectedBusy){Status=definition.displayName+" todavía está fuera. Espera a que regrese.";return null;}
            if(!definition.normal||!definition.transformed){Status="Falta el modelo de esta especie.";return null;}
            var go=new GameObject("Disparo · "+definition.id);go.layer=2;go.transform.position=muzzle.position;
            var shot=go.AddComponent<SlugProjectile>();shot.speed=projectileSpeed;shot.transformDistance=transformationDistance;shot.docHealingRadius=docHealingRadius;
            if(definition.id.StartsWith("Malvada_")){var health=GetComponent<PlayerHealth>();if(health)health.CorruptionCost();}
            travelling[OwnedKey(equipped[selected])]=shot;shot.Launch(definition,direction,this);int ownedIndex=equipped[selected];shot.SetGolden(ownedIndex>=0&&ownedIndex<goldenOwned.Count&&goldenOwned[ownedIndex]);shot.HomingTarget=homingTarget?homingTarget:TargetUnderCrosshair();if(ArenaSession.Current)ArenaSession.Current.SubmitShot(definition,muzzle.position,direction,shot);var abilities=GetComponent<PlayerAbilities>();if(abilities)abilities.OnSlugLaunched(definition.id);return shot;
        }
        public void Save()
        {
            if(GameSession.Current){lastSavedSelection=selected;GameSession.Current.SaveInventory();return;}
            if(!persist)return;
            try{File.WriteAllText(SavePath,JsonUtility.ToJson(new SaveData{owned=owned,goldenOwned=goldenOwned.ToArray(),equipped=equipped,selected=selected},true));}
            catch(Exception e){Debug.LogWarning("No se pudo guardar la mochila: "+e.Message);}
        }
        void Load()
        {
            if(!File.Exists(SavePath)||catalog==null)return;
            try
            {
                var data=JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                if(data==null||data.version!=1||data.owned==null)return;
                owned=new List<string>();goldenOwned=new List<bool>();equipped=new[]{-1,-1,-1,-1,-1,-1};
                var remap=new Dictionary<int,int>();var uniques=new Dictionary<string,int>();
                for(int i=0;i<data.owned.Count;i++)
                {
                    string id=SlugCatalog.Canonical(data.owned[i]);var definition=catalog.Find(id);
                    if(definition!=null&&definition.unique&&uniques.TryGetValue(id,out int existing)){remap[i]=existing;continue;}
                    remap[i]=owned.Count;owned.Add(id);goldenOwned.Add(data.goldenOwned!=null&&i<data.goldenOwned.Length&&data.goldenOwned[i]);if(definition!=null&&definition.unique)uniques[id]=owned.Count-1;
                }
                var seen=new HashSet<int>();
                if(data.equipped!=null)for(int i=0;i<Mathf.Min(6,data.equipped.Length);i++)
                {if(remap.TryGetValue(data.equipped[i],out int index)&&catalog.Find(owned[index])!=null&&seen.Add(index))equipped[i]=index;}
                selected=Mathf.Clamp(data.selected,0,5);
            }
            catch(Exception e){Debug.LogWarning("No se pudo cargar la mochila: "+e.Message);}
        }
        
        static void Fill(Rect r,Color color){GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
        static void Frame(Rect r,Color color,float thickness=2)
        {Fill(new Rect(r.x,r.y,r.width,thickness),color);Fill(new Rect(r.x,r.yMax-thickness,r.width,thickness),color);Fill(new Rect(r.x,r.y,thickness,r.height),color);Fill(new Rect(r.xMax-thickness,r.y,thickness,r.height),color);}
        void Styles()
        {
            if(text!=null)return;
            text=new GUIStyle(GUI.skin.label){fontSize=16};text.normal.textColor=new Color(.85f,.96f,1);
            small=new GUIStyle(text){fontSize=12};heading=new GUIStyle(text){fontSize=26,fontStyle=FontStyle.Bold};
            center=new GUIStyle(small){alignment=TextAnchor.MiddleCenter,wordWrap=true};
        }
        bool IsGoldenOwned(int index)=>index>=0&&index<goldenOwned.Count&&goldenOwned[index];
        void Slot(Rect r,SlugDefinition definition,bool active,string badge,string name,bool golden=false,int ownedIndex=-1)
        {
            bool busy=definition!=null&&IsOwnedBusy(ownedIndex);int.TryParse(badge,out int number);
            var w=Mathf.Min(r.width,(r.height-20)*.62f);var canister=new Rect(r.center.x-w/2,r.y,w,r.height);
            NexoUi.SlugCanister(canister,definition,active,number,busy?.45f:1,name,golden);
            if(busy)DrawReturnRing(r,ownedIndex);
        }
        void DrawReturnRing(Rect r,int ownedIndex)
        {
            var slug=TravellingOwned(ownedIndex);float radius=Mathf.Min(r.width-16,r.height-45)*.5f+1;
            Vector2 centerPoint=new Vector2(r.center.x,r.y+12+(r.height-45)*.5f);
            float progress=slug?(slug.IsReturning?slug.ReturnProgress:.18f):1;
            float rotation=slug&&!slug.IsReturning?Time.unscaledTime*120:-90;
            Color bright=slug?(slug.IsReturning?new Color(.1f,.9f,1):Gold):new Color(.1f,.65f,.55f,.65f);
            for(int i=0;i<64;i++)
            {
                float a=(rotation+i*360f/64)*Mathf.Deg2Rad,b=(rotation+(i+1)*360f/64)*Mathf.Deg2Rad;
                Vector2 from=centerPoint+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,to=centerPoint+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius;
                var previous=GUI.matrix;GUI.matrix=previous*Matrix4x4.TRS(new Vector3(from.x,from.y,0),Quaternion.Euler(0,0,Mathf.Atan2(to.y-from.y,to.x-from.x)*Mathf.Rad2Deg),Vector3.one);
                Fill(new Rect(0,-1.5f,Vector2.Distance(from,to)+1,3),i/64f<progress?bright:new Color(.12f,.22f,.25f));GUI.matrix=previous;
            }
        }
        void OnGUI()
        {
            if(GameSession.Blocked)return;Styles();if(!mushroomIcon)mushroomIcon=Resources.Load<Texture2D>("Nexoterra/UI/Icons/Icono_Hongos_HD");if(!backpackIcon)backpackIcon=Resources.Load<Texture2D>("Nexoterra/UI/Icons/Icono_Mochila_HD");if(!darkWaterIcon)darkWaterIcon=Resources.Load<Texture2D>("Nexoterra/UI/Icons/Icono_AguaOscura");Matrix4x4 before=GUI.matrix;NexoHud.Scale();
            if(IsOpen)DrawBackpack();
            if(!IsOpen)DrawTray();
            GUI.matrix=before;
        }
        // Bottom-right blaster tray (6 capsule slots + charge gauge) and bottom-left info tiles.
        void DrawTray()
        {
            var inner=NexoHud.Plate(new Rect(790,592,474,114),false);
            var anim=GetComponent<NativePlayerAnimation>();
            for(int i=0;i<6;i++)
            {
                int index=equipped[i];var def=index>=0&&index<owned.Count?catalog.Find(owned[index]):null;
                var r=new Rect(inner.x+4+i*70,inner.y+4,64,inner.height-8);
                bool active=i==selected;bool busy=def!=null&&IsOwnedBusy(index);
                NexoUi.SlugCanister(r,def,active,i+1,busy?.4f:1,null,IsGoldenOwned(index));
                if(busy)DrawReturnRing(r,index);
                if((MobileTouchControls.IsEnabled||Cursor.lockState!=CursorLockMode.Locked)&&(MobileTouchControls.TryConsumeTap(r)||GUI.Button(r,GUIContent.none,GUIStyle.none)))selected=i;
            }
            // Charge gauge: full when the selected slug is loaded, fills during reload.
            var definition=SelectedDefinition();var current=definition==null?null:TravellingOwned(equipped[selected]);
            var gauge=new Rect(inner.xMax-38,inner.y+4,34,inner.height-8);NexoHud.Fill(gauge,new Color(.01f,.02f,.03f));
            float charge=anim==null?1:anim.IsLoaded?1:anim.IsReloading?.5f+.5f*Mathf.PingPong(Time.time*2,1):0;
            int cells=10;for(int c=0;c<cells;c++){var cell=new Rect(gauge.x+5,gauge.yMax-5-(c+1)*(gauge.height-10)/cells,gauge.width-10,(gauge.height-10)/cells-2);NexoHud.Fill(cell,(c+.5f)/cells<=charge?new Color(.2f,.85f,1):new Color(.05f,.1f,.12f));}
            string state=definition==null?"":current?(current.IsReturning?"REGRESANDO":"EN VUELO"):definition.displayName.ToUpperInvariant();bool needsReload=definition!=null&&!current&&anim!=null&&!anim.IsLoaded&&!anim.IsReloading;
            var caption=NexoHud.Plate(new Rect(790,562,474,28),false,new Color(.7f,.35f,.08f));
            NexoHud.Label(caption,state,12,current?Gold:Color.white,TextAnchor.MiddleCenter);
            if(needsReload)NexoHud.KeyCap(caption.xMax-34,caption.y+1,"R",20);
            // Compact bottom-left resources with clear item symbols.
            DrawResource(new Rect(16,624,74,82),(player?player.food:0).ToString(),null,mushroomIcon,new Color(.85f,.65f,1f));
            if(DrawResource(new Rect(96,624,74,82),owned.Count.ToString(),null,backpackIcon,Gold,IsOpen))SetOpen(!IsOpen);
            DrawResource(new Rect(176,624,74,82),darkWater.ToString(),null,darkWaterIcon,new Color(1f,.25f,.25f));   // dark water (evil conversions)
            var abilities=GetComponent<PlayerAbilities>();
            float cooldown=abilities?abilities.DodgeCooldown:0,total=abilities?abilities.dodgeDuration+abilities.dodgeCooldown:1;
            DrawDodgeRecharge(new Rect(470,700,300,5),1-Mathf.Clamp01(cooldown/Mathf.Max(.01f,total)),cooldown<=0);
            if(abilities&&abilities.BoostRemaining>0)DrawResource(new Rect(256,624,74,82),Mathf.CeilToInt(abilities.BoostRemaining)+"s","VIENTO",null,new Color(.85f,.9f,.95f),true);
            if(owned.Count==0)NexoHud.Shadowed(new Rect(790,536,474,22),"Alimenta babosas con F para formar tu equipo",12,NexoUi.Muted,TextAnchor.MiddleCenter);
        }
        bool Tile(Rect r,string value,string caption,Color accent,bool active)
        {
            var inner=NexoHud.Plate(r,true,active?NexoHud.Orange:new Color(.75f,.4f,.08f));
            NexoHud.Shadowed(new Rect(inner.x,inner.y+4,inner.width,34),value,24,accent,TextAnchor.MiddleCenter);
            NexoHud.Fill(new Rect(inner.x+8,inner.y+44,inner.width-16,1),accent*new Color(1,1,1,.5f));
            NexoHud.Label(new Rect(inner.x,inner.y+48,inner.width,26),caption,10,NexoUi.Text,TextAnchor.MiddleCenter);
            return (MobileTouchControls.TryConsumeTap(r)||GUI.Button(r,GUIContent.none,GUIStyle.none))&&(MobileTouchControls.IsEnabled||Cursor.lockState!=CursorLockMode.Locked);
        }
        bool DrawResource(Rect r,string value,string caption,Texture2D icon,Color accent,bool active=false)
        {
            var inner=NexoHud.Plate(r,true,active?NexoHud.Orange:new Color(.75f,.4f,.08f));
            if(icon)GUI.DrawTexture(new Rect(inner.center.x-21,inner.y+4,42,42),icon,ScaleMode.ScaleToFit,true);
            else if(caption!=null)NexoHud.Label(new Rect(inner.x,inner.y+10,inner.width,20),caption,10,NexoUi.Text,TextAnchor.MiddleCenter);
            NexoHud.Shadowed(new Rect(inner.x,inner.y+46,inner.width,24),value,18,accent,TextAnchor.MiddleCenter);
            return (MobileTouchControls.TryConsumeTap(r)||GUI.Button(r,GUIContent.none,GUIStyle.none))&&(MobileTouchControls.IsEnabled||Cursor.lockState!=CursorLockMode.Locked);
        }
        // Thin dodge recharge line: fills while recharging, glows when ready.
        static void DrawDodgeRecharge(Rect r,float fraction,bool ready)
        {
            NexoUi.DrawKit(new Rect(r.x-24,r.y-8,20,19),"Icon_Boot",ready?1:.5f);
            NexoHud.Fill(new Rect(r.x-1,r.y-1,r.width+2,r.height+2),new Color(0,0,0,.55f));
            NexoHud.Fill(r,new Color(.06f,.12f,.14f,.9f));
            NexoHud.Fill(new Rect(r.x,r.y,r.width*Mathf.Clamp01(fraction),r.height),ready?NexoUi.Teal:new Color(.18f,.55f,.62f));
            if(ready)NexoHud.Fill(new Rect(r.x,r.y,r.width,1),new Color(.7f,1,1,.6f));
        }
        void DrawBackpack()
        {
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            Fill(new Rect(-(Screen.width/scale-1280)*.5f,-(Screen.height/scale-720)*.5f,Screen.width/scale,Screen.height/scale),new Color(.005f,.012f,.02f,.93f));
            NexoUi.Card(new Rect(170,34,940,510),Teal);
            NexoHud.Label(new Rect(194,53,640,38),"COLECCIÓN DE BABOSAS",27,NexoUi.Text);
            NexoHud.Label(new Rect(194,92,690,22),owned.Count+" en tu mochila  /  6 espacios de equipo",14,NexoUi.Muted);
            if(NexoUi.Button(new Rect(990,54,96,40),"CERRAR"))SetOpen(false);
            if(NexoUi.Button(new Rect(194,128,108,34),"TODAS",!onlyElementals)){onlyElementals=false;scroll=Vector2.zero;}
            if(NexoUi.Button(new Rect(312,128,148,34),"ELEMENTALES",onlyElementals)){onlyElementals=true;scroll=Vector2.zero;}
            var visible=new List<int>();for(int i=0;i<owned.Count;i++)if(!onlyElementals||(catalog.Find(owned[i])?.IsElemental??false))visible.Add(i);
            if(!visible.Contains(previewIndex))previewIndex=visible.Count>0?visible[0]:-1;
            if(visible.Count==0)NexoHud.Label(new Rect(218,236,490,105),owned.Count==0?"TU COLECCIÓN EMPIEZA AQUÍ\nRecoge hongos con E y alimenta babosas con F.":"AÚN NO TIENES ELEMENTALES\nExplora los lugares especiales de cada bioma.",18,NexoUi.Muted,TextAnchor.MiddleCenter);
            if(MobileTouchControls.IsEnabled&&MobileTouchControls.TryGetPointer(out var touchPoint)&&new Rect(192,178,588,300).Contains(touchPoint))
                scroll.y=Mathf.Clamp(scroll.y+MobileTouchControls.UiDragDelta.y/Mathf.Max(.01f,scale),0,Mathf.Max(0,Mathf.Ceil(visible.Count/5f)*144-298));
            scroll=GUI.BeginScrollView(new Rect(192,178,588,300),scroll,new Rect(0,0,564,Mathf.Max(298,Mathf.Ceil(visible.Count/5f)*144)));
            for(int k=0;k<visible.Count;k++)
            {
                int i=visible[k];var d=catalog.Find(owned[i]);int slot=Array.IndexOf(equipped,i);var r=new Rect(k%5*112,k/5*144,104,132);
                Slot(r,d,slot==selected&&slot>=0,slot>=0?(slot+1).ToString():"·",d?.displayName??"No disponible",IsGoldenOwned(i),i);
                if(r.Contains(Event.current.mousePosition))previewIndex=i;
                var e=Event.current;
                if(d!=null&&MobileTouchControls.TryConsumeTap(r)){previewIndex=i;if(slot>=0)selected=slot;else Equip(i,selected);}
                if(!padOnBar&&k==padIndex)PadCursor(r);
                if(d!=null&&e.type==EventType.MouseDown&&e.button==0&&r.Contains(e.mousePosition)){dragOwned=i;dragFromSlot=-1;dragging=false;dragStart=e.mousePosition-scroll+new Vector2(192,178);e.Use();}
            }
            GUI.EndScrollView();
            DrawEquipBar();
            var focus=previewIndex>=0&&previewIndex<owned.Count?catalog.Find(owned[previewIndex]):SelectedDefinition();
            var accent=NexoUi.Accent(focus);NexoUi.Card(new Rect(798,128,288,350),accent);
            NexoHud.Label(new Rect(814,140,256,24),focus?.IsElemental==true?"ELEMENTAL · ÚNICA":focus?.unique==true?"CRIATURA · ÚNICA":"FICHA DE CRIATURA",12,accent,TextAnchor.MiddleCenter);
            int focusIndex=previewIndex>=0&&previewIndex<owned.Count?previewIndex:equipped[selected];bool focusGolden=IsGoldenOwned(focusIndex);NexoUi.Portrait(new Rect(838,168,208,172),focus?.portrait,focusGolden?new Color(1f,.67f,.12f):accent,1,focusGolden);
            NexoHud.Label(new Rect(814,340,256,29),focus?.displayName??"Tu próxima compañera",21,NexoUi.Text,TextAnchor.MiddleCenter);
            NexoHud.Label(new Rect(820,379,246,78),NexoUi.Ability(focus),14,NexoUi.Muted,TextAnchor.UpperCenter);
            NexoHud.Label(new Rect(194,490,560,38),"Arrastra una babosa a la barra de equipo, o púlsala para ponerla en el espacio "+(selected+1)+".",14,NexoUi.Text);
            GUI.enabled=equipped[selected]>=0;if(NexoUi.Button(new Rect(798,491,288,34),"RETIRAR DEL ESPACIO "+(selected+1))){equipped[selected]=-1;Status="Babosa guardada en la mochila.";}GUI.enabled=true;
            HandleDrag();
        }
        // ---- Gamepad: D-pad/stick moves a cursor over the grid and the equipment bar; X picks up/drops, Circle cancels or closes ----
        int padIndex;bool padOnBar,padActive;int padHeld=-1,padHeldSlot=-1;
        List<int> Visible(){var v=new List<int>();for(int i=0;i<owned.Count;i++)if(!onlyElementals||(catalog.Find(owned[i])?.IsElemental??false))v.Add(i);return v;}
        void PadBackpack()
        {
            if(!NexoInput.UsingGamepad||NexoInput.Pad==null)return;
            var step=NexoInput.NavStep;bool ok=NexoInput.Confirm,cancel=NexoInput.Cancel;
            if(NexoInput.Pad.leftShoulder.wasPressedThisFrame||NexoInput.Pad.rightShoulder.wasPressedThisFrame)
            {
                onlyElementals=NexoInput.Pad.rightShoulder.wasPressedThisFrame;scroll=Vector2.zero;padIndex=0;padOnBar=false;padHeld=-1;padHeldSlot=-1;
            }
            if(step!=Vector2Int.zero||ok||cancel)padActive=true;
            if(Mouse.current!=null&&Mouse.current.delta.ReadValue().sqrMagnitude>4)padActive=false;
            var v=Visible();
            if(padOnBar)
            {
                padIndex=Mathf.Clamp(padIndex+step.x,0,5);
                if(step.y<0&&v.Count>0){padOnBar=false;padIndex=Mathf.Min(v.Count-1,(Mathf.CeilToInt(v.Count/5f)-1)*5+Mathf.Min(padIndex,4));}
                else selected=padIndex;
            }
            else
            {
                if(v.Count==0){padOnBar=true;padIndex=selected;}
                else
                {
                    int col=padIndex%5,row=padIndex/5,rows=Mathf.CeilToInt(v.Count/5f);
                    if(step.x!=0)col=Mathf.Clamp(col+step.x,0,4);
                    if(step.y>0&&row>=rows-1){padOnBar=true;padIndex=Mathf.Clamp(col,0,5);}
                    else{row=Mathf.Clamp(row+step.y,0,rows-1);padIndex=Mathf.Min(row*5+col,v.Count-1);previewIndex=v[padIndex];
                        float top=row*144;if(top<scroll.y)scroll.y=top;if(top+132>scroll.y+300)scroll.y=top+132-300;}
                }
            }
            if(cancel){if(padHeld>=0){padHeld=-1;Status="Movimiento cancelado.";}else SetOpen(false);return;}
            if(!ok)return;
            if(padHeld<0)
            {
                if(padOnBar){if(equipped[padIndex]>=0){padHeld=equipped[padIndex];padHeldSlot=padIndex;previewIndex=padHeld;}}
                else if(padIndex<v.Count){padHeld=v[padIndex];padHeldSlot=-1;padOnBar=true;padIndex=selected;}
                if(padHeld>=0)Status="Elige un espacio y pulsa X para soltarla.";
                return;
            }
            if(padOnBar)
            {
                if(padHeldSlot>=0){int t=equipped[padIndex];equipped[padIndex]=equipped[padHeldSlot];equipped[padHeldSlot]=t;Status="Equipamiento reordenado.";}
                else Equip(padHeld,padIndex);
                selected=padIndex;
            }
            else if(padHeldSlot>=0){equipped[padHeldSlot]=-1;Status="Babosa guardada en la mochila.";}
            padHeld=-1;padHeldSlot=-1;
        }
        void PadCursor(Rect r){if(!padActive||NexoInput.Pad==null)return;NexoHud.Brackets(new Rect(r.x-4,r.y-4,r.width+8,r.height+8),padHeld>=0?NexoUi.Amber:NexoHud.Orange,16,3);
            if(padHeld>=0&&padHeld<owned.Count&&Event.current.type==EventType.Repaint){var d=catalog.Find(owned[padHeld]);var pr=new Rect(r.center.x-30,r.y-58,60,66);NexoHud.Fill(pr,new Color(0,0,0,.4f));NexoUi.Portrait(pr,d?.portrait,IsGoldenOwned(padHeld)?new Color(1f,.67f,.12f):NexoUi.Accent(d),.9f,IsGoldenOwned(padHeld));}}
        // ---- Equipment bar under the collection + drag & drop ----
        int dragOwned=-1,dragFromSlot=-1;bool dragging;Vector2 dragStart;
        static readonly Rect GridArea=new Rect(192,178,588,300);
        Rect EquipSlot(int s)=>new Rect(334+s*104,580,96,118);
        void DrawEquipBar()
        {
            NexoUi.Panel(new Rect(320,552,640,156));
            NexoUi.Write(new Rect(330,557,620,20),dragging||padHeld>=0?"SUELTA EN UN ESPACIO PARA EQUIPARLA":padActive?"EQUIPO · cruceta: moverse · L1/R1: filtros · X: coger/suelta · ○: volver":"EQUIPO · arrastra para ordenar",12,dragging?NexoUi.Amber:NexoUi.Teal,TextAnchor.MiddleCenter,true);
            var e=Event.current;
            for(int s=0;s<6;s++)
            {
                int index=equipped[s];var def=index>=0&&index<owned.Count?catalog.Find(owned[index]):null;var r=EquipSlot(s);
                Slot(r,def,s==selected,(s+1).ToString(),def?.displayName??"Vacío",IsGoldenOwned(index),index);
                if(padOnBar&&s==padIndex)PadCursor(r);
                if(MobileTouchControls.TryConsumeTap(r)){selected=s;if(index>=0)previewIndex=index;}
                if(dragging&&r.Contains(e.mousePosition))NexoHud.Brackets(new Rect(r.x-3,r.y-3,r.width+6,r.height+6),NexoHud.Orange,14,3);
                if(e.type==EventType.MouseDown&&e.button==0&&r.Contains(e.mousePosition)){selected=s;if(index>=0){dragOwned=index;dragFromSlot=s;dragging=false;dragStart=e.mousePosition;previewIndex=index;}e.Use();}
            }
        }
        void HandleDrag()
        {
            var e=Event.current;if(dragOwned<0)return;
            if(e.type==EventType.MouseDrag){if((e.mousePosition-dragStart).magnitude>6)dragging=true;e.Use();}
            if(dragging&&e.type==EventType.Repaint&&dragOwned<owned.Count)
            {
                var d=catalog.Find(owned[dragOwned]);var r=new Rect(e.mousePosition.x-40,e.mousePosition.y-44,80,88);
                NexoHud.Fill(r,new Color(0,0,0,.35f));NexoUi.Portrait(r,d?.portrait,IsGoldenOwned(dragOwned)?new Color(1f,.67f,.12f):NexoUi.Accent(d),.9f,IsGoldenOwned(dragOwned));
            }
            if(e.type==EventType.MouseUp&&e.button==0)
            {
                int target=-1;for(int s=0;s<6;s++)if(EquipSlot(s).Contains(e.mousePosition))target=s;
                if(dragging)
                {
                    if(target>=0&&dragFromSlot>=0){int t=equipped[target];equipped[target]=equipped[dragFromSlot];equipped[dragFromSlot]=t;selected=target;Status="Equipamiento reordenado.";}
                    else if(target>=0)Equip(dragOwned,target);
                    else if(dragFromSlot>=0&&GridArea.Contains(e.mousePosition)){equipped[dragFromSlot]=-1;Status="Babosa guardada en la mochila.";}
                }
                else if(dragFromSlot<0){Equip(dragOwned,selected);previewIndex=dragOwned;}
                dragOwned=-1;dragFromSlot=-1;dragging=false;e.Use();
            }
        }
    }
}
