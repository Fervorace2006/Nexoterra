using UnityEngine;
using UnityEngine.Rendering;
using System.Reflection;
namespace Nexoterra.World
{
    public static class GameplayOptions
    {
        const string AutoReloadKey="Nexoterra.AutoReload";
        const string QualityPresetKey="Nexoterra.GraphicsPreset";
        const string FrameRateKey="Nexoterra.FrameRate";
        const string VSyncKey="Nexoterra.VSync";
        const string AvatarFemaleKey="Nexoterra.AvatarFemale";
        const string AvatarSelectionKey="Nexoterra.AvatarSelection";
        const string WeaponSelectionKey="Nexoterra.WeaponSelection";
        const string MobileButtonScaleKey="Nexoterra.MobileButtonScale";
        const string MobileControlsOpacityKey="Nexoterra.MobileControlsOpacity";
        const string MobileLookSensitivityKey="Nexoterra.MobileLookSensitivity";
        static bool initialized;
        static readonly string[] presetNames={"RENDIMIENTO","EQUILIBRADO","CALIDAD"};
        static readonly string[] qualityNames={"Mobile","PC","High","Ultra"};
        static readonly int[] frameRates={30,60,90,120,0};
        static readonly string[] frameRateNames={"30","60","90","120","SIN LÍMITE"};
        public static int AvatarSelection
        {
            get{int selected=PlayerPrefs.GetInt(AvatarSelectionKey,PlayerPrefs.GetInt(AvatarFemaleKey,0));return GameSession.CampaignCompleteSnapshot?Mathf.Clamp(selected,0,PlayableAvatarCatalog.Count-1):Mathf.Clamp(selected,0,1);}
        }
        public static bool AvatarFemale=>AvatarSelection==1;
        public static int WeaponSelection=>Mathf.Clamp(PlayerPrefs.GetInt(WeaponSelectionKey,0),0,Mathf.Max(0,PlayableAvatarCatalog.WeaponCount-1));
        public static void ApplyAvatar(NexoterraThirdPerson player,bool fallbackFemale=false)
        {
            if(!PlayerPrefs.HasKey(AvatarSelectionKey))PlayerPrefs.SetInt(AvatarSelectionKey,PlayerPrefs.GetInt(AvatarFemaleKey,fallbackFemale?1:0));
            if(player)player.SetAvatarIndex(AvatarSelection);
        }
        public static void ApplySavedAvatar(NexoterraThirdPerson player)
        {
            if(player&&PlayerPrefs.HasKey(AvatarSelectionKey))player.SetAvatarIndex(AvatarSelection);
        }
        public static void SelectAvatar(int selection)
        {
            int count=GameSession.CampaignCompleteSnapshot?PlayableAvatarCatalog.Count:2;selection=Mathf.Clamp(selection,0,Mathf.Max(0,count-1));
            PlayerPrefs.SetInt(AvatarSelectionKey,selection);PlayerPrefs.SetInt(AvatarFemaleKey,selection==1?1:0);
            var player=UnityEngine.Object.FindAnyObjectByType<NexoterraThirdPerson>();
            if(player)player.SetAvatarIndex(selection);PlayerPrefs.Save();
        }
        public static void SelectWeaponStyle(int selection)
        {
            selection=Mathf.Clamp(selection,0,Mathf.Max(0,PlayableAvatarCatalog.WeaponCount-1));PlayerPrefs.SetInt(WeaponSelectionKey,selection);
            var animation=UnityEngine.Object.FindAnyObjectByType<NativePlayerAnimation>();if(animation)animation.SetWeaponStyle(selection);PlayerPrefs.Save();
        }
        public static bool AutoReload
        {
            get=>Application.isMobilePlatform||PlayerPrefs.GetInt(AutoReloadKey,0)==1;
            set{if(Application.isMobilePlatform)value=true;PlayerPrefs.SetInt(AutoReloadKey,value?1:0);PlayerPrefs.Save();}
        }
        public static void DrawAutoReload(Rect rect)
        {
            bool value=NexoUi.Toggle(rect,"Recarga automática",null,AutoReload);if(value!=AutoReload)AutoReload=value;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void InitializeGraphics()
        {
            if(initialized)return;
            initialized=true;
            if(!PlayerPrefs.HasKey(QualityPresetKey))
            {
                int memory=SystemInfo.systemMemorySize;
                int cores=SystemInfo.processorCount;
                int preset=Application.isMobilePlatform?0:memory<6000||cores<6?0:memory<12000||cores<8?1:2;
                PlayerPrefs.SetInt(QualityPresetKey,preset);
                if(!PlayerPrefs.HasKey(FrameRateKey))PlayerPrefs.SetInt(FrameRateKey,preset==0||Application.isMobilePlatform?1:2);
                PlayerPrefs.Save();
            }
            ApplyGraphics();
        }

        static void ApplyGraphics()
        {
            int preset=Mathf.Clamp(PlayerPrefs.GetInt(QualityPresetKey,1),0,presetNames.Length-1);
            string wanted=preset==0?qualityNames[0]:preset==1?qualityNames[1]:qualityNames[2];
            var names=QualitySettings.names;
            int quality=0;
            for(int i=0;i<names.Length;i++)if(names[i]==wanted){quality=i;break;}
            quality=Mathf.Clamp(quality,0,Mathf.Max(0,names.Length-1));
            QualitySettings.SetQualityLevel(quality,true);
            QualitySettings.vSyncCount=PlayerPrefs.GetInt(VSyncKey,0);
            Application.targetFrameRate=frameRates[Mathf.Clamp(PlayerPrefs.GetInt(FrameRateKey,preset==0?1:2),0,frameRates.Length-1)];
            var pipeline=GraphicsSettings.currentRenderPipeline;
            var renderScale=pipeline?pipeline.GetType().GetProperty("renderScale",BindingFlags.Instance|BindingFlags.Public):null;
            if(renderScale!=null&&renderScale.CanWrite)renderScale.SetValue(pipeline,preset==0?.72f:preset==1?.88f:1f);
        }

        static void SetPreset(int preset)
        {
            PlayerPrefs.SetInt(QualityPresetKey,Mathf.Clamp(preset,0,presetNames.Length-1));
            PlayerPrefs.Save();
            ApplyGraphics();
        }

        static void SetFrameRate(int index)
        {
            PlayerPrefs.SetInt(FrameRateKey,Mathf.Clamp(index,0,frameRates.Length-1));
            PlayerPrefs.Save();
            ApplyGraphics();
        }

        static void SetVSync(bool enabled)
        {
            PlayerPrefs.SetInt(VSyncKey,enabled?1:0);
            PlayerPrefs.Save();
            ApplyGraphics();
        }

        static readonly string[] presetHints={
            "Resolución interna al 72 % y efectos reducidos. Recomendada para móviles y equipos modestos.",
            "Resolución interna al 88 %. Buen balance entre fluidez y detalle.",
            "Resolución completa y máximo detalle. Recomendado para PCs potentes."};

        // Graphics controls only (preset, frame-rate cap, v-sync). Needs ~300 px of height.
        // ---- Audio volumes (0..1), saved in PlayerPrefs ----
        const string MusicKey="Nexoterra.MusicVolume",SfxKey="Nexoterra.SfxVolume";
        public static float MusicVolume{get=>PlayerPrefs.GetFloat(MusicKey,.7f);set{PlayerPrefs.SetFloat(MusicKey,Mathf.Clamp01(value));}}
        public static float SfxVolume{get=>PlayerPrefs.GetFloat(SfxKey,.4f);set{PlayerPrefs.SetFloat(SfxKey,Mathf.Clamp01(value));}}
        public static float MobileButtonScale{get=>Mathf.Lerp(.75f,1.35f,PlayerPrefs.GetFloat(MobileButtonScaleKey,.42f));set{PlayerPrefs.SetFloat(MobileButtonScaleKey,Mathf.InverseLerp(.75f,1.35f,Mathf.Clamp(value,.75f,1.35f)));PlayerPrefs.Save();}}
        public static float MobileControlsOpacity{get=>Mathf.Lerp(.4f,1f,PlayerPrefs.GetFloat(MobileControlsOpacityKey,.67f));set{PlayerPrefs.SetFloat(MobileControlsOpacityKey,Mathf.InverseLerp(.4f,1f,Mathf.Clamp(value,.4f,1f)));PlayerPrefs.Save();}}
        public static float MobileLookSensitivity{get=>Mathf.Lerp(.5f,2f,PlayerPrefs.GetFloat(MobileLookSensitivityKey,.333333f));set{PlayerPrefs.SetFloat(MobileLookSensitivityKey,Mathf.InverseLerp(.5f,2f,Mathf.Clamp(value,.5f,2f)));PlayerPrefs.Save();}}

        // Graphics controls (preset, frame-rate cap, v-sync). Uses ~232 px of height.
        public static void DrawGraphics(Rect rect)
        {
            if(!initialized)InitializeGraphics();
            float y=rect.y;
            NexoUi.Section(new Rect(rect.x,y,rect.width,22),"PRESET DE CALIDAD");y+=28;
            int current=Mathf.Clamp(PlayerPrefs.GetInt(QualityPresetKey,1),0,presetNames.Length-1);
            int chosen=NexoUi.Segmented(new Rect(rect.x,y,rect.width,40),presetNames,current);if(chosen!=current)SetPreset(chosen);y+=44;
            NexoUi.Write(new Rect(rect.x,y,rect.width,18),presetHints[chosen],12,NexoUi.Muted);y+=26;
            NexoUi.Section(new Rect(rect.x,y,rect.width,22),"LÍMITE DE IMÁGENES POR SEGUNDO");y+=28;
            int fps=Mathf.Clamp(PlayerPrefs.GetInt(FrameRateKey,2),0,frameRates.Length-1);
            int fpsChosen=NexoUi.Segmented(new Rect(rect.x,y,rect.width,36),frameRateNames,fps);if(fpsChosen!=fps)SetFrameRate(fpsChosen);y+=44;
            bool vsync=PlayerPrefs.GetInt(VSyncKey,0)==1;
            bool v=NexoUi.Toggle(new Rect(rect.x,y,rect.width,50),"Sincronización vertical","Evita cortes en la imagen.",vsync);if(v!=vsync)SetVSync(v);
        }
        // Graphics, sound and controller settings are separate pages navigable with mouse, keyboard or gamepad.
        static bool padPage;
        static int settingsTab;
        static bool avatarCarouselOpen;
        static int previewAvatarSelection,previewWeaponSelection;
        static void DrawAudio(Rect rect)
        {
            float y=rect.y;
            NexoUi.Section(new Rect(rect.x,y,rect.width,22),"AUDIO");y+=30;
            float half=(rect.width-16)/2;
            float m=MusicVolume,mn=NexoUi.Slider(new Rect(rect.x,y,half,44),"Música",m);if(!Mathf.Approximately(m,mn)){MusicVolume=mn;PlayerPrefs.Save();}
            float f=SfxVolume,fn=NexoUi.Slider(new Rect(rect.x+half+16,y,half,44),"Efectos",f);if(!Mathf.Approximately(f,fn)){SfxVolume=fn;PlayerPrefs.Save();}
            y+=54;
            if(Application.isMobilePlatform)
                NexoUi.Write(new Rect(rect.x,y,rect.width,50),"RECARGA AUTOMÁTICA · ACTIVA EN MÓVIL",13,NexoUi.Teal,TextAnchor.MiddleLeft,true);
            else
            {
                bool auto=AutoReload,next=NexoUi.Toggle(new Rect(rect.x,y,rect.width,50),"Recarga automática","Carga la babosa seleccionada cuando esté disponible.",auto);
                if(next!=auto)AutoReload=next;
            }
        }
        static void DrawTouchControls(Rect rect)
        {
            float y=rect.y;
            NexoUi.Section(new Rect(rect.x,y,rect.width,22),"CONTROLES TÁCTILES");y+=28;
            float button=MobileButtonScale,next=NexoUi.Slider(new Rect(rect.x,y,rect.width,44),"Tamaño de botones",Mathf.InverseLerp(.75f,1.35f,button));
            if(!Mathf.Approximately(button,Mathf.Lerp(.75f,1.35f,next)))MobileButtonScale=Mathf.Lerp(.75f,1.35f,next);y+=48;
            float opacity=MobileControlsOpacity,nextOpacity=NexoUi.Slider(new Rect(rect.x,y,rect.width,44),"Opacidad",Mathf.InverseLerp(.4f,1f,opacity));
            if(!Mathf.Approximately(opacity,Mathf.Lerp(.4f,1f,nextOpacity)))MobileControlsOpacity=Mathf.Lerp(.4f,1f,nextOpacity);y+=48;
            float look=MobileLookSensitivity,nextLook=NexoUi.Slider(new Rect(rect.x,y,rect.width,44),"Sensibilidad de cámara",Mathf.InverseLerp(.5f,2f,look));
            if(!Mathf.Approximately(look,Mathf.Lerp(.5f,2f,nextLook)))MobileLookSensitivity=Mathf.Lerp(.5f,2f,nextLook);
        }
        // Main-menu settings show the multiplayer name; the in-game pause page passes false.
        public static bool DrawSettingsPage(Rect rect,bool showMultiplayerName=true)
        {
            if(!showMultiplayerName&&avatarCarouselOpen){avatarCarouselOpen=false;AvatarCarouselPreview.Hide();NexoUi.ResetFocus();}
            if(padPage){AvatarCarouselPreview.Hide();if(NexoInput.DrawPage(rect)){padPage=false;NexoUi.ResetFocus();}return false;}
            if(avatarCarouselOpen&&showMultiplayerName){DrawAvatarCarousel(rect);return false;}
            AvatarCarouselPreview.Hide();
            float y=rect.y;
            if(showMultiplayerName)
            {
                NexoUi.Write(new Rect(rect.x,y,rect.width,18),"NOMBRE EN MULTIJUGADOR",12,NexoUi.Teal,TextAnchor.MiddleLeft,true);
                string playerName=NexoHud.Field(new Rect(rect.x,y+23,rect.width,40),ArenaSession.PlayerName,16);
                if(playerName!=ArenaSession.PlayerName)ArenaSession.PlayerName=playerName;
                y+=72;
                NexoUi.Section(new Rect(rect.x,y,rect.width,20),"AVATAR");y+=24;
                if(NexoUi.Button(new Rect(rect.x,y,rect.width,42),"VER PERSONAJE Y CAMBIAR ASPECTO")){previewAvatarSelection=AvatarSelection;previewWeaponSelection=WeaponSelection;avatarCarouselOpen=true;NexoUi.ResetFocus();AvatarCarouselPreview.Show(previewAvatarSelection,previewWeaponSelection);}
                NexoUi.Write(new Rect(rect.x,y+44,rect.width,18),PlayableAvatarCatalog.Names[Mathf.Clamp(AvatarSelection,0,PlayableAvatarCatalog.Names.Length-1)]+"  ·  "+PlayableAvatarCatalog.WeaponName(WeaponSelection),11,NexoUi.Muted,TextAnchor.MiddleCenter);y+=66;
            }
            string[] tabs=Application.isMobilePlatform?new[]{"GRÁFICOS","SONIDO","TÁCTIL"}:new[]{"GRÁFICOS","SONIDO"};
            settingsTab=Mathf.Clamp(settingsTab,0,tabs.Length-1);
            int chosen=NexoUi.Segmented(new Rect(rect.x,y,rect.width,38),tabs,settingsTab);y+=48;
            if(chosen!=settingsTab){settingsTab=chosen;NexoUi.ResetFocus();}
            if(settingsTab==0)DrawGraphics(new Rect(rect.x,y,rect.width,232));
            else if(settingsTab==1)DrawAudio(new Rect(rect.x,y,rect.width,170));
            else DrawTouchControls(new Rect(rect.x,y,rect.width,166));
            float bw=(rect.width-16)/2;
            if(NexoUi.Button(new Rect(rect.x,rect.yMax-50,bw,50),"MANDO")){padPage=true;NexoUi.ResetFocus();}
            bool back=NexoHud.Button(new Rect(rect.x+bw+16,rect.yMax-50,bw,50),"VOLVER");
            return back||NexoUi.BackPressed;
        }
        static void DrawAvatarCarousel(Rect rect)
        {
            int avatarCount=GameSession.CampaignCompleteSnapshot?PlayableAvatarCatalog.Names.Length:2;
            previewAvatarSelection=Mathf.Clamp(previewAvatarSelection,0,Mathf.Max(0,avatarCount-1));previewWeaponSelection=Mathf.Clamp(previewWeaponSelection,0,Mathf.Max(0,PlayableAvatarCatalog.WeaponCount-1));
            AvatarCarouselPreview.Show(previewAvatarSelection,previewWeaponSelection);
            NexoHud.Fill(rect,new Color(.01f,.027f,.036f,.98f));NexoHud.Brackets(new Rect(rect.x+3,rect.y+3,rect.width-6,rect.height-6),new Color(.95f,.58f,.18f),16,3);
            NexoUi.Write(new Rect(rect.x+12,rect.y+6,rect.width-24,30),"PERSONAJE",19,NexoUi.Text,TextAnchor.MiddleCenter,true);
            NexoUi.Write(new Rect(rect.x+12,rect.y+34,rect.width-24,20),"Arrastra para girar · mueve el stick derecho para rotarlo",11,NexoUi.Muted,TextAnchor.MiddleCenter);
            float innerX=rect.x+28,innerWidth=rect.width-56,gap=14;float avatarWidth=(innerWidth-gap)*.66f;float weaponWidth=innerWidth-gap-avatarWidth;float viewY=rect.y+72,viewHeight=282;
            var view=new Rect(innerX,viewY,avatarWidth,viewHeight);var weaponView=new Rect(view.xMax+gap,viewY,weaponWidth,viewHeight);
            NexoUi.Write(new Rect(view.x,rect.y+54,view.width,18),"PERSONAJE",11,NexoUi.Teal,TextAnchor.MiddleCenter,true);NexoUi.Write(new Rect(weaponView.x,rect.y+54,weaponView.width,18),"BLÁSTER",11,NexoUi.Teal,TextAnchor.MiddleCenter,true);
            NexoUi.Card(view,NexoUi.Teal,true);NexoUi.Card(weaponView,NexoUi.Teal,true);
            var texture=AvatarCarouselPreview.Texture;if(texture)GUI.DrawTexture(new Rect(view.x+3,view.y+3,view.width-6,view.height-6),texture,ScaleMode.ScaleToFit,true);
            var weaponTexture=AvatarCarouselPreview.WeaponTexture;if(weaponTexture)GUI.DrawTexture(new Rect(weaponView.x+3,weaponView.y+3,weaponView.width-6,weaponView.height-6),weaponTexture,ScaleMode.ScaleToFit,true);
            HandlePreviewRotation(view,false);HandlePreviewRotation(weaponView,true);
            string[] names=GameSession.CampaignCompleteSnapshot?PlayableAvatarCatalog.Names:new[]{"LANZADOR","COMANDO"};
            float arrowY=view.yMax+6;float buttonWidth=42;
            if(NexoUi.Button(new Rect(view.x,arrowY,buttonWidth,36),"<"))previewAvatarSelection=(previewAvatarSelection+avatarCount-1)%avatarCount;
            NexoUi.Write(new Rect(view.x+buttonWidth+4,arrowY,view.width-(buttonWidth*2)-8,36),names[previewAvatarSelection]+"  "+(previewAvatarSelection+1)+" / "+avatarCount,13,NexoUi.Teal,TextAnchor.MiddleCenter,true);
            if(NexoUi.Button(new Rect(view.xMax-buttonWidth,arrowY,buttonWidth,36),">"))previewAvatarSelection=(previewAvatarSelection+1)%avatarCount;
            int weaponCount=Mathf.Max(1,PlayableAvatarCatalog.WeaponCount);float weaponButton=34;float weaponArrowY=weaponView.yMax+6;
            if(NexoUi.Button(new Rect(weaponView.x,weaponArrowY,weaponButton,36),"<"))previewWeaponSelection=(previewWeaponSelection+weaponCount-1)%weaponCount;
            NexoUi.Write(new Rect(weaponView.x+weaponButton+2,weaponArrowY,weaponView.width-(weaponButton*2)-4,36),PlayableAvatarCatalog.WeaponName(previewWeaponSelection),10,NexoUi.Text,TextAnchor.MiddleCenter,true);
            if(NexoUi.Button(new Rect(weaponView.xMax-weaponButton,weaponArrowY,weaponButton,36),">"))previewWeaponSelection=(previewWeaponSelection+1)%weaponCount;
            AvatarCarouselPreview.Show(previewAvatarSelection,previewWeaponSelection);
            float actionY=rect.yMax-48;float half=(rect.width-20)/2;
            if(NexoUi.Button(new Rect(rect.x,actionY,half,44),"ELEGIR",true)){SelectAvatar(previewAvatarSelection);SelectWeaponStyle(previewWeaponSelection);avatarCarouselOpen=false;AvatarCarouselPreview.Hide();NexoUi.ResetFocus();return;}
            if(NexoUi.Button(new Rect(rect.x+half+20,actionY,half,44),"VOLVER")||NexoUi.BackPressed){avatarCarouselOpen=false;AvatarCarouselPreview.Hide();NexoUi.ResetFocus();return;}
        }
        static void HandlePreviewRotation(Rect view,bool weapon)
        {
            var e=Event.current;
            if(e.type==EventType.MouseDown&&e.button==0&&view.Contains(e.mousePosition)){AvatarCarouselPreview.BeginDrag(weapon);e.Use();}
            else if(e.type==EventType.MouseDrag&&AvatarCarouselPreview.IsDragging){AvatarCarouselPreview.RotateBy(e.delta.x*.65f);e.Use();}
            else if(e.type==EventType.MouseUp&&AvatarCarouselPreview.IsDragging){AvatarCarouselPreview.EndDrag();e.Use();}
        }
    }
}
