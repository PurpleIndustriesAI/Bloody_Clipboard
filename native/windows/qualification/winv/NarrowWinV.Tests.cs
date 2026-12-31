using System;
namespace BloodyClipboard {
 internal static class HookTests {
  public static int Main(){
   int n=0,calls=0;Action<bool> check=ok=>{if(!ok)throw new Exception("fixture "+n);n++;};Func<bool> notify=()=>{calls++;return true;};
   var h=new NarrowChord();
   check(!h.Step(0x41,true,false,true,notify));check(!h.Step(0x41,false,false,true,notify));check(calls==0);
   check(!h.Step(0x5b,true,false,true,notify));check(h.Step(0x56,true,false,true,notify));check(h.Step(0x56,true,false,true,notify)&&calls==1);check(h.Step(0x56,false,false,true,notify));check(!h.Step(0x5b,false,false,true,notify));
   h.Reset();check(!h.Step(0x56,true,false,true,notify));check(!h.Step(0x5b,true,false,true,notify));check(!h.Step(0x56,true,false,true,notify));check(!h.Step(0x56,false,false,true,notify));
   h.Reset();h.Step(0xa2,true,false,true,notify);h.Step(0x5b,true,false,true,notify);check(!h.Step(0x56,true,false,true,notify));check(!h.Step(0x56,false,false,true,notify));
   h.Reset();h.Step(0x5b,true,false,true,notify);h.Step(0x5c,true,false,true,notify);check(!h.Step(0x56,true,false,true,notify));
   h.Reset();h.Step(0x5b,true,false,true,notify);h.Step(0x41,true,false,true,notify);check(!h.Step(0x56,true,false,true,notify));
   h.Reset();h.Step(0x5b,true,false,true,notify);check(!h.Step(0x56,true,true,true,notify));check(!h.Step(0x56,false,false,true,notify));
   h.Reset();h.Step(0x5b,true,false,true,notify);check(!h.Step(0x56,true,false,false,notify));
   h.Reset();h.Step(0x5b,true,false,true,notify);check(!h.Step(0x56,true,false,true,()=>false));check(!h.Step(0x56,false,false,true,notify));
   h.Reset();h.Step(0x5b,true,false,true,notify);check(h.Step(0x56,true,false,true,notify));check(!h.Step(0x56,true,false,false,notify));check(!h.Step(0x56,false,false,true,notify));
   h.Reset();h.Step(0x5b,true,false,true,notify);check(h.Step(0x56,true,false,true,notify));h.Step(0xa2,true,false,true,notify);check(!h.Step(0x56,true,false,true,notify));check(!h.Step(0x56,false,false,true,notify));
   h.Reset();h.Step(0x5c,true,false,true,notify);check(h.Step(0x56,true,false,true,notify));check(!h.Step(0x5c,false,false,true,notify));check(h.Step(0x56,false,false,true,notify));
   // A4 original ineligible Win-down then fresh eligible V-down must not intercept.
   h.Reset();int before=calls;check(!h.Step(0x5b,true,false,false,notify));check(!h.Step(0x56,true,false,true,notify));check(calls==before);
   check(!h.Step(0x56,false,false,true,notify));check(!h.Step(0x56,true,false,true,notify));check(!h.Step(0x5b,false,false,true,notify));check(!h.Step(0x56,false,false,true,notify));
   check(!h.Step(0x5b,true,false,2L,notify));check(h.Step(0x56,true,false,2L,notify));
   h.Reset();h.Step(0x5b,true,false,1L,notify);check(!h.Step(0x56,true,false,2L,notify));check(!h.Step(0x56,false,false,1L,notify));check(!h.Step(0x56,true,false,1L,notify));
   h.Reset();h.Step(0x5b,true,false,3L,notify);check(h.Step(0x56,true,false,3L,notify));check(!h.Step(0x56,true,false,4L,notify));check(!h.Step(0x56,true,false,3L,notify));check(!h.Step(0x56,false,false,3L,notify));
   h.Reset();h.Step(0x5b,true,false,1L,notify);h.Step(0x41,true,true,1L,notify);check(!h.Step(0x56,true,false,1L,notify));
   h.Reset();h.Step(0x5b,true,false,1L,notify);h.Fault();check(!h.Step(0x56,true,false,1L,notify));h.Step(0x5b,false,false,1L,notify);h.Step(0x56,false,false,1L,notify);h.Step(0x5b,true,false,1L,notify);check(!h.Step(0x56,true,false,1L,notify));
   // A5: exact observed injected Ctrl red, all finite relevant injected keys and releases.
   foreach(uint key in new uint[]{0xa2,0xa3,0xa4,0xa5,0xa0,0xa1,0x10,0x11,0x12,0x5b,0x5c,0x56}){
     h.Reset();before=calls;
     check(!h.Step(key,true,true,1L,notify));
     check(!h.Step(0x5b,true,false,1L,notify));
     check(!h.Step(0x56,true,false,1L,notify));check(calls==before);
     check(!h.Step(0x56,false,false,1L,notify));check(!h.Step(0x5b,false,false,1L,notify));
     // Physical or unrelated injected release cannot clear the injected fence.
     check(!h.Step(key,false,false,1L,notify));check(!h.Step(0xa6,false,true,1L,notify));
     check(!h.Step(0x5b,true,false,1L,notify));check(!h.Step(0x56,true,false,1L,notify));
     check(!h.Step(key,false,true,1L,notify));check(!h.Step(0x56,true,false,1L,notify));
     check(!h.Step(0x56,false,false,1L,notify));check(!h.Step(0x5b,false,false,1L,notify));
     check(calls==before);check(!h.Step(0x5b,true,false,1L,notify));check(h.Step(0x56,true,false,1L,notify));check(calls==before+1);
   }
   h.Reset();before=calls;h.Step(0x11,true,true,1L,notify);h.Step(0xa2,false,true,1L,notify);
   h.Step(0x5b,true,false,1L,notify);check(!h.Step(0x56,true,false,1L,notify));check(calls==before);
   h.Reset();h.Step(0xa2,true,true,1L,notify);h.Step(0xa4,true,true,1L,notify);h.Step(0xa2,false,true,1L,notify);
   h.Step(0x5b,true,false,1L,notify);check(!h.Step(0x56,true,false,1L,notify));
   h.Reset();h.Step(0xa2,true,true,1L,notify);h.Step(0xa2,false,true,1L,notify);
   h.Step(0x5b,true,false,1L,notify);check(h.Step(0x56,true,false,1L,notify));
   var f=new NoticeFence();long id=f.Offer(1,100,20);check(id>0);check(!f.Accept(id,2,101,20));check(!f.Accept(id,1,102,20));
   long newer=f.Offer(2,103,20);check(newer>id);check(!f.Accept(id,2,104,20));check(f.Accept(newer,2,104,20));check(!f.Accept(newer,2,105,20));
   id=f.Offer(3,200,20);check(!f.Accept(id,3,221,20));id=f.Offer(3,300,20);check(!f.Accept(id,3,299,20));id=f.Offer(4,400,20);f.Cancel(id);check(!f.Accept(id,4,401,20));
   id=f.Offer(4,500,20);newer=f.Offer(5,501,20);check(newer>id);check(!f.Accept(id,5,502,20));check(f.Accept(newer,5,502,20));
   var another=new NoticeFence();id=f.Offer(9,600,20);newer=another.Offer(9,600,20);check(newer>id);check(!another.Accept(id,9,601,20));check(another.Accept(newer,9,601,20));
   check(HookCleanup.Confirmed(false,false,true,true));check(HookCleanup.Confirmed(true,true,true,true));check(!HookCleanup.Confirmed(true,false,true,true));check(!HookCleanup.Confirmed(true,true,false,true));check(!HookCleanup.Confirmed(true,true,true,false));
   Console.WriteLine("PASS "+n+" narrow chord synthetic controls. No keyboard hook installed.");return 0;
  }
 }
}
