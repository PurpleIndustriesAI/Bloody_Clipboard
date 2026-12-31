using System;
namespace BloodyClipboard {
 // Astra: exact served model unavailable. Product shortcut lifecycle with explicit owner selection.
 internal enum ShortcutMode { Off=0, Alternate=1, WindowsNative=2, WindowsReplacement=3, Held=4 }
 internal interface IShortcutPort {
  bool Register(ShortcutMode mode);
  bool Unregister();
  HookStartResult StartReplacement();
  bool StopReplacement();
  void RefreshReplacement();
  bool AcceptReplacement(long notice);
 }
 internal sealed class NativeShortcutPort:IShortcutPort {
  private readonly IntPtr window;private NarrowWinV replacement;
  internal NativeShortcutPort(IntPtr w){window=w;}
  public bool Register(ShortcutMode mode){if(mode!=ShortcutMode.Alternate&&mode!=ShortcutMode.WindowsNative)return false;uint mods=mode==ShortcutMode.Alternate?0x0006u:0x0008u;return Native.RegisterHotKey(window,Native.HOTKEY_ID,mods|0x4000,0x56);}
  public bool Unregister(){return Native.UnregisterHotKey(window,Native.HOTKEY_ID);}
  public HookStartResult StartReplacement(){if(replacement!=null)return HookStartResult.CleanupHeld;replacement=new NarrowWinV(window);HookStartResult result=replacement.Start();if(result==HookStartResult.UnavailableClean)replacement=null;return result;}
  public bool StopReplacement(){if(replacement==null)return true;if(!replacement.Stop())return false;replacement=null;return true;}
  public void RefreshReplacement(){if(replacement!=null)replacement.RefreshPermit();}
  public bool AcceptReplacement(long notice){return replacement!=null&&replacement.AcceptNotice(notice);}
 }
 internal sealed class ProductShortcut {
  private readonly IShortcutPort port;private bool changing;
  internal ShortcutMode Mode{get;private set;}
  internal ProductShortcut(IShortcutPort p){if(p==null)throw new ArgumentNullException("port");port=p;}
  internal bool Select(ShortcutMode requested,bool ownerApproved){
   if(changing||Mode==ShortcutMode.Held||!ownerApproved||(int)requested<(int)ShortcutMode.Off||(int)requested>(int)ShortcutMode.WindowsReplacement)return false;
   if(Mode==requested)return true;
   changing=true;
   try{
    if(Mode==ShortcutMode.WindowsReplacement){Mode=ShortcutMode.Held;if(!port.StopReplacement())return false;}
    else if(Mode==ShortcutMode.Alternate||Mode==ShortcutMode.WindowsNative){Mode=ShortcutMode.Held;if(!port.Unregister())return false;}
    Mode=ShortcutMode.Off;
    if(requested==ShortcutMode.Off)return true;
    Mode=ShortcutMode.Held; // reserve before native effect, no new action if cleanup uncertain
    if(requested==ShortcutMode.WindowsReplacement){
     HookStartResult started=port.StartReplacement();if(started!=HookStartResult.Active){if(started==HookStartResult.UnavailableClean)Mode=ShortcutMode.Off;return false;}
    }else if(!port.Register(requested)){Mode=ShortcutMode.Off;return false;}
    Mode=requested;return true;
   }catch{return false;}finally{changing=false;}
  }
  internal void Refresh(){if(!changing&&Mode==ShortcutMode.WindowsReplacement){try{port.RefreshReplacement();}catch{Select(ShortcutMode.Off,true);}}}
  internal bool NativeNotice(int id){return !changing&&id==Native.HOTKEY_ID&&(Mode==ShortcutMode.Alternate||Mode==ShortcutMode.WindowsNative);}
  internal bool ReplacementNotice(long id){if(changing||Mode!=ShortcutMode.WindowsReplacement||id<=0)return false;try{return port.AcceptReplacement(id)&&Mode==ShortcutMode.WindowsReplacement&&!changing;}catch{Select(ShortcutMode.Off,true);return false;}}
 }
}
