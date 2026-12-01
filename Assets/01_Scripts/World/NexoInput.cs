using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Controls;
namespace Nexoterra.World
{
 // PS5 (DualSense) / any gamepad layer, combined with keyboard and mouse by the callers.
 // Fixed: left stick move, right stick camera, L1/R1 cycle slugs, D-pad left corrupts, D-pad and shoulder combos select slots, Options pauses.
 // Remappable (saved in PlayerPrefs): see Act. Defaults: R2 shoot, L2 aim, Square reload, Cross collect/feed,
 // Circle (+ stick sideways) roll, Triangle backpack, R3 companion, D-pad left converts with dark water.
 public static class NexoInput
 {
  public enum Act{Shoot,Aim,Reload,Interact,Dodge,Backpack,Map,Companion,Corrupt}
  public static readonly string[] ActNames={"Lanzar","Apuntar","Recargar","Recoger / alimentar","Voltereta","Mochila","Mapa","Compañera","Transformar en malvada"};
  static readonly GamepadButton[] Defaults={GamepadButton.RightTrigger,GamepadButton.LeftTrigger,GamepadButton.West,GamepadButton.South,GamepadButton.East,GamepadButton.North,GamepadButton.Select,GamepadButton.RightStick,GamepadButton.DpadLeft};
  // Buttons that can be assigned; D-pad left is reserved for the corruption action.
  public static readonly GamepadButton[] Assignable={GamepadButton.South,GamepadButton.East,GamepadButton.West,GamepadButton.North,GamepadButton.LeftShoulder,GamepadButton.RightShoulder,GamepadButton.LeftTrigger,GamepadButton.RightTrigger,GamepadButton.LeftStick,GamepadButton.RightStick,GamepadButton.Select,GamepadButton.DpadLeft};
  static GamepadButton[] binds;
  static bool gamepadScheme,schemeInitialized;
  static NexoInput(){InputSystem.onDeviceChange+=OnDeviceChange;InputSystem.onAfterUpdate+=RefreshScheme;}
  static string Key(Act a)=>"Nexoterra.Pad."+a;
  public static GamepadButton Binding(Act a){Load();return binds[(int)a];}
  public static void SetBinding(Act a,GamepadButton b)
  {
   Load();int i=(int)a;var old=binds[i];
   // Swap with whichever action already used that button, so nothing ends up unbound.
   for(int j=0;j<binds.Length;j++)if(j!=i&&binds[j]==b){binds[j]=old;PlayerPrefs.SetInt(Key((Act)j),(int)old);}
   binds[i]=b;PlayerPrefs.SetInt(Key(a),(int)b);PlayerPrefs.Save();
  }
  public static void ResetBindings(){binds=(GamepadButton[])Defaults.Clone();for(int i=0;i<binds.Length;i++)PlayerPrefs.DeleteKey(Key((Act)i));PlayerPrefs.Save();}
  static void Load(){if(binds!=null)return;binds=new GamepadButton[Defaults.Length];for(int i=0;i<binds.Length;i++)binds[i]=(GamepadButton)PlayerPrefs.GetInt(Key((Act)i),(int)Defaults[i]);if(PlayerPrefs.HasKey(Key(Act.Corrupt))&&binds[(int)Act.Corrupt]==GamepadButton.LeftStick){binds[(int)Act.Corrupt]=GamepadButton.DpadLeft;PlayerPrefs.SetInt(Key(Act.Corrupt),(int)GamepadButton.DpadLeft);PlayerPrefs.Save();}}
  public static string ButtonName(GamepadButton b)=>b switch{
   GamepadButton.South=>"<color=#56B9FF>×</color>",GamepadButton.East=>"<color=#F26FA8>○</color>",GamepadButton.West=>"<color=#F26FA8>□</color>",GamepadButton.North=>"<color=#53E38A>△</color>",
   GamepadButton.LeftShoulder=>"L1",GamepadButton.RightShoulder=>"R1",GamepadButton.LeftTrigger=>"L2",GamepadButton.RightTrigger=>"R2",
   GamepadButton.LeftStick=>"L3",GamepadButton.RightStick=>"R3",GamepadButton.Select=>"Create",GamepadButton.Start=>"Options",GamepadButton.DpadLeft=>"←",_=>b.ToString()};
  static ButtonControl Ctl(Act a){var p=Pad;return p==null?null:p[Binding(a)];}
  public static bool Pressed(Act a){var c=Ctl(a);return c!=null&&c.wasPressedThisFrame;}
  public static bool HeldAct(Act a){var c=Ctl(a);return c!=null&&c.isPressed;}
  // Returns the assignable button pressed this frame, or null.
  public static GamepadButton? AnyAssignablePressed(){var p=Pad;if(p==null)return null;foreach(var b in Assignable)if(p[b].wasPressedThisFrame)return b;return null;}

  public static Gamepad Pad
  {
   get
   {
    var current=Gamepad.current;if(current!=null&&current.added)return current;
    foreach(var candidate in Gamepad.all)if(candidate!=null&&candidate.added)return candidate;
    return null;
   }
  }
  public static bool UsingGamepad=>Pad!=null&&gamepadScheme;
  public static void NotifyTouchActivity(){gamepadScheme=false;schemeInitialized=true;}
  public static bool UsingTouch=>MobileTouchControls.IsEnabled&&!UsingGamepad;
  public static string ActiveDeviceLabel
  {
   get
   {
    if(UsingGamepad){string name=Pad.displayName??"";return name.IndexOf("DualSense",System.StringComparison.OrdinalIgnoreCase)>=0||name.IndexOf("DualShock",System.StringComparison.OrdinalIgnoreCase)>=0?"DUALSENSE":"MANDO";}
    return UsingTouch?"TÁCTIL":"TECLADO + RATÓN";
   }
  }
  static void OnDeviceChange(InputDevice device,InputDeviceChange change)
  {
   if(!(device is Gamepad))return;
   if(change==InputDeviceChange.Added){gamepadScheme=true;schemeInitialized=true;}
   else if(change==InputDeviceChange.Removed&&Pad==null)gamepadScheme=false;
  }
  static bool HasGamepadActivity(Gamepad p)
  {
   return p.leftStick.ReadValue().sqrMagnitude>.04f||p.rightStick.ReadValue().sqrMagnitude>.04f||p.dpad.ReadValue().sqrMagnitude>.04f||
    p.buttonSouth.wasPressedThisFrame||p.buttonEast.wasPressedThisFrame||p.buttonWest.wasPressedThisFrame||p.buttonNorth.wasPressedThisFrame||
    p.leftShoulder.wasPressedThisFrame||p.rightShoulder.wasPressedThisFrame||p.leftStickButton.wasPressedThisFrame||p.rightStickButton.wasPressedThisFrame||
    p.startButton.wasPressedThisFrame||p.selectButton.wasPressedThisFrame||p.leftTrigger.isPressed||p.rightTrigger.isPressed;
  }
  static void RefreshScheme()
  {
   var pad=Pad;
   if(!schemeInitialized){gamepadScheme=pad!=null;schemeInitialized=true;}
   if(pad==null){gamepadScheme=false;return;}
   if(HasGamepadActivity(pad))gamepadScheme=true;
   var keyboard=Keyboard.current;if(keyboard!=null&&keyboard.anyKey.wasPressedThisFrame)gamepadScheme=false;
   var mouse=Mouse.current;
   if(mouse!=null&&(mouse.leftButton.wasPressedThisFrame||mouse.rightButton.wasPressedThisFrame||mouse.middleButton.wasPressedThisFrame||mouse.delta.ReadValue().sqrMagnitude>36f))gamepadScheme=false;
   if(MobileTouchControls.HasTouchActivity)gamepadScheme=false;
  }
  static bool Down(ButtonControl b)=>b!=null&&b.wasPressedThisFrame;
  static bool Held(ButtonControl b)=>b!=null&&b.isPressed;
  public static Vector2 Move{get{var touch=MobileTouchControls.Move;if(touch.sqrMagnitude>.01f)return touch;var p=Pad;if(p==null)return Vector2.zero;var v=p.leftStick.ReadValue();return v.magnitude<.15f?Vector2.zero:v;}}
  public static Vector2 Look{get{var p=Pad;if(p==null)return Vector2.zero;var v=p.rightStick.ReadValue();return v.magnitude<.12f?Vector2.zero:v*v.magnitude;}}
  public static bool Sprint=>Move.sqrMagnitude>.01f;
  public static bool Aim=>MobileTouchControls.Aim||HeldAct(Act.Aim);
  public static bool Shoot=>MobileTouchControls.ShootPressed||Pressed(Act.Shoot);
  public static bool Reload=>Pressed(Act.Reload);
  public static bool Interact=>MobileTouchControls.InteractPressed||Pressed(Act.Interact);
  public static bool Dodge=>MobileTouchControls.DodgePressed||Pressed(Act.Dodge);
  public static bool Backpack=>Pressed(Act.Backpack);
  public static bool Map=>MobileTouchControls.MapPressed||Pressed(Act.Map);
  public static bool Companion=>MobileTouchControls.CompanionPressed||Pressed(Act.Companion);
  public static bool Corrupt=>Pressed(Act.Corrupt);
  public static bool Pause=>MobileTouchControls.PausePressed||Pad!=null&&Down(Pad.startButton);
  public static bool EmotesPressed=>UsingGamepad&&Pad!=null&&!Held(Pad.leftShoulder)&&!Held(Pad.rightShoulder)&&Down(Pad.dpad.down);
  // Once the hold gesture starts, always report its release even if another input
  // switches the active UI scheme or L1 is pressed while the D-pad is held.
  public static bool EmotesReleased=>Pad!=null&&Pad.dpad.down.wasReleasedThisFrame;
  public static bool GestureSelected=>Pad!=null&&Pad.rightStick.ReadValue().y>.58f;
  public static int Cycle=>Pad==null||Held(Pad.leftShoulder)&&Pad.dpad.ReadValue().sqrMagnitude>0||Held(Pad.rightShoulder)&&Down(Pad.dpad.down)?0:Down(Pad.rightShoulder)?1:Down(Pad.leftShoulder)?-1:0;
  // D-pad up/right select slots 1/2; L1+down and R1+down select slots 3/4. D-pad left converts; down alone is held for gestures.
  public static int Slot{get{var p=Pad;if(p==null)return -1;if(Held(p.leftShoulder))return Down(p.dpad.down)?2:-1;if(Held(p.rightShoulder))return Down(p.dpad.down)?3:-1;if(Down(p.dpad.up))return 0;if(Down(p.dpad.right))return 1;return -1;}}
  // Menu-style direction this frame (D-pad or left-stick flick).
  public static Vector2Int NavStep{get{var p=Pad;if(p==null)return Vector2Int.zero;int x=(Down(p.dpad.right)||Down(p.leftStick.right)?1:0)-(Down(p.dpad.left)||Down(p.leftStick.left)?1:0);int y=(Down(p.dpad.down)||Down(p.leftStick.down)?1:0)-(Down(p.dpad.up)||Down(p.leftStick.up)?1:0);return new Vector2Int(x,y);}}
  public static Vector2Int NavDirection{get{var p=Pad;if(p==null)return Vector2Int.zero;Vector2 d=p.dpad.ReadValue();if(d.sqrMagnitude<.25f){d=p.leftStick.ReadValue();if(d.sqrMagnitude<.36f)return Vector2Int.zero;}return Mathf.Abs(d.x)>Mathf.Abs(d.y)?new Vector2Int(d.x>0?1:-1,0):new Vector2Int(0,d.y>0?-1:1);}}
  public static bool Confirm=>UsingGamepad&&Pad!=null&&Down(Pad.buttonSouth);
  public static bool Cancel=>UsingGamepad&&Pad!=null&&Down(Pad.buttonEast);
  public static bool AnyActivity{get{var p=Pad;return MobileTouchControls.HasGameplayActivity||Move!=Vector2.zero||Look!=Vector2.zero||p!=null&&HasGamepadActivity(p);}}

  public static void DrawGameplayControls(float left,float right,float y,float step)
  {
   if(UsingGamepad)
   {
    NexoHud.GamepadControlRow(left,y,"mover · siempre corre","L-STICK");
    NexoHud.GamepadControlRow(left,y+step,"voltereta",Binding(Act.Dodge));NexoHud.GamepadControlRow(left,y+step*2,"recoger / alimentar",Binding(Act.Interact));
    NexoHud.GamepadGestureRow(left,y+step*3,"mantén ↓ · suelta para bailar");NexoHud.GamepadControlRow(left,y+step*4,"mapa",Binding(Act.Map));
    NexoHud.GamepadControlRow(left,y+step*5,"menú / convertir",GamepadButton.Start,Binding(Act.Corrupt));
    NexoHud.GamepadControlRow(right,y,"apuntar",Binding(Act.Aim));NexoHud.GamepadControlRow(right,y+step,"lanzar",Binding(Act.Shoot));
    NexoHud.GamepadControlRow(right,y+step*2,"recargar",Binding(Act.Reload));NexoHud.GamepadControlRow(right,y+step*3,"mochila",Binding(Act.Backpack));
    NexoHud.GamepadControlRow(right,y+step*4,"compañera",Binding(Act.Companion));NexoHud.GamepadControlRow(right,y+step*5,"aceptar / volver",GamepadButton.South,GamepadButton.East);
   }
   else if(UsingTouch)
   {
    NexoHud.ControlRow(left,y,"mover / correr · joystick");NexoHud.ControlRow(left,y+step,"voltereta","Icono bota");NexoHud.ControlRow(left,y+step*2,"recoger / alimentar","Usar");
    NexoHud.ControlRow(left,y+step*3,"mapa · botón superior");NexoHud.ControlRow(left,y+step*4,"menú · pausa");
    NexoHud.ControlRow(right,y,"autoapunta al centrar");NexoHud.ControlRow(right,y+step,"disparo manual · lanzadora");
    NexoHud.ControlRow(right,y+step*2,"recargar","Automática");NexoHud.ControlRow(right,y+step*3,"mochila","HUD");
    NexoHud.ControlRow(right,y+step*4,"compañera","COMP");NexoHud.ControlRow(right,y+step*5,"menú","Ⅱ");
   }
   else
   {
    NexoHud.ControlRow(left,y,"mover / correr","W","A","S","D");
    NexoHud.ControlRow(left,y+step,"voltereta","Ctrl","+","A","/","D");NexoHud.ControlRow(left,y+step*2,"recoger","E");
    NexoHud.ControlRow(left,y+step*3,"alimentar","F");NexoHud.ControlRow(left,y+step*4,"gestos","B");NexoHud.ControlRow(left,y+step*5,"mapa","M");
    NexoHud.ControlRow(right,y,"apuntar","Clic der");NexoHud.ControlRow(right,y+step,"lanzar","Clic izq");
    NexoHud.ControlRow(right,y+step*2,"recargar","R");NexoHud.ControlRow(right,y+step*3,"mochila","Alt");
    NexoHud.ControlRow(right,y+step*4,"compañera","G");NexoHud.ControlRow(right,y+step*5,"menú","Esc");
   }
  }

  // ---- Settings page for remapping ----
  static int listening=-1,listenFrame;
  public static bool Listening=>listening>=0;
  // Returns true when the player leaves the page.
  public static bool DrawPage(Rect rect)
  {
   NexoUi.Title(new Rect(rect.x,rect.y,rect.width,70),"CONTROLES DEL MANDO",Pad==null?"No hay mando conectado. Conecta un DualSense por USB o Bluetooth.":"Mando: "+Pad.displayName+". Elige una acción y pulsa el botón nuevo.");
   bool wasListening=listening>=0;
   if(listening>=0&&Time.frameCount>listenFrame+1)
   {
    var b=AnyAssignablePressed();
    if(b.HasValue){SetBinding((Act)listening,b.Value);listening=-1;}
    else if(Pad!=null&&Pad.startButton.wasPressedThisFrame||Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)listening=-1;
   }
   float y=rect.y+80,half=(rect.width-16)/2,row=46;
   int slot=0;
   for(int i=0;i<ActNames.Length;i++)
   {
    float x=rect.x+(slot%2)*(half+16),yy=y+(slot/2)*row;slot++;
    NexoUi.Write(new Rect(x,yy,half*.5f,38),ActNames[i],14,NexoUi.Text);
    var bindingRect=new Rect(x+half*.5f,yy+2,half*.5f,36);
    if(listening==i){if(NexoUi.Button(bindingRect,"PULSA UN BOTÓN…",true)&&!wasListening&&listening<0){listening=i;listenFrame=Time.frameCount;}}
    else{bool choose=NexoUi.Button(bindingRect,"");NexoHud.CenteredGamepadBinding(bindingRect,Binding((Act)i));if(choose&&!wasListening&&listening<0){listening=i;listenFrame=Time.frameCount;}}
   }
   y+=Mathf.Ceil(ActNames.Length/2f)*row+6;
   NexoUi.WriteRich(new Rect(rect.x,y,rect.width,54),"Fijos: stick izq. mover/correr · stick der. cámara · L1/R1 babosa · ↑/→ ranuras 1/2 · L1+↓ ranura 3 · R1+↓ ranura 4 · ← transforma · Options pausa.\nMantén ↓, mueve R↑ y suelta para bailar. Mochila: cruceta mueve, "+ButtonName(GamepadButton.South)+" coge/suelta, "+ButtonName(GamepadButton.East)+" cancela.",12,NexoUi.Muted);
   if(wasListening||listening>=0)return false;
   float half2=(rect.width-16)/2;
   if(NexoUi.Button(new Rect(rect.x,rect.yMax-50,half2,50),"POR DEFECTO"))ResetBindings();
   bool back=NexoHud.Button(new Rect(rect.x+half2+16,rect.yMax-50,half2,50),"VOLVER");
   return back||NexoUi.BackPressed;
  }
 }
}
