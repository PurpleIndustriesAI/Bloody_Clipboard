using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
namespace BloodyClipboard {
 internal static class CaptureSourceTests {
  private static int n;private static void Check(bool ok){if(!ok)throw new Exception("Integration assertion "+n);n++;}
  private sealed class FakeSession:ICaptureSession {
    private readonly CaptureGrant grant;internal bool Disposed,RescanCalled,Hidden,ThrowDispose,ThrowPump;internal int DisposeCalls;internal Action OnFind,OnValidate;internal bool InvalidPoint,IgnoreFilter;internal FileMeta Meta;internal CaptureReference Alternate;
    internal FakeSession(CaptureGrant g){grant=g;Meta=new FileMeta("fixture.png","id",4,DateTime.UtcNow.AddSeconds(-4),DateTime.UtcNow.AddSeconds(-4));}
    public string Status{get{return Disposed?"Stopped":"Fictional";}}public int Pump(DateTime now){if(ThrowPump)throw new IOException("fictional");return 0;}public bool Rescan(bool approved){RescanCalled=approved;return approved;}
    public CaptureReference[] Find(CaptureProvider? p,string game,DateTime since){if(OnFind!=null)OnFind();if(Disposed||Hidden||!IgnoreFilter&&(p.HasValue&&p.Value!=grant.Provider||!String.IsNullOrEmpty(game)&&game!=grant.Game||Meta.Modified<since))return new CaptureReference[0];return new[]{Alternate??new CaptureReference(grant,Meta,DateTime.UtcNow,false)};}
    public bool ValidateCurrent(CaptureReference r){if(OnValidate!=null)OnValidate();return !Disposed&&!Hidden&&!InvalidPoint&&r.Identity==Meta.Key&&r.Name==Meta.Name&&r.OriginalBytes==Meta.Bytes&&r.FileModified==Meta.Modified;}
    public void Dispose(){DisposeCalls++;if(ThrowDispose)throw new IOException("fictional cleanup");Disposed=true;}
  }
  public static int Main(string[] args){if(args.Length!=1||!Directory.Exists(args[0])||Directory.EnumerateFileSystemEntries(args[0]).Any())return 2;string root=args[0];int creations=0;var fakes=new List<FakeSession>();DateTime since=DateTime.UtcNow.AddMinutes(-1);
    using(var sources=new CaptureSources(g=>{creations++;var f=new FakeSession(g);fakes.Add(f);return f;})){
      Check(sources.Sources().Length==0&&creations==0);Check(!sources.Start(CaptureProvider.Steam,root,"All games",true)&&creations==0);Check(!sources.Start(CaptureProvider.Steam,root,"Fictional Game",false)&&creations==0);
      Check(sources.Start(CaptureProvider.Steam,root,"Fictional Game",true)&&creations==1);Check(!sources.Start(CaptureProvider.Medal,root,"Other",true));Check(!sources.Start(CaptureProvider.Steam,Path.Combine(root,"nested"),"Other",true));Check(!sources.Start(CaptureProvider.Steam,Path.GetDirectoryName(root),"Other",true));Check(sources.Sources().Length==1&&creations==1);
      var row=sources.Find("All","","",since).Single();Check(row.Reference.Game=="Fictional Game");Check(sources.Find("Text","","",since).Length==0);Check(sources.Find("Medal","","",since).Length==0);Check(sources.Find("Steam","Other","",since).Length==0);Check(sources.Find("Steam","Fictional Game","fixture",since).Length==1);Check(sources.Find("Steam","","missing",since).Length==0);Check(sources.Find("Steam","","",DateTime.UtcNow.AddSeconds(1)).Length==0);
      Check(sources.ResolveCurrentPath(row)==Path.Combine(root,"fixture.png"));fakes[0].Hidden=true;Check(sources.ResolveCurrentPath(row)==null);fakes[0].Hidden=false;
      int id=sources.Sources()[0].Id;Check(!sources.Rescan(id,false)&&!fakes[0].RescanCalled);Check(sources.Rescan(id,true)&&fakes[0].RescanCalled);Check(!sources.Stop(id,false)&&!fakes[0].Disposed);Check(sources.Stop(id,true)&&fakes[0].Disposed);Check(sources.Find("All","","",since).Length==0&&sources.ResolveCurrentPath(row)==null);
      Check(sources.Start(CaptureProvider.Steam,root,"New Game",true));Check(sources.Sources()[0].Id!=id);Check(sources.ResolveCurrentPath(row)==null);var other=new CaptureGrant(CaptureProvider.Medal,root,"Other",99,true);fakes[1].Alternate=new CaptureReference(other,fakes[1].Meta,DateTime.UtcNow,false);Check(sources.Find("All","","",since).Length==0);
    }
    FakeSession broken=null;int made=0;
    using(var sources=new CaptureSources(g=>{made++;broken=new FakeSession(g);return broken;})){
      Check(sources.Start(CaptureProvider.Steam,root,"Fixture",true));var row=sources.Find("All","","",since).Single();int id=sources.Sources()[0].Id;broken.ThrowDispose=true;Check(!sources.Stop(id,true));Check(sources.Sources().Length==1&&sources.Sources()[0].Id==id&&sources.Sources()[0].Lifecycle==CaptureLifecycle.Quarantined);Check(sources.Find("All","","",since).Length==0&&sources.ResolveCurrentPath(row)==null);Check(!sources.Start(CaptureProvider.Steam,root,"Fixture",true)&&made==1);Check(!sources.Start(CaptureProvider.Medal,Path.Combine(root,"nested"),"Other",true)&&made==1);Check(!sources.Start(CaptureProvider.Medal,Path.GetDirectoryName(root),"Other",true)&&made==1);Check(!sources.Stop(id,true)&&broken.DisposeCalls==1);Check(!sources.Rescan(id,true)&&!broken.RescanCalled);
    }Check(broken.DisposeCalls==1);
    using(var sources=new CaptureSources(g=>{broken=new FakeSession(g);return broken;})){Check(sources.Start(CaptureProvider.Steam,root,"Fixture",true));broken.ThrowPump=broken.ThrowDispose=true;sources.Pump(DateTime.UtcNow);Check(sources.Sources().Single().Lifecycle==CaptureLifecycle.Quarantined);Check(!sources.Start(CaptureProvider.Steam,root,"New",true));Check(sources.Find("All","","",since).Length==0);}
    made=0;using(var sources=new CaptureSources(g=>{made++;throw new IOException("fictional factory");})){Check(!sources.Start(CaptureProvider.Steam,root,"Fixture",true));Check(sources.Sources().Single().Lifecycle==CaptureLifecycle.Quarantined);Check(!sources.Start(CaptureProvider.Steam,root,"Again",true)&&made==1);}
    CaptureSources reentrant=null;bool reentry=false;using(reentrant=new CaptureSources(g=>{reentry=reentrant.Start(CaptureProvider.Steam,root,"Reentrant",true);return new FakeSession(g);})){Check(reentrant.Start(CaptureProvider.Steam,root,"Outer",true));Check(!reentry&&reentrant.Sources().Length==1);}
    CaptureSources closing=null;FakeSession returned=null;using(closing=new CaptureSources(g=>{closing.Dispose();returned=new FakeSession(g);return returned;})){Check(!closing.Start(CaptureProvider.Steam,root,"Closing",true));Check(returned.DisposeCalls==1&&closing.Sources().Length==0);}
    CaptureSources reader=null;using(reader=new CaptureSources(g=>{broken=new FakeSession(g);return broken;})){Check(reader.Start(CaptureProvider.Steam,root,"Reader",true));int id=reader.Sources()[0].Id;broken.ThrowDispose=true;broken.OnFind=()=>reader.Stop(id,true);Check(reader.Find("All","","",since).Length==0);Check(reader.Sources().Single().Lifecycle==CaptureLifecycle.Quarantined);}
    // Shared provider search and explicit point-of-use checks, no live media.
    var parity=new List<FakeSession>();using(var sources=new CaptureSources(g=>{var f=new FakeSession(g);parity.Add(f);return f;})){
      var a=Path.Combine(root,"Steam");var b=Path.Combine(root,"Medal");
      Check(sources.Start(CaptureProvider.Steam,a,"Alpha",true));Check(sources.Start(CaptureProvider.Medal,b,"Beta",true));
      Check(sources.Find("All","","",since).Length==2);Check(sources.Find("Steam","","",since).Length==1);Check(sources.Find("Medal","","",since).Length==1);
      parity[0].IgnoreFilter=parity[1].IgnoreFilter=true;Check(sources.Find("Medal","","",since).Single().Reference.Provider==CaptureProvider.Medal);Check(sources.Find("All","Beta","",since).Single().Reference.Game=="Beta");Check(sources.Find("All","","",DateTime.UtcNow.AddDays(1)).Length==0);
      var m=sources.Find("Medal","Beta","fixture",since).Single();Check(sources.ResolveCurrentPath(m)==Path.Combine(b,"fixture.png"));parity[1].InvalidPoint=true;Check(sources.ResolveCurrentPath(m)==null);parity[1].InvalidPoint=false;
      parity[1].OnValidate=()=>sources.Stop(m.SourceId,true);Check(sources.ResolveCurrentPath(m)==null);
    }
    Check(CaptureDiscovery.MedalHints(@"G:\").SequenceEqual(new[]{@"G:\Medal",@"G:\MedalTV"}));Check(CaptureDiscovery.MedalHints(@"C:\other").Length==0);Check(CaptureDiscovery.MedalHints(@"\\server\share").Length==0);
    Check(CaptureDiscovery.Suggestions(CaptureProvider.Medal,@"G:\",false,false).Length==0);
    var custom=CaptureDiscovery.Suggestions(CaptureProvider.Medal,@"Z:\Custom Capture",true,true);
    Check(custom.Length==3&&custom[0].Evidence==LocationEvidence.OwnerReportedProviderSetting&&custom[1].Evidence==LocationEvidence.KnownHint&&custom[2].Path==@"Z:\Custom Capture\Screenshots");
    Check(CaptureDiscovery.Suggestions(CaptureProvider.Steam,@"F:\Custom Export",true,true).Single().Path==@"F:\Custom Export");
    Check(CaptureDiscovery.Suggestions(CaptureProvider.Steam,@"F:\",true,false).Length==0);
    Check(CaptureDiscovery.Suggestions(CaptureProvider.Medal,@"G:\x\..\other",true,true).Length==0);
    Check(CaptureDiscovery.Suggestions(CaptureProvider.Medal,@"G:\",true,false).All(x=>x.Evidence==LocationEvidence.KnownHint));
    Check(CaptureDiscovery.Suggestions(CaptureProvider.Medal,@"R:\Picked Leaf",true,false).Single().Evidence==LocationEvidence.OwnerSelected);
    // Actual source controller mounted against its native watcher in this deliberately empty fixture only.
    using(var sources=new CaptureSources()){Check(sources.Sources().Length==0);Check(sources.Start(CaptureProvider.Steam,root,"Fixture",true));string file=Path.Combine(root,"fictional.png");File.WriteAllBytes(file,new byte[]{1,2,3,4});CaptureDisplayRow found=null;for(int i=0;i<50;i++){Thread.Sleep(100);sources.Pump(DateTime.UtcNow);found=sources.Find("Steam","Fixture","fictional",since).FirstOrDefault();if(found!=null)break;}Check(found!=null&&found.Reference.OriginalBytes==4);Check(sources.ResolveCurrentPath(found)==file);int id=sources.Sources()[0].Id;Check(sources.Stop(id,true));Check(sources.ResolveCurrentPath(found)==null&&File.Exists(file));File.Delete(file);}
    // Same native product controller path for Medal, with fictional four-byte video reference only.
    using(var sources=new CaptureSources()){Check(sources.Start(CaptureProvider.Medal,root,"Fixture",true));string file=Path.Combine(root,"fictional.mp4");File.WriteAllBytes(file,new byte[]{1,2,3,4});CaptureDisplayRow found=null;for(int i=0;i<50;i++){Thread.Sleep(100);sources.Pump(DateTime.UtcNow);found=sources.Find("Medal","Fixture","fictional",since).FirstOrDefault();if(found!=null)break;}Check(found!=null&&found.Reference.OriginalBytes==4&&found.Reference.Kind=="Video reference");Check(sources.ResolveCurrentPath(found)==file);File.Delete(file);Check(sources.ResolveCurrentPath(found)==null);Check(sources.Stop(found.SourceId,true));}
    Console.WriteLine("PASS "+n+" source-controller and actual disposable watcher controls; no user folder or app launch");return 0;
  }
 }
}
