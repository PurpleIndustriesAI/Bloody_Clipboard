using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
namespace BloodyClipboard {
 // Astra, exact served model unavailable. Narrow dormant helper; no keyboard logging or input injection.
 internal sealed class NarrowChord {
   private bool left,right,vDown,suppressed,blocked,faulted; private int modifiers,injectedRelevant; private long generation;
   private bool Held(){return left||right||vDown||modifiers!=0||injectedRelevant!=0;}
   internal void Reset(){left=right=vDown=suppressed=blocked=faulted=false;modifiers=injectedRelevant=0;generation=0;}
   internal void Fault(){faulted=true;Block();}
   private void Block(){blocked=true;suppressed=false;}
   private void Finish(){if(!Held())Reset();}
   private static int Mod(uint key){switch(key){case 0xa0:return 1;case 0xa1:return 2;case 0xa2:return 4;case 0xa3:return 8;case 0xa4:return 16;case 0xa5:return 32;case 0x10:return 64;case 0x11:return 128;case 0x12:return 256;default:return 0;}}
   // Compatibility for the exact historical pure fixtures, generation 1 is the fictional permit.
   internal bool Step(uint key,bool down,bool injected,bool eligible,Func<bool> notify){return Step(key,down,injected,eligible?1L:0L,notify);}
   // A4: bind the entire observed physical chord to one admitted foreground generation.
   // A5: injected relevant state is separate from physical state. Only its exact injected release clears its bit.
   private static int Relevant(uint key){if(key==0x5b)return 512;if(key==0x5c)return 1024;if(key==0x56)return 2048;return Mod(key);}
   internal static bool RelevantKey(uint key){return Relevant(key)!=0;}
   internal static bool ShouldTrack(bool held,uint key){return held||RelevantKey(key);}
   internal bool Tracking(){return Held();}
   internal bool Step(uint key,bool down,bool injected,long current,Func<bool> notify){
     if(faulted)return false;
     bool held=Held();
     if(injected){
       int bit=Relevant(key);
       if(bit!=0){if(down)injectedRelevant|=bit;else injectedRelevant&=~bit;Block();Finish();}
       else if(held)Block();
       return false;
     }
     if(held&&(current==0||current!=generation))Block();
     if(key==0x5b||key==0x5c){
       if(down&&!held){generation=current;if(current==0)Block();}
       if(down&&(vDown||modifiers!=0))Block();
       if(key==0x5b)left=down;else right=down;
       if(left&&right)Block();Finish();return false;
     }
     int m=Mod(key);
     if(m!=0){if(down){modifiers|=m;Block();}else modifiers&=~m;Finish();return false;}
     if(key!=0x56){if(down&&(left||right))Block();return false;}
     if(!down){bool consume=suppressed&&!blocked&&current!=0&&current==generation;vDown=suppressed=false;Finish();return consume;}
     if(vDown)return suppressed&&!blocked&&current!=0&&current==generation;
     if(!held){generation=current;Block();}
     vDown=true;
     if(blocked||current==0||current!=generation||modifiers!=0||injectedRelevant!=0||left==right)return false;
     try{suppressed=notify();}catch{suppressed=false;}return suppressed;
   }
 }
 // A4: immutable pending notice custody independent of the hook API. No raw key data.
 internal sealed class NoticeFence {
   private sealed class Pending{internal readonly long Id,Generation,At;internal Pending(long id,long generation,long at){Id=id;Generation=generation;At=at;}}
   private Pending pending;private static long sequence;
   internal long Offer(long generation,long now,long ttl){
     if(generation<=0||now<0||ttl<=0)return 0;
     var old=Volatile.Read(ref pending);
     if(old!=null&&(old.Generation!=generation||now<old.At||now-old.At>ttl))Interlocked.CompareExchange(ref pending,null,old);
     long id=Interlocked.Increment(ref sequence);if(id<=0)return 0;
     var value=new Pending(id,generation,now);return Interlocked.CompareExchange(ref pending,value,null)==null?id:0;
   }
   internal void Cancel(long id){var p=Volatile.Read(ref pending);if(p!=null&&p.Id==id)Interlocked.CompareExchange(ref pending,null,p);}
   internal bool Accept(long id,long generation,long now,long ttl){
     var p=Volatile.Read(ref pending);if(p==null||id<=0||p.Id!=id)return false;
     if(Interlocked.CompareExchange(ref pending,null,p)!=p)return false;
     return generation>0&&p.Generation==generation&&now>=p.At&&ttl>0&&now-p.At<=ttl;
   }
   internal void Clear(){Interlocked.Exchange(ref pending,null);}
 }
 internal static class HookCleanup {
   internal static bool Confirmed(bool wasRunning,bool postOkay,bool joined,bool unhooked){return (!wasRunning||postOkay)&&joined&&unhooked;}
 }
 // A2 product startup: a failed attempt settles cleanup once and reports its custody.
 internal enum HookStartResult { CleanupHeld=0, UnavailableClean=1, Active=2 }
 internal static class HookStartup {
   internal static bool WorkerActive(bool enabled,bool stopped,bool alive,bool hookPresent){return enabled&&!stopped&&alive&&hookPresent;}
   internal static HookStartResult Settle(bool active,Func<bool> cleanup){
     if(active)return HookStartResult.Active;
     try{return cleanup!=null&&cleanup()?HookStartResult.UnavailableClean:HookStartResult.CleanupHeld;}catch{return HookStartResult.CleanupHeld;}
   }
 }
 // Shortcut eligibility is independent from clipboard producer trust. No executable path or key history is retained.
 internal static class ShortcutForeground {
   internal static bool Admit(bool normalDesktop,bool ordinaryIntegrity,IntPtr window,uint pid,long creation){return normalDesktop&&ordinaryIntegrity&&window!=IntPtr.Zero&&pid>0&&creation>0;}
   internal static bool Same(IntPtr window,uint pid,long creation,IntPtr currentWindow,uint currentPid,long currentCreation){return window!=IntPtr.Zero&&window==currentWindow&&pid>0&&pid==currentPid&&creation>0&&creation==currentCreation;}
 }
 internal sealed class NarrowWinV:IDisposable {
   internal const int NotifyMessage=0x8001;
   private const int WH_KEYBOARD_LL=13;private const uint WM_KEYDOWN=0x100,WM_KEYUP=0x101,WM_SYSKEYDOWN=0x104,WM_SYSKEYUP=0x105,WM_QUIT=0x12;
   private const uint LLKHF_INJECTED=0x10,LLKHF_LOWER_IL_INJECTED=0x2;
   [StructLayout(LayoutKind.Sequential)]private struct KeyInfo{internal uint vk,scan,flags,time;internal UIntPtr extra;}
   [StructLayout(LayoutKind.Sequential)]private struct Msg{internal IntPtr hwnd;internal uint message;internal UIntPtr wParam;internal IntPtr lParam;internal uint time;internal int x,y;internal uint reserved;}
   [UnmanagedFunctionPointer(CallingConvention.Winapi)]private delegate IntPtr HookProc(int code,IntPtr w,IntPtr l);
   [DllImport("user32.dll",SetLastError=true)]private static extern IntPtr SetWindowsHookEx(int id,HookProc callback,IntPtr module,uint thread);
   [DllImport("user32.dll")]private static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr w,IntPtr l);
   [DllImport("user32.dll",SetLastError=true)]private static extern bool UnhookWindowsHookEx(IntPtr hook);
   [DllImport("user32.dll")]private static extern int GetMessage(out Msg message,IntPtr window,uint low,uint high);
   [DllImport("user32.dll")]private static extern bool PeekMessage(out Msg message,IntPtr window,uint low,uint high,uint remove);
   [DllImport("user32.dll")]private static extern bool TranslateMessage(ref Msg message);
   [DllImport("user32.dll")]private static extern IntPtr DispatchMessage(ref Msg message);
   [DllImport("user32.dll",SetLastError=true)]private static extern bool PostThreadMessage(uint thread,uint message,UIntPtr w,IntPtr l);
   [DllImport("user32.dll",SetLastError=true)]private static extern bool PostMessage(IntPtr hwnd,uint message,UIntPtr w,IntPtr l);
   [DllImport("user32.dll")]private static extern IntPtr GetForegroundWindow();
   [DllImport("user32.dll")]private static extern short GetAsyncKeyState(int key);
   [DllImport("user32.dll")]private static extern IntPtr OpenInputDesktop(uint flags,bool inherit,uint rights);
   [DllImport("user32.dll")]private static extern bool CloseDesktop(IntPtr handle);
   [DllImport("user32.dll",CharSet=CharSet.Unicode)]private static extern bool GetUserObjectInformation(IntPtr handle,int index,StringBuilder text,uint size,out uint needed);
   [DllImport("kernel32.dll")]private static extern uint GetCurrentThreadId();
   [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]private static extern IntPtr GetModuleHandle(string module);
   [DllImport("kernel32.dll",SetLastError=true)]private static extern IntPtr OpenProcess(uint access,bool inherit,uint pid);
   [DllImport("kernel32.dll")]private static extern bool CloseHandle(IntPtr h);
   [DllImport("kernel32.dll")]private static extern uint WaitForSingleObject(IntPtr handle,uint milliseconds);
   [DllImport("kernel32.dll",SetLastError=true)]private static extern bool GetProcessTimes(IntPtr process,out long creation,out long exit,out long kernel,out long user);
   [DllImport("advapi32.dll",SetLastError=true)]private static extern bool OpenProcessToken(IntPtr process,uint access,out IntPtr token);
   [DllImport("advapi32.dll",SetLastError=true)]private static extern bool GetTokenInformation(IntPtr token,int klass,IntPtr data,uint length,out uint needed);
   [DllImport("advapi32.dll")]private static extern IntPtr GetSidSubAuthorityCount(IntPtr sid);
   [DllImport("advapi32.dll")]private static extern IntPtr GetSidSubAuthority(IntPtr sid,uint index);
   private sealed class Permit{internal readonly IntPtr Window;internal readonly uint Pid;internal readonly long Time,Generation,Creation;internal Permit(IntPtr w,uint p,long c,long t,long g){Window=w;Pid=p;Creation=c;Time=t;Generation=g;}}
   private readonly IntPtr target;private readonly NarrowChord chord=new NarrowChord();private readonly ManualResetEvent ready=new ManualResetEvent(false);
   private Thread thread;private HookProc callback;private IntPtr hook;private uint threadId;private volatile bool enabled,workerStopped;private Permit permit;private long generation,invalidatedGeneration;private readonly NoticeFence notices=new NoticeFence();private volatile bool unhookConfirmed;private int stopAttempted;private volatile bool stopConfirmed;private static readonly long Ttl=Stopwatch.Frequency/5;
   internal NarrowWinV(IntPtr window){target=window;}
   private static bool DefaultDesktop(){IntPtr d=OpenInputDesktop(0,false,0x0001);if(d==IntPtr.Zero)return false;try{var n=new StringBuilder(128);uint needed;return GetUserObjectInformation(d,2,n,(uint)n.Capacity*2,out needed)&&String.Equals(n.ToString(),"Default",StringComparison.OrdinalIgnoreCase);}finally{CloseDesktop(d);}}
   private static bool MediumOrLower(uint pid){IntPtr process=OpenProcess(0x1000,false,pid);if(process==IntPtr.Zero)return false;try{IntPtr token;if(!OpenProcessToken(process,0x0008,out token))return false;try{uint needed;GetTokenInformation(token,25,IntPtr.Zero,0,out needed);if(needed==0||needed>4096)return false;IntPtr data=Marshal.AllocHGlobal((int)needed);try{if(!GetTokenInformation(token,25,data,needed,out needed))return false;IntPtr sid=Marshal.ReadIntPtr(data);if(sid==IntPtr.Zero)return false;IntPtr count=GetSidSubAuthorityCount(sid);if(count==IntPtr.Zero)return false;byte n=Marshal.ReadByte(count);if(n==0)return false;IntPtr last=GetSidSubAuthority(sid,(uint)(n-1));if(last==IntPtr.Zero)return false;int level=Marshal.ReadInt32(last);return level>=0x1000&&level<=0x2000;}finally{Marshal.FreeHGlobal(data);}}finally{CloseHandle(token);}}finally{CloseHandle(process);}}
   private static long ProcessCreation(uint pid){if(pid==0)return 0;IntPtr process=OpenProcess(0x101000,false,pid);if(process==IntPtr.Zero)return 0;try{long creation,exit,kernel,user;return WaitForSingleObject(process,0)==258&&GetProcessTimes(process,out creation,out exit,out kernel,out user)&&WaitForSingleObject(process,0)==258?creation:0;}finally{CloseHandle(process);}}
   // Call from the owning UI timer outside the hook. No arbitrary process information is persisted.
   private void Invalidate(Permit p){if(p==null)return;long seen;do{seen=Interlocked.Read(ref invalidatedGeneration);if(seen>=p.Generation)break;}while(Interlocked.CompareExchange(ref invalidatedGeneration,p.Generation,seen)!=seen);Interlocked.CompareExchange(ref permit,null,p);}
   internal void RefreshPermit(){
     Permit old=Volatile.Read(ref permit);
     if(!WorkerActive()){Invalidate(old);throw new InvalidOperationException("Shortcut worker stopped or registration unavailable");}
     if(!enabled||!DefaultDesktop()){Invalidate(old);return;}
     IntPtr w=GetForegroundWindow();if(w==IntPtr.Zero){Invalidate(old);return;}
     uint pid;Native.GetWindowThreadProcessId(w,out pid);
     long creation=ProcessCreation(pid);
     if(!ShortcutForeground.Admit(true,MediumOrLower(pid),w,pid,creation)){Invalidate(old);return;}
     uint again;Native.GetWindowThreadProcessId(w,out again);long now=Stopwatch.GetTimestamp();
     if(!enabled||!ShortcutForeground.Same(w,pid,creation,GetForegroundWindow(),again,ProcessCreation(again))){Invalidate(old);return;}
     // Preserve the generation only for a consecutively validated same foreground within TTL.
     bool same=old!=null&&old.Generation>Interlocked.Read(ref invalidatedGeneration)&&ShortcutForeground.Same(old.Window,old.Pid,old.Creation,w,pid,creation)&&now>=old.Time&&now-old.Time<=Ttl;
     if(!same){Invalidate(old);old=null;}
     long g=same?old.Generation:Interlocked.Increment(ref generation);
     if(g<=0||!enabled)return;
     var next=new Permit(w,pid,creation,now,g);
     Interlocked.CompareExchange(ref permit,next,old);
     if(!enabled||g<=Interlocked.Read(ref invalidatedGeneration))Invalidate(next);
   }
   private long EligibleGeneration(bool exactProcess=true){
     Permit p=Volatile.Read(ref permit);long now=Stopwatch.GetTimestamp();
     if(!enabled||p==null)return 0;
     if(p.Generation<=Interlocked.Read(ref invalidatedGeneration)||now<p.Time||now-p.Time>Ttl){Invalidate(p);return 0;}
     IntPtr w=GetForegroundWindow();if(w!=p.Window){Invalidate(p);return 0;}
     uint pid;Native.GetWindowThreadProcessId(w,out pid);
     if(pid!=p.Pid||(exactProcess&&!ShortcutForeground.Same(p.Window,p.Pid,p.Creation,w,pid,ProcessCreation(pid)))){Invalidate(p);return 0;}
     Permit current=Volatile.Read(ref permit);return enabled&&current!=null&&current.Generation==p.Generation&&p.Generation>Interlocked.Read(ref invalidatedGeneration)?p.Generation:0;
   }
   private bool WorkerActive(){Thread t=thread;return HookStartup.WorkerActive(enabled,workerStopped,t!=null&&t.IsAlive,Interlocked.CompareExchange(ref hook,IntPtr.Zero,IntPtr.Zero)!=IntPtr.Zero);}
   internal HookStartResult Start(){
     if(thread!=null||Volatile.Read(ref stopAttempted)!=0)return HookStartResult.CleanupHeld;
     try{
       if(target==IntPtr.Zero||!DefaultDesktop()||!MediumOrLower((uint)Process.GetCurrentProcess().Id))return HookStartResult.UnavailableClean;
       foreach(int k in new[]{0x5b,0x5c,0x56,0x10,0x11,0x12})if((GetAsyncKeyState(k)&0x8000)!=0)return HookStartResult.UnavailableClean;
     }catch{return HookStartResult.UnavailableClean;} // no native registration was attempted
     try{
       enabled=true;workerStopped=false;unhookConfirmed=false;thread=new Thread(Run);thread.IsBackground=true;thread.Start();
       if(!ready.WaitOne(1000)||!WorkerActive())return HookStartup.Settle(false,Stop);
       RefreshPermit();return HookStartup.Settle(WorkerActive(),Stop);
     }catch{return HookStartup.Settle(false,Stop);}
   }
   private void Run(){
     try{threadId=GetCurrentThreadId();Msg m;PeekMessage(out m,IntPtr.Zero,0,0,0);callback=OnKey;hook=SetWindowsHookEx(WH_KEYBOARD_LL,callback,GetModuleHandle(null),0);if(hook==IntPtr.Zero){unhookConfirmed=true;return;}ready.Set();while(enabled&&GetMessage(out m,IntPtr.Zero,0,0)>0){TranslateMessage(ref m);DispatchMessage(ref m);}}
     catch{enabled=false;}finally{
       // Normal WM_QUIT, error and installation failure all withdraw the live witness immediately.
       enabled=false;workerStopped=true;Interlocked.Exchange(ref permit,null);notices.Clear();
       try{IntPtr owned=Interlocked.CompareExchange(ref hook,IntPtr.Zero,IntPtr.Zero);if(owned!=IntPtr.Zero){unhookConfirmed=UnhookWindowsHookEx(owned);if(unhookConfirmed)Interlocked.Exchange(ref hook,IntPtr.Zero);}else unhookConfirmed=true;}catch{unhookConfirmed=false;}finally{ready.Set();}
     }
   }
   private IntPtr OnKey(int code,IntPtr w,IntPtr l){if(code>=0&&enabled){try{uint msg=(uint)w.ToInt64();if(msg==WM_KEYDOWN||msg==WM_SYSKEYDOWN||msg==WM_KEYUP||msg==WM_SYSKEYUP){KeyInfo k=(KeyInfo)Marshal.PtrToStructure(l,typeof(KeyInfo));bool down=msg==WM_KEYDOWN||msg==WM_SYSKEYDOWN;bool injected=(k.flags&(LLKHF_INJECTED|LLKHF_LOWER_IL_INJECTED))!=0;if(!NarrowChord.ShouldTrack(chord.Tracking(),k.vk))return CallNextHookEx(hook,code,w,l);long g=EligibleGeneration(NarrowChord.RelevantKey(k.vk));if(chord.Step(k.vk,down,injected,g,()=>Notify(g)))return new IntPtr(1);}}catch{chord.Fault();}}return CallNextHookEx(hook,code,w,l);}
   private bool Notify(long g){
     if(g<=0||!DefaultDesktop()||EligibleGeneration()!=g)return false;
     long id=notices.Offer(g,Stopwatch.GetTimestamp(),Ttl);if(id==0)return false;
     if(DefaultDesktop()&&EligibleGeneration()==g&&PostMessage(target,NotifyMessage,new UIntPtr((ulong)id),IntPtr.Zero))return true;
     notices.Cancel(id);return false;
   }
   internal bool AcceptNotice(long id){long g=DefaultDesktop()?EligibleGeneration():0;return notices.Accept(id,g,Stopwatch.GetTimestamp(),Ttl)&&DefaultDesktop()&&EligibleGeneration()==g;}
   internal bool Stop(){
     enabled=false;Interlocked.Exchange(ref permit,null);notices.Clear();
     // One settlement per helper, including startup failure, explicit Stop and Dispose.
     // A later caller observes the original witness; it never repeats native cleanup.
     if(Interlocked.Exchange(ref stopAttempted,1)!=0)return stopConfirmed;
     try{
       Thread t=thread;if(t==null){stopConfirmed=true;return true;}
       if(t==Thread.CurrentThread)return false;
       bool running=t.IsAlive;bool posted=!running||(threadId!=0&&PostThreadMessage(threadId,WM_QUIT,UIntPtr.Zero,IntPtr.Zero));
       bool joined=t.Join(1000);
       stopConfirmed=HookCleanup.Confirmed(running,posted,joined,unhookConfirmed);
       return stopConfirmed;
     }catch{return false;}
   }
   public void Dispose(){Stop();}
 }
}
