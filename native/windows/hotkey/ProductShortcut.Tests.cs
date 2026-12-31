using System;
namespace BloodyClipboard {
 internal static class ProductShortcutTests {
  private sealed class Fake:IShortcutPort {
   internal int registered,unregistered,started,stopped,refreshed,accepted,startupCleanup;
   internal bool register=true,unregister=true,start=true,stop=true,accept=true;
   internal Action callback;internal bool throwStart,invalidStart;
   public bool Register(ShortcutMode x){registered++;return register;}
   public bool Unregister(){unregistered++;return unregister;}
   public HookStartResult StartReplacement(){started++;if(callback!=null)callback();if(throwStart)throw new InvalidOperationException();if(invalidStart)return (HookStartResult)99;if(start)return HookStartResult.Active;startupCleanup++;return stop?HookStartResult.UnavailableClean:HookStartResult.CleanupHeld;}
   public bool StopReplacement(){stopped++;if(callback!=null)callback();return stop;}
   public void RefreshReplacement(){refreshed++;}
   public bool AcceptReplacement(long id){accepted++;return accept;}
  }
  static int Main(){int n=0;Action<bool> check=x=>{if(!x)throw new Exception("Fixture assertion "+n);n++;};
   var p=new Fake();var s=new ProductShortcut(p);
   check(s.Mode==ShortcutMode.Off&&p.started==0&&p.registered==0);
   check(!s.Select(ShortcutMode.WindowsReplacement,false)&&p.started==0);
   check(!s.ReplacementNotice(1)&&!s.NativeNotice(Native.HOTKEY_ID));
   check(s.Select(ShortcutMode.WindowsReplacement,true)&&p.started==1&&s.Mode==ShortcutMode.WindowsReplacement);
   check(s.Select(ShortcutMode.WindowsReplacement,true)&&p.started==1);
   s.Refresh();check(p.refreshed==1);
   check(!s.NativeNotice(Native.HOTKEY_ID)&&!s.ReplacementNotice(0));
   check(s.ReplacementNotice(1)&&p.accepted==1);
   p.accept=false;check(!s.ReplacementNotice(2));
   check(s.Select(ShortcutMode.Alternate,true)&&p.stopped==1&&p.registered==1&&s.Mode==ShortcutMode.Alternate);
   check(s.NativeNotice(Native.HOTKEY_ID)&&!s.ReplacementNotice(3));
   check(s.Select(ShortcutMode.Off,true)&&p.unregistered==1&&s.Mode==ShortcutMode.Off);
   p.register=false;check(!s.Select(ShortcutMode.WindowsNative,true)&&s.Mode==ShortcutMode.Off&&p.started==1);
   p.start=false;check(!s.Select(ShortcutMode.WindowsReplacement,true)&&p.stopped==1&&p.startupCleanup==1&&s.Mode==ShortcutMode.Off);
   p.start=true;p.stop=false;check(s.Select(ShortcutMode.WindowsReplacement,true));
   check(!s.Select(ShortcutMode.Off,true)&&s.Mode==ShortcutMode.Held);
   int before=p.started;check(!s.Select(ShortcutMode.WindowsReplacement,true)&&p.started==before&&!s.ReplacementNotice(7));
   var q=new Fake{start=false,stop=false};var t=new ProductShortcut(q);
   check(!t.Select(ShortcutMode.WindowsReplacement,true)&&t.Mode==ShortcutMode.Held);
   check(q.startupCleanup==1&&q.stopped==0);check(!t.Select(ShortcutMode.Off,true)&&q.stopped==0);check(!t.Select(ShortcutMode.Alternate,true)&&q.registered==0);
   var v=new Fake();var u=new ProductShortcut(v);v.callback=()=>check(!u.Select(ShortcutMode.Alternate,true));
   check(u.Select(ShortcutMode.WindowsReplacement,true)&&v.registered==0);
   check(u.Select(ShortcutMode.Off,true)&&u.Mode==ShortcutMode.Off);
   var a=new Fake{unregister=false};var b=new ProductShortcut(a);
   check(b.Select(ShortcutMode.Alternate,true));check(!b.Select(ShortcutMode.WindowsReplacement,true)&&b.Mode==ShortcutMode.Held&&a.started==0);
   // A1 exact red: native startup already attempted cleanup, uncertain must never call Stop again.
   var r=new Fake{start=false,stop=false};var held=new ProductShortcut(r);check(!held.Select(ShortcutMode.WindowsReplacement,true));check(r.startupCleanup==1&&r.stopped==0&&held.Mode==ShortcutMode.Held);held.Refresh();check(r.refreshed==0&&!held.ReplacementNotice(1));check(!held.Select(ShortcutMode.Off,true)&&r.stopped==0);
   var clean=new Fake{start=false,stop=true};var c=new ProductShortcut(clean);check(!c.Select(ShortcutMode.WindowsReplacement,true)&&c.Mode==ShortcutMode.Off&&clean.startupCleanup==1&&clean.stopped==0);clean.start=true;check(c.Select(ShortcutMode.WindowsReplacement,true));check(c.Select(ShortcutMode.Off,true)&&clean.stopped==1);
   var unknown=new Fake{throwStart=true};var e=new ProductShortcut(unknown);check(!e.Select(ShortcutMode.WindowsReplacement,true)&&e.Mode==ShortcutMode.Held&&unknown.stopped==0);check(!e.Select(ShortcutMode.Off,true)&&unknown.stopped==0);
   var invalid=new Fake{invalidStart=true};var invalidProduct=new ProductShortcut(invalid);check(!invalidProduct.Select(ShortcutMode.WindowsReplacement,true)&&invalidProduct.Mode==ShortcutMode.Held&&invalid.stopped==0);
   int cleanup=0;check(HookStartup.Settle(true,()=>{cleanup++;return true;})==HookStartResult.Active&&cleanup==0);check(HookStartup.Settle(false,()=>{cleanup++;return true;})==HookStartResult.UnavailableClean&&cleanup==1);check(HookStartup.Settle(false,()=>{cleanup++;return false;})==HookStartResult.CleanupHeld&&cleanup==2);check(HookStartup.Settle(false,()=>{cleanup++;throw new InvalidOperationException();})==HookStartResult.CleanupHeld&&cleanup==3);check(HookStartup.Settle(false,null)==HookStartResult.CleanupHeld);
   Console.WriteLine("PASS "+n+" product shortcut synthetic controls; no hook or native input");return 0;
  }
 }
}
