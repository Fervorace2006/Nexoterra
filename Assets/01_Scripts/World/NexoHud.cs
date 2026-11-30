using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Linq;
using System.Collections.Generic;
namespace Nexoterra.World
{
 public sealed class NexoHud : MonoBehaviour
 {
  public Texture2D malePortrait,femalePortrait;
  public static readonly Color Cyan=new Color(.1f,.85f,.9f),Gold=new Color(.95f,.57f,.12f),Ink=new Color(.015f,.045f,.06f,.95f);
  PlayerHealth health;NexoterraThirdPerson player;BossEncounters boss;float shown=1,trail=1,damageHold;
  void Update(){if(!health)return;float target=health.Health/health.maxHealth;if(target<shown-.01f)damageHold=Time.unscaledTime+.5f;shown=Mathf.MoveTowards(shown,target,Time.unscaledDeltaTime*2.5f);if(target>=trail)trail=target;else if(Time.unscaledTime>damageHold)trail=Mathf.MoveTowards(trail,target,Time.unscaledDeltaTime*.55f);}
  void Start(){if(!GetComponent<EnemyRadar>())gameObject.AddComponent<EnemyRadar>();health=GetComponent<PlayerHealth>();player=GetComponent<NexoterraThirdPerson>();boss=FindAnyObjectByType<BossEncounters>();}
  public static void Scale(){float s=Mathf.Min(Screen.width/1280f,Screen.height/720f);GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*s)*.5f,(Screen.height-720*s)*.5f,0),Quaternion.identity,new Vector3(s,s,1));}
  public static void Fill(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
  public static void Panel(Rect r)=>NexoUi.Panel(r);
  // ---- Lanzador HUD kit: gunmetal plates, teal glass insets and orange corner brackets ----
  public static readonly Color Metal=new Color(.16f,.2f,.23f),MetalDark=new Color(.06f,.08f,.1f),Glass=new Color(.03f,.22f,.27f),Orange=new Color(.98f,.66f,.22f); // same amber as NexoUi.Amber
  // Vertical gradient (top→bottom) drawn as stacked bands; cheap and pipeline-independent.
  public static void Gradient(Rect r,Color top,Color bottom)
  {
   int bands=Mathf.Clamp(Mathf.RoundToInt(r.height/4),3,24);float h=r.height/bands;
   for(int i=0;i<bands;i++)Fill(new Rect(r.x,r.y+i*h,r.width,h+1),Color.Lerp(top,bottom,i/(bands-1f)));
  }
  public static void Brackets(Rect r,Color c,float len=14,float t=3)
  {
   Fill(new Rect(r.x,r.y,len,t),c);Fill(new Rect(r.x,r.y,t,len),c);
   Fill(new Rect(r.xMax-len,r.y,len,t),c);Fill(new Rect(r.xMax-t,r.y,t,len),c);
   Fill(new Rect(r.x,r.yMax-t,len,t),c);Fill(new Rect(r.x,r.yMax-len,t,len),c);
   Fill(new Rect(r.xMax-len,r.yMax-t,len,t),c);Fill(new Rect(r.xMax-t,r.yMax-len,t,len),c);
  }
  // Raised metal plate with bevel, optional glass inset and orange brackets.
  public static Rect Plate(Rect r,bool glass=true,Color? bracket=null)
  {
   Fill(new Rect(r.x+2,r.y+3,r.width,r.height),new Color(0,0,0,.45f));
   Fill(r,new Color(.02f,.03f,.04f));
   Gradient(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),new Color(.32f,.38f,.42f),MetalDark);
   Fill(new Rect(r.x+2,r.y+2,r.width-4,1),new Color(.6f,.68f,.72f,.55f));
   var inner=new Rect(r.x+5,r.y+5,r.width-10,r.height-10);
   if(glass){Fill(inner,new Color(.01f,.03f,.04f));Gradient(new Rect(inner.x+1,inner.y+1,inner.width-2,inner.height-2),new Color(.06f,.36f,.42f),new Color(.01f,.09f,.12f));Fill(new Rect(inner.x+1,inner.y+1,inner.width-2,1),new Color(.4f,.95f,1f,.35f));}
   Brackets(r,bracket??Orange,Mathf.Min(16,r.height*.4f),3);
   return inner;
  }
  // Thin vertical ticks, like a charge gauge.
  public static void Ticks(Rect r,float fraction,float trail,Color on,Color lost)
  {
   Fill(r,new Color(.01f,.02f,.025f));
   int count=Mathf.Max(4,Mathf.FloorToInt((r.width-2)/5f));float w=(r.width-2)/count;
   for(int i=0;i<count;i++){float p=(i+.5f)/count;var cell=new Rect(r.x+1+i*w+1,r.y+2,w-2,r.height-4);
    Color c=p<=fraction?on:p<=trail?lost:new Color(.08f,.12f,.13f);Fill(cell,c);if(p<=fraction)Fill(new Rect(cell.x,cell.y,cell.width,2),Color.Lerp(on,Color.white,.55f));}
  }
  // One life bar for everyone (player, enemies, bosses, overhead): every gauge is a row of
  // holographic capsules (Kit/Cell_*.png) clipped to its groove, so it never spills sideways.
  public static readonly Color PlayerLife=new Color(.3f,.95f,.35f),EnemyLife=new Color(.95f,.18f,.16f);
  static string CellFor(Color c){Color.RGBToHSV(c,out float h,out float sat,out _);if(sat<.25f)return "Cell_Grey";if(h<.045f||h>.93f)return "Cell_Red";if(h<.14f)return "Cell_Orange";if(h<.42f)return "Cell_Green";return "Cell_Cyan";}
  public static void Capsules(Rect groove,float fraction,float trail,Color color)
  {
   if(Event.current.type!=EventType.Repaint||groove.width<4||groove.height<3)return;
   fraction=Mathf.Clamp01(fraction);trail=Mathf.Max(fraction,Mathf.Clamp01(trail));
   Fill(groove,new Color(.005f,.015f,.018f,.96f));
   float pad=Mathf.Max(1,groove.height*.1f);var inner=new Rect(groove.x+pad,groove.y+pad,groove.width-pad*2,groove.height-pad*2);
   float cw=Mathf.Max(2,inner.height*.39f),gap=Mathf.Max(1,cw*.32f);
   int n=Mathf.Max(1,Mathf.FloorToInt((inner.width+gap)/(cw+gap)));
   float used=n*cw+(n-1)*gap,x=inner.x+(inner.width-used)*.5f;
   string lit=CellFor(color);bool tiny=inner.height<9;
   GUI.BeginClip(groove);float ox=groove.x,oy=groove.y;
   float lead=fraction*n;
   for(int i=0;i<n;i++,x+=cw+gap)
   {
    var cell=new Rect(x-ox,inner.y-oy,cw,inner.height);
    float on=Mathf.Clamp01(lead-i);                       // partial last cell fades in
    if(tiny){Fill(cell,new Color(color.r*.16f,color.g*.16f,color.b*.16f));if(on>0)Fill(cell,new Color(color.r,color.g,color.b,on));else if((i+.5f)/n<=trail)Fill(cell,new Color(1,.55f,.15f,.9f));continue;}
    NexoUi.DrawKit(cell,"Cell_Grey",.22f);
    if(on>0)NexoUi.DrawKit(cell,lit,on);else if((i+.5f)/n<=trail)NexoUi.DrawKit(cell,"Cell_Orange",.85f);
   }
   GUI.EndClip();
   Fill(new Rect(groove.x,groove.y,groove.width,1),new Color(1,1,1,.06f));
  }
  public static void LifeBar(Rect r,float fraction,float trail,Color color)
  {
   Fill(new Rect(r.x-3,r.y-3,r.width+6,r.height+6),new Color(0,0,0,.65f));
   Fill(new Rect(r.x-2,r.y-2,r.width+4,r.height+4),new Color(.3f,.36f,.4f));
   Fill(new Rect(r.x-2,r.y-2,r.width+4,1),new Color(.6f,.68f,.72f));
   Fill(new Rect(r.x-2,r.y-2,2,r.height+4),Orange);Fill(new Rect(r.xMax,r.y-2,2,r.height+4),Orange);
   Capsules(r,fraction,trail,color);
  }
  public static void PortraitFrame(Rect r,Texture2D portrait,Color accent)
  {
   PortraitFrame(r,portrait,accent,false);
  }
  public static void PortraitFrame(Rect r,Texture2D portrait,Color accent,bool mirrored)
  {
   NexoUi.DrawKit(r,"Frame_Orange");   // frame first: its center is opaque
   var inner=new Rect(r.x+r.width*.13f,r.y+r.height*.13f,r.width*.74f,r.height*.74f);
   if(mirrored&&portrait){NexoUi.Portrait(inner,null,accent);var tint=GUI.color;GUI.color=Color.white;GUI.DrawTextureWithTexCoords(inner,portrait,new Rect(1,0,-1,1),true);GUI.color=tint;}
   else NexoUi.Portrait(inner,portrait,accent);
  }
  // Painted metal bar frame (Kit/Bar_Long.png, 523x80) with capsules inside its measured groove (x 46–496, y 12–58).
  public static void FramedLifeBar(Rect r,float fraction,float trail,Color color)
  {
   NexoUi.DrawKit(r,"Bar_Long");
   Capsules(new Rect(r.x+r.width*(47f/523),r.y+r.height*(13f/80),r.width*(448f/523),r.height*(44f/80)),fraction,trail,color);
  }
  public static void Shadowed(Rect r,string text,int size,Color color,TextAnchor anchor=TextAnchor.MiddleLeft)
  {
   Label(new Rect(r.x+1,r.y+1,r.width,r.height),text,size,new Color(0,0,0,.8f),anchor);Label(r,text,size,color,anchor);
  }
  // Keyboard key cap (light metal key, dark legend). Returns the x right after the key.
  public static float KeyCap(float x,float y,string key,float h=26)
  {
   float w=Mathf.Max(h,14+key.Length*8.5f);
   Fill(new Rect(x+1,y+3,w,h),new Color(0,0,0,.55f));
   Fill(new Rect(x,y,w,h),new Color(.32f,.36f,.4f));
   Gradient(new Rect(x+1,y+1,w-2,h-5),new Color(.93f,.96f,.98f),new Color(.66f,.72f,.76f));
   Fill(new Rect(x+1,y+h-4,w-2,3),new Color(.42f,.47f,.5f));
   Label(new Rect(x,y-1,w,h-3),key,key.Length>2?11:13,new Color(.06f,.09f,.12f),TextAnchor.MiddleCenter);
   return x+w;
  }
  // One control line: keys ("+" and "/" act as separators) followed by a description.
  public static void ControlRow(float x,float y,string description,params string[] keys)
  {
   foreach(var k in keys){
    if(k=="+"||k=="/"){Label(new Rect(x,y,14,26),k,13,NexoUi.Muted,TextAnchor.MiddleCenter);x+=14;continue;}
    x=KeyCap(x,y,k)+4;
   }
   Label(new Rect(x+4,y,220,26),description,13,NexoUi.Text,TextAnchor.MiddleLeft);
  }
  public static void GamepadControlRow(float x,float y,string description,GamepadButton button)
  {
   float after=GamepadCap(x,y,button);Label(new Rect(after+3,y,230-(after-x)-3,26),description,13,NexoUi.Text,TextAnchor.MiddleLeft);
  }
  public static void GamepadControlRow(float x,float y,string description,string control)
  {
   float after=GamepadTextCap(x,y,control);Label(new Rect(after+3,y,230-(after-x)-3,26),description,13,NexoUi.Text,TextAnchor.MiddleLeft);
  }
  public static void GamepadControlRow(float x,float y,string description,GamepadButton first,GamepadButton second)
  {
   float after=GamepadCap(x,y,first);after=GamepadCap(after+5,y,second);Label(new Rect(after+3,y,230-(after-x)-3,26),description,13,NexoUi.Text,TextAnchor.MiddleLeft);
  }
  public static void GamepadComboRow(float x,float y,string description,GamepadButton button,string direction)
  {
   float after=GamepadCap(x,y,button);after=GamepadTextCap(after+5,y,direction);Label(new Rect(after+3,y,230-(after-x)-3,26),description,13,NexoUi.Text,TextAnchor.MiddleLeft);
  }
  public static void GamepadGestureRow(float x,float y,string description)
  {
   float after=GamepadTextCap(x,y,"↓");after=GamepadTextCap(after+5,y,"R↑");Label(new Rect(after+3,y,230-(after-x)-3,26),description,13,NexoUi.Text,TextAnchor.MiddleLeft);
  }
  public static void CenteredGamepadBinding(Rect r,GamepadButton button)
  {
   string label=button switch{GamepadButton.South=>"×",GamepadButton.East=>"○",GamepadButton.West=>"□",GamepadButton.North=>"△",GamepadButton.LeftShoulder=>"L1",GamepadButton.RightShoulder=>"R1",GamepadButton.LeftTrigger=>"L2",GamepadButton.RightTrigger=>"R2",GamepadButton.LeftStick=>"L3",GamepadButton.RightStick=>"R3",GamepadButton.Select=>"CREATE",GamepadButton.Start=>"OPTIONS",_=>button.ToString().ToUpperInvariant()};
   float width=label.Length>5?64:label.Length>4?56:label.Length>2?46:38;
   GamepadCap(r.center.x-width*.5f,r.y+(r.height-26)*.5f,button);
  }
  static GUIStyle gamepadCapStyle;
  public static float GamepadCap(float x,float y,GamepadButton button)
  {
   bool face=button==GamepadButton.South||button==GamepadButton.East||button==GamepadButton.West||button==GamepadButton.North;
   string label=button switch
   {
    GamepadButton.South=>"×",GamepadButton.East=>"○",GamepadButton.West=>"□",GamepadButton.North=>"△",
    GamepadButton.LeftShoulder=>"L1",GamepadButton.RightShoulder=>"R1",GamepadButton.LeftTrigger=>"L2",GamepadButton.RightTrigger=>"R2",
    GamepadButton.LeftStick=>"L3",GamepadButton.RightStick=>"R3",GamepadButton.Select=>"CREATE",GamepadButton.Start=>"OPTIONS",_=>button.ToString().ToUpperInvariant()
   };
   Color accent=button switch
   {
    GamepadButton.South=>new Color(.25f,.68f,1f),GamepadButton.East=>new Color(1f,.35f,.65f),
    GamepadButton.West=>new Color(1f,.35f,.65f),GamepadButton.North=>new Color(.28f,.9f,.5f),_=>NexoUi.Teal
   };
   float width=face?28:label.Length>5?64:label.Length>4?56:38;var rect=new Rect(x,y+(26-(face?26:22))*.5f,width,face?26:22);
   if(Event.current.type==EventType.Repaint)
   {
    if(face)
    {
     GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,accent,0,13);
     var inner=new Rect(rect.x+2,rect.y+2,rect.width-4,rect.height-4);
     GUI.DrawTexture(inner,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,new Color(.02f,.055f,.07f,.98f),0,11);
     if(gamepadCapStyle==null)gamepadCapStyle=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=20,fontStyle=FontStyle.Bold,padding=new RectOffset(0,0,0,0)};
     gamepadCapStyle.normal.textColor=accent;GUI.Label(rect,label,gamepadCapStyle);
    }
    else
    {
     Fill(rect,new Color(.035f,.095f,.115f,.98f));Fill(new Rect(rect.x,rect.yMax-2,rect.width,2),new Color(accent.r,accent.g,accent.b,.85f));
     Label(new Rect(rect.x,rect.y-1,rect.width,rect.height),label,label.Length>4?9:11,Color.Lerp(NexoUi.Text,accent,.32f),TextAnchor.MiddleCenter);
    }
   }
   return x+width+4;
  }
  static float GamepadTextCap(float x,float y,string label)
  {
   float width=Mathf.Clamp(12+label.Length*8,42,72);var rect=new Rect(x,y+2,width,22);Fill(rect,new Color(.035f,.095f,.115f,.98f));Fill(new Rect(rect.x,rect.yMax-2,rect.width,2),NexoUi.Teal);
   Label(rect,label,11,NexoUi.Text,TextAnchor.MiddleCenter);
   return x+width+4;
  }
  static Texture2D vignette;static GUIStyle field;static TouchScreenKeyboard mobileKeyboard;static Rect mobileKeyboardRect;
  static bool padKeyboardOpen;static Rect padKeyboardField;static string padKeyboardText="";static int padKeyboardRow,padKeyboardColumn,padKeyboardFrame=-1,padKeyboardMax=64;static float padKeyboardRepeatAt;static Vector2Int padKeyboardRepeatDirection;
  static readonly string[][] padKeyboardRows={
   new[]{"1","2","3","4","5","6","7","8","9","0"},
   new[]{"Q","W","E","R","T","Y","U","I","O","P"},
   new[]{"A","S","D","F","G","H","J","K","L","BORRAR"},
   new[]{"Z","X","C","V","B","N","M","-","_"},
   new[]{"ESPACIO","LISTO"}
  };
  public static bool GamepadKeyboardActive=>padKeyboardOpen;
  public static void CloseGamepadKeyboard(){padKeyboardOpen=false;padKeyboardRepeatDirection=Vector2Int.zero;}
  // Full-screen menu backdrop: key art cropped to fill, deep-water tint, vignette and slow caustic bands.
  public static void Backdrop(Texture2D art)
  {
   var screen=new Rect(0,0,Screen.width,Screen.height);
   Fill(screen,new Color(.004f,.02f,.03f));
   if(art){var old=GUI.color;GUI.color=new Color(.55f,.7f,.75f);GUI.DrawTexture(screen,art,ScaleMode.ScaleAndCrop);GUI.color=old;}
   Fill(screen,new Color(.0f,.05f,.07f,.62f));
   float t=Time.unscaledTime;
   for(int i=0;i<7;i++){float y=Screen.height*(.12f*i+.04f)+Mathf.Sin(t*.35f+i*1.7f)*Screen.height*.025f;Fill(new Rect(0,y,Screen.width,Screen.height*.012f),new Color(.2f,.9f,.95f,.025f));}
   if(!vignette){vignette=new Texture2D(64,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};for(int y=0;y<64;y++)for(int x=0;x<64;x++){float d=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f))/45f;vignette.SetPixel(x,y,new Color(0,0,0,Mathf.SmoothStep(0,.85f,d)));}vignette.Apply();}
   GUI.DrawTexture(screen,vignette);
  }
  public static string Field(Rect r,string value,int max)
  {
   if(field==null){field=new GUIStyle(GUI.skin.textField){fontSize=19,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(14,14,6,6)};foreach(var s in new[]{field.normal,field.hover,field.focused,field.active}){s.background=Texture2D.whiteTexture;}field.normal.textColor=field.hover.textColor=NexoUi.Text;field.focused.textColor=field.active.textColor=Color.white;}
   bool padFocus;bool padActivate=NexoUi.FieldControl(r,out padFocus);
   if(padActivate&&NexoInput.UsingGamepad){padKeyboardOpen=true;padKeyboardField=r;padKeyboardText=value;padKeyboardRow=1;padKeyboardColumn=0;padKeyboardRepeatDirection=Vector2Int.zero;}
   if(padKeyboardOpen&&padKeyboardField==r)
   {
    if(!NexoInput.UsingGamepad)CloseGamepadKeyboard();
    else{padKeyboardMax=max;HandleGamepadKeyboard(max);value=padKeyboardText;}
   }
   bool touchFocus=MobileTouchControls.TryGetPointer(out var touchPosition)&&r.Contains(touchPosition);
   if(GUI.enabled&&MobileTouchControls.TryConsumeTap(r)&&MobileTouchControls.IsEnabled)
   {
    var keyboardType=max<=5?TouchScreenKeyboardType.NumberPad:max>=30?TouchScreenKeyboardType.NumbersAndPunctuation:TouchScreenKeyboardType.Default;
    mobileKeyboard=TouchScreenKeyboard.Open(value,keyboardType,false,false,false,false,"Escribe aquí",max);mobileKeyboardRect=r;
   }
   bool focus=GUI.enabled&&(r.Contains(Event.current.mousePosition)||touchFocus||padFocus||padKeyboardOpen&&padKeyboardField==r||MobileTouchControls.IsEnabled&&mobileKeyboard!=null&&mobileKeyboardRect==r);
   Fill(r,focus?NexoUi.Teal:NexoUi.Edge);
   var old=GUI.backgroundColor;GUI.backgroundColor=GUI.enabled?new Color(.03f,.075f,.095f):new Color(.04f,.06f,.07f);
   string result=GUI.TextField(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),value,max,field);
   if(MobileTouchControls.IsEnabled&&mobileKeyboard!=null&&mobileKeyboardRect==r)
   {
    if(mobileKeyboard.status!=TouchScreenKeyboard.Status.Canceled)result=mobileKeyboard.text;
    if(mobileKeyboard.status==TouchScreenKeyboard.Status.Done||mobileKeyboard.status==TouchScreenKeyboard.Status.Canceled)mobileKeyboard=null;
   }
   GUI.backgroundColor=old;Fill(new Rect(r.x,r.yMax-2,r.width,2),focus?NexoUi.Teal:NexoUi.Edge*1.5f);
   return result;
  }
  static Vector2Int ReadPadKeyboardStep()
  {
   var step=NexoInput.NavDirection;if(step==Vector2Int.zero){padKeyboardRepeatDirection=Vector2Int.zero;return step;}
   if(step!=padKeyboardRepeatDirection){padKeyboardRepeatDirection=step;padKeyboardRepeatAt=Time.unscaledTime+.3f;return step;}
   if(Time.unscaledTime>=padKeyboardRepeatAt){padKeyboardRepeatAt=Time.unscaledTime+.12f;return step;}
   return Vector2Int.zero;
  }
  static void HandleGamepadKeyboard(int max)
  {
   if(padKeyboardFrame==Time.frameCount)return;padKeyboardFrame=Time.frameCount;
   var step=ReadPadKeyboardStep();if(step.x!=0)padKeyboardColumn=Mathf.Clamp(padKeyboardColumn+step.x,0,padKeyboardRows[padKeyboardRow].Length-1);
   if(step.y!=0){padKeyboardRow=Mathf.Clamp(padKeyboardRow+step.y,0,padKeyboardRows.Length-1);padKeyboardColumn=Mathf.Clamp(padKeyboardColumn,0,padKeyboardRows[padKeyboardRow].Length-1);}
   if(NexoInput.Cancel){CloseGamepadKeyboard();return;}
   if(NexoInput.Confirm)ApplyGamepadKey(max);
  }
  static void ApplyGamepadKey(int max)
  {
   string key=padKeyboardRows[padKeyboardRow][padKeyboardColumn];
   if(key=="LISTO"){CloseGamepadKeyboard();return;}
   if(key=="BORRAR"){if(padKeyboardText.Length>0)padKeyboardText=padKeyboardText.Substring(0,padKeyboardText.Length-1);return;}
   string addition=key=="ESPACIO"?" ":key;
   if(padKeyboardText.Length<max)padKeyboardText+=addition;
  }
  public static void DrawGamepadKeyboardOverlay(){if(padKeyboardOpen&&Event.current.type==EventType.Repaint)DrawGamepadKeyboard();}
  static void DrawGamepadKeyboard()
  {
   var panel=new Rect(270,174,740,372);NexoUi.Panel(panel);NexoUi.Title(new Rect(panel.x+24,panel.y+16,panel.width-48,52),"TECLADO EN PANTALLA","Elige letras o números con la cruceta o el stick.");
   var typed=new Rect(panel.x+28,panel.y+72,panel.width-56,32);Fill(typed,new Color(.015f,.04f,.05f,.98f));NexoUi.Write(new Rect(typed.x+10,typed.y,typed.width-20,typed.height),padKeyboardText,16,NexoUi.Text,TextAnchor.MiddleLeft,true);
   float startY=panel.y+118,gap=5,rowH=37,available=panel.width-56,cell=(available-gap*9)/10;
   for(int row=0;row<padKeyboardRows.Length;row++)
   {
    var keys=padKeyboardRows[row];float y=startY+row*(rowH+gap);
    if(row==4)
    {
     float width=(available-gap)/2;
     for(int col=0;col<keys.Length;col++)DrawGamepadKey(new Rect(panel.x+28+col*(width+gap),y,width,rowH),keys[col],padKeyboardRow==row&&padKeyboardColumn==col,row,col);
    }
    else for(int col=0;col<keys.Length;col++)DrawGamepadKey(new Rect(panel.x+28+col*(cell+gap),y,cell,rowH),keys[col],padKeyboardRow==row&&padKeyboardColumn==col,row,col);
   }
   NexoUi.WriteRich(new Rect(panel.x+24,panel.yMax-24,panel.width-48,18),"<color=#56B9FF>×</color> elegir   <color=#F26FA8>○</color> cerrar",12,NexoUi.Muted,TextAnchor.MiddleCenter,true);
  }
  static void DrawGamepadKey(Rect r,string key,bool selected,int row,int column)
  {
   var e=Event.current;
   if(e.type==EventType.MouseDown&&e.button==0&&r.Contains(e.mousePosition)){padKeyboardRow=row;padKeyboardColumn=column;ApplyGamepadKey(padKeyboardMax);e.Use();}
   if(selected)Fill(r,new Color(.1f,.5f,.55f));else Fill(r,new Color(.035f,.095f,.115f,.98f));
   NexoHud.Brackets(r,selected?NexoHud.Orange:NexoUi.Edge,7,selected?2:1);
   NexoUi.Write(new Rect(r.x+2,r.y,r.width-4,r.height),key,selected?14:12,selected?Color.white:NexoUi.Text,TextAnchor.MiddleCenter,true);
  }
  static readonly System.Collections.Generic.Dictionary<int,GUIStyle> labelStyles=new System.Collections.Generic.Dictionary<int,GUIStyle>();
  public static void Label(Rect r,string value,int size,Color color,TextAnchor alignment=TextAnchor.UpperLeft){int key=size*16+(int)alignment;if(!labelStyles.TryGetValue(key,out var style)){style=new GUIStyle(GUI.skin.label){fontSize=size,fontStyle=size>=22?FontStyle.Bold:FontStyle.Normal,alignment=alignment,wordWrap=true};labelStyles[key]=style;}style.normal.textColor=color;GUI.Label(r,value,style);}
  // Menu buttons come from the shared UI kit (states + keyboard/gamepad focus).
  public static bool Button(Rect r,string title)=>NexoUi.Action(r,title);
  public static bool PrimaryButton(Rect r,string title)=>NexoUi.Action(r,title,true);
  public static void HealthBar(Rect r,float fraction,Color color){Panel(r);Capsules(new Rect(r.x+12,r.y+10,r.width-24,r.height-20),fraction,fraction,color);}
  readonly Dictionary<EnemyCombatant,float> combatants=new Dictionary<EnemyCombatant,float>();
  readonly List<ArenaSession.RivalHudInfo> multiplayerRivals=new List<ArenaSession.RivalHudInfo>();
  float nextCombatScan;
  void DrawOpponents(){
   var arena=ArenaSession.Current;
   if(arena){
    arena.CopyRivalHudInfo(multiplayerRivals);
    if(multiplayerRivals.Count>0){
     multiplayerRivals.Sort((a,b)=>((a.position-player.transform.position).sqrMagnitude).CompareTo((b.position-player.transform.position).sqrMagnitude));
     var rival=multiplayerRivals[0];float fraction=Mathf.Clamp01(rival.health/100f);
     PortraitFrame(new Rect(1166,14,98,98),rival.female?femalePortrait:malePortrait,EnemyLife,true);
     FramedLifeBar(new Rect(826,20,340,52),fraction,fraction,EnemyLife);
     Shadowed(new Rect(846,72,316,20),(string.IsNullOrEmpty(rival.name)?"JUGADOR "+rival.clientId:rival.name).ToUpperInvariant(),15,Color.white,TextAnchor.MiddleRight);
     Shadowed(new Rect(846,92,316,16),Mathf.CeilToInt(rival.health)+" / 100 PV",11,new Color(1,.75f,.7f),TextAnchor.MiddleRight);
     for(int i=1;i<Mathf.Min(4,multiplayerRivals.Count);i++){
      var other=multiplayerRivals[i];float y=124+(i-1)*42;float otherFraction=Mathf.Clamp01(other.health/100f);var row=Plate(new Rect(1030,y,234,36),false,EnemyLife);
      Label(new Rect(row.x+4,row.y,140,row.height),string.IsNullOrEmpty(other.name)?"JUGADOR "+other.clientId:other.name,11,NexoUi.Text,TextAnchor.MiddleLeft);
      LifeBar(new Rect(row.x+140,row.y+9,row.width-150,row.height-18),otherFraction,otherFraction,EnemyLife);
     }
     return;
    }
   }
   if(Time.unscaledTime>=nextCombatScan){
    nextCombatScan=Time.unscaledTime+.3f;
    foreach(var enemy in FindObjectsByType<EnemyCombatant>(FindObjectsSortMode.None)){
     var ai=enemy.GetComponent<EnemyShooter>();
     if(!enemy.IsDead&&((ai&&ai.IsPursuing)||Time.time-enemy.LastDamageTime<8))combatants[enemy]=Time.time;
    }
    foreach(var enemy in combatants.Keys.ToArray())if(!enemy||enemy.IsDead||Time.time-combatants[enemy]>8)combatants.Remove(enemy);
   }
   var targets=combatants.Keys.Where(e=>e&&!e.IsDead).OrderBy(e=>(e.transform.position-player.transform.position).sqrMagnitude).Take(4).ToArray();
   var red=EnemyLife;
   for(int i=0;i<targets.Length;i++){
    var e=targets[i];float fraction=e.Health/Mathf.Max(1,e.maxHealth);
    if(i==0){
     // Main target mirrors the player block: bar on the left, portrait on the right.
     PortraitFrame(new Rect(1166,14,98,98),e.portrait,red);
     var plate=new Rect(826,20,340,52);FramedLifeBar(plate,fraction,fraction,red);
     Shadowed(new Rect(846,72,316,20),e.displayName.ToUpperInvariant(),15,Color.white,TextAnchor.MiddleRight);
     Shadowed(new Rect(846,92,316,16),Mathf.CeilToInt(e.Health)+" / "+e.maxHealth+" PV",11,new Color(1,.75f,.7f),TextAnchor.MiddleRight);
    }else{
     float y=124+(i-1)*42;var plate=Plate(new Rect(1030,y,234,36),false,new Color(.7f,.35f,.1f));
     Label(new Rect(plate.x+4,plate.y,140,plate.height),e.displayName,11,NexoUi.Text,TextAnchor.MiddleLeft);
     LifeBar(new Rect(plate.x+140,plate.y+9,plate.width-150,plate.height-18),fraction,fraction,red);
    }
   }
  }
  void OnGUI()
  {
   if(GameSession.Blocked||!health||!player||GetComponent<SlugInventory>().IsOpen)return;var old=GUI.matrix;Scale();
   // Player block (top-left): framed portrait + segmented life gauge.
   bool critical=shown<.25f;
   PortraitFrame(new Rect(16,14,98,98),player.female.activeSelf?femalePortrait:malePortrait,Cyan);
   var plate=new Rect(114,20,340,52);
   Color life=critical?new Color(1,.25f,.2f):PlayerLife;
   if(critical&&Mathf.Repeat(Time.unscaledTime,.8f)<.4f)life=Color.Lerp(life,Color.white,.35f);
   FramedLifeBar(plate,shown,trail,life);
   NexoUi.DrawKit(new Rect(122,74,16,14),"Icon_Heart");Shadowed(new Rect(142,72,292,16),health.IsDead?"DERROTADO":Mathf.CeilToInt(health.Health)+" / "+health.maxHealth+" PV"+(critical?"  ·  VIDA CRÍTICA":""),11,critical?new Color(1,.5f,.45f):new Color(.7f,.95f,.9f));
   DrawOpponents();
   if(boss&&boss.CampaignComplete){NexoUi.Card(new Rect(350,115,580,85),Gold);Label(new Rect(365,130,550,60),"HISTORIA COMPLETADA\nEsc · guardar partida",22,Cyan,TextAnchor.MiddleCenter);}
   GUI.matrix=old;
  }
 }
}
