using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
namespace BloodyClipboard {
 // Astra original native metadata-only adapter. No image/video read or file content copy.
 internal enum CaptureProvider { Steam, Medal }
 internal enum ProbeState { Ready, Missing, Held, RootHeld }
 internal sealed class CaptureGrant {
   internal readonly CaptureProvider Provider; internal readonly string Root,Game;internal readonly int Revision;
   internal CaptureGrant(CaptureProvider provider,string root,string game,int revision,bool ownerOptIn){
     if(!ownerOptIn||!Enum.IsDefined(typeof(CaptureProvider),provider)||revision<=0||String.IsNullOrWhiteSpace(game)||game.Length>100||game.Any(Char.IsControl))throw new ArgumentException("Invalid grant");
     Root=CapturePaths.Root(root);Provider=provider;Game=game;Revision=revision;
   }
 }
 internal static class CapturePaths {
   internal static string Root(string raw){
     if(String.IsNullOrWhiteSpace(raw)||raw.Length>240||raw.IndexOf('/')>=0||raw.StartsWith(@"\\",StringComparison.Ordinal)||raw.Length<4||raw[1]!=':'||raw[2]!='\\'||!Char.IsLetter(raw[0]))throw new ArgumentException("Unsupported root");
     string[] segments=raw.Substring(3).Split('\\');if(segments.Any(x=>!Segment(x)))throw new ArgumentException("Invalid root segment");
     string full=Path.GetFullPath(raw);if(!String.Equals(full,raw,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Noncanonical root");
     return full;
   }
   internal static bool Segment(string s){if(String.IsNullOrEmpty(s)||s=="."||s==".."||s.Length>180||s.EndsWith(".")||s.EndsWith(" ")||s.IndexOfAny(new[]{'\\','/',':','*','?','"','<','>','|'})>=0||s.Any(Char.IsControl))return false;string first=s.Split('.')[0].ToUpperInvariant();return !new[]{"CON","PRN","AUX","NUL","COM1","COM2","COM3","COM4","COM5","COM6","COM7","COM8","COM9","LPT1","LPT2","LPT3","LPT4","LPT5","LPT6","LPT7","LPT8","LPT9"}.Contains(first);}
   internal static bool Media(CaptureProvider p,string name){if(!Enum.IsDefined(typeof(CaptureProvider),p)||!Segment(name))return false;string ext=Path.GetExtension(name).ToLowerInvariant();return new[]{".png",".jpg",".jpeg",".mp4",".webm"}.Contains(ext)||(p==CaptureProvider.Medal&&new[]{".mov",".mkv"}.Contains(ext));}
   internal static string Kind(string name){string ext=Path.GetExtension(name).ToLowerInvariant();return new[]{".jpg",".jpeg",".png"}.Contains(ext)?"Screenshot":"Video reference";}
 }
 internal sealed class FileMeta {
   internal readonly string Name,Identity;internal readonly long Bytes;internal readonly DateTime Modified,Created;
   internal FileMeta(string name,string identity,long bytes,DateTime modified,DateTime created){Name=name;Identity=identity;Bytes=bytes;Modified=modified;Created=created;}
   internal bool Same(FileMeta b){return b!=null&&Identity==b.Identity&&String.Equals(Name,b.Name,StringComparison.OrdinalIgnoreCase)&&Bytes==b.Bytes&&Modified==b.Modified&&Created==b.Created;}
   internal string Key{get{return Identity+":"+Created.Ticks;}}
 }
 internal sealed class CaptureReference {
   internal readonly CaptureProvider Provider;internal readonly string Game,Name,Kind,Identity;internal readonly int Revision;internal readonly long OriginalBytes;internal readonly DateTime FileModified,Observed;internal readonly bool Missing,Held;
   internal CaptureReference(CaptureGrant grant,FileMeta m,DateTime now,bool missing){Provider=grant.Provider;Game=grant.Game;Name=m.Name;Kind=CapturePaths.Kind(m.Name);Identity=m.Key;Revision=grant.Revision;OriginalBytes=m.Bytes;FileModified=m.Modified;Observed=now;Missing=missing;Held=false;}
   internal CaptureReference(CaptureReference prior,bool missing,bool held,DateTime now){Provider=prior.Provider;Game=prior.Game;Name=prior.Name;Kind=prior.Kind;Identity=prior.Identity;Revision=prior.Revision;OriginalBytes=prior.OriginalBytes;FileModified=prior.FileModified;Observed=now;Missing=missing;Held=held;}
 }
 internal interface IMetaReader:IDisposable { bool CurrentRoot(); ProbeState Probe(string name,out FileMeta m); IEnumerable<string> Enumerate(); }
 internal sealed class WindowsMetaReader:IMetaReader {
   [StructLayout(LayoutKind.Sequential)]private struct FileInfoNative{internal uint Attr,CreateLow,CreateHigh,AccessLow,AccessHigh,WriteLow,WriteHigh,Volume,SizeHigh,SizeLow,Links,IndexHigh,IndexLow;}
   [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]private static extern SafeFileHandle CreateFile(string name,uint access,uint share,IntPtr security,uint disposition,uint flags,IntPtr template);
   [DllImport("kernel32.dll",SetLastError=true)]private static extern bool GetFileInformationByHandle(SafeFileHandle h,out FileInfoNative info);
   [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]private static extern uint GetFinalPathNameByHandle(SafeFileHandle file,StringBuilder path,uint size,uint flags);
   private readonly string root,rootId;private bool disposed;
   private const uint FILE_READ_ATTRIBUTES=0x80, SHARE_ALL=7,OPEN_EXISTING=3,OPEN_REPARSE_POINT=0x00200000,BACKUP_SEMANTICS=0x02000000,REPARSE=0x400,DIRECTORY=0x10;
   internal WindowsMetaReader(CaptureGrant g){root=g.Root;if(!ReadRoot(out rootId))throw new ArgumentException("Root metadata unavailable");}
   private static string Id(FileInfoNative info){return info.Volume.ToString("X8")+":"+info.IndexHigh.ToString("X8")+info.IndexLow.ToString("X8");}
   private static bool ExactPath(SafeFileHandle h,string expected){var b=new StringBuilder(1024);uint count=GetFinalPathNameByHandle(h,b,(uint)b.Capacity,0);return count>0&&count<(uint)b.Capacity&&String.Equals(b.ToString(),@"\\?\"+expected,StringComparison.OrdinalIgnoreCase);}
   private static long Long(uint high,uint low){return ((long)high<<32)|low;}
   private bool ReadRoot(out string id){id=null;if(disposed)return false;using(var h=CreateFile(root,FILE_READ_ATTRIBUTES,SHARE_ALL,IntPtr.Zero,OPEN_EXISTING,OPEN_REPARSE_POINT|BACKUP_SEMANTICS,IntPtr.Zero)){FileInfoNative i;if(h.IsInvalid||!GetFileInformationByHandle(h,out i)||(i.Attr&(REPARSE|DIRECTORY))!=DIRECTORY||!ExactPath(h,root)||(i.IndexHigh==0&&i.IndexLow==0))return false;id=Id(i)+":"+Long(i.CreateHigh,i.CreateLow);return true;}}
   public bool CurrentRoot(){string id;return ReadRoot(out id)&&id==rootId;}
   public ProbeState Probe(string name,out FileMeta m){m=null;if(!CapturePaths.Segment(name))return ProbeState.Held;if(!CurrentRoot())return ProbeState.RootHeld;string path=Path.Combine(root,name);
     using(var h=CreateFile(path,FILE_READ_ATTRIBUTES,SHARE_ALL,IntPtr.Zero,OPEN_EXISTING,OPEN_REPARSE_POINT,IntPtr.Zero)){
       if(h.IsInvalid){int e=Marshal.GetLastWin32Error();if(!CurrentRoot())return ProbeState.RootHeld;return (e==2||e==3)?ProbeState.Missing:ProbeState.Held;}
       FileInfoNative i;if(!GetFileInformationByHandle(h,out i)||(i.Attr&(REPARSE|DIRECTORY))!=0||i.Links!=1||!ExactPath(h,path)||(i.IndexHigh==0&&i.IndexLow==0))return ProbeState.Held;if(!CurrentRoot())return ProbeState.RootHeld;
       try{long bytes=Long(i.SizeHigh,i.SizeLow);if(bytes<=0)return ProbeState.Held;m=new FileMeta(name,Id(i),bytes,DateTime.FromFileTimeUtc(Long(i.WriteHigh,i.WriteLow)),DateTime.FromFileTimeUtc(Long(i.CreateHigh,i.CreateLow)));return ProbeState.Ready;}catch{return ProbeState.Held;}
     }
   }
   public IEnumerable<string> Enumerate(){if(!CurrentRoot())throw new IOException("Root changed");foreach(var p in Directory.EnumerateFiles(root,"*",SearchOption.TopDirectoryOnly))yield return Path.GetFileName(p);}
   public void Dispose(){disposed=true;}
 }
 internal sealed class CaptureIndex:IDisposable {
   internal const int MaxQueue=256,MaxScan=512,MaxRows=1000;
   private readonly CaptureGrant grant;private readonly IMetaReader reader;private readonly object gate=new object();private readonly HashSet<string> queued=new HashSet<string>(StringComparer.OrdinalIgnoreCase);private readonly Dictionary<string,long> versions=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
   private readonly Dictionary<string,Pending> pending=new Dictionary<string,Pending>(StringComparer.OrdinalIgnoreCase);private readonly Dictionary<string,CaptureReference> rows=new Dictionary<string,CaptureReference>(StringComparer.Ordinal);
   private bool overflow,disposed,rescanPending,rescanFailed;private readonly HashSet<string> rescanNames=new HashSet<string>(StringComparer.OrdinalIgnoreCase);private DateTime high;private long eventRevision,monotonicHigh;
   internal string Status{get;private set;}
   private sealed class Pending{internal readonly FileMeta Meta;internal readonly long Seen,Version;internal readonly bool Eligible;internal Pending(FileMeta m,long t,bool eligible,long version){Meta=m;Seen=t;Eligible=eligible;Version=version;}}
   internal CaptureIndex(CaptureGrant g,IMetaReader r){grant=g;reader=r;Status="Waiting for selected folder changes";}
   internal void Notify(string name){if(!CapturePaths.Media(grant.Provider,name))return;lock(gate){if(disposed)return;eventRevision++;if(overflow)return;if(queued.Count>=MaxQueue&&!queued.Contains(name)){queued.Clear();overflow=true;return;}queued.Add(name);versions[name]=eventRevision;if(rescanPending){if(rescanNames.Count>=MaxQueue&&!rescanNames.Contains(name)){queued.Clear();overflow=true;return;}rescanNames.Add(name);}}}
   internal void Overflow(){lock(gate){if(!disposed){eventRevision++;queued.Clear();overflow=true;}}}
   private void RootHeld(){lock(gate){if(disposed)return;eventRevision++;queued.Clear();overflow=true;}Status="Root changed or unavailable; authorize rescan";}
   internal bool Rescan(bool ownerApproved){if(!ownerApproved||disposed)return false;if(!reader.CurrentRoot()){RootHeld();return false;}long before;lock(gate){before=eventRevision;}var candidates=new List<string>();try{int count=0;foreach(string name in reader.Enumerate()){if(++count>MaxScan){Status="Rescan limit; narrow selected folder";return false;}if(CapturePaths.Media(grant.Provider,name))candidates.Add(name);}if(!reader.CurrentRoot()){RootHeld();return false;}if(candidates.Count>MaxQueue){Status="Rescan held";return false;}}catch{Overflow();Status="Rescan unavailable; authorize rescan";return false;}
     lock(gate){if(disposed||before!=eventRevision){Status="Rescan changed during admission";return false;}var combined=candidates.Concat(queued).Concat(rows.Values.Where(x=>!x.Missing).Select(x=>x.Name)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();if(combined.Length>MaxQueue){Status="Rescan pending limit";return false;}queued.Clear();pending.Clear();rescanNames.Clear();versions.Clear();foreach(string n in combined){queued.Add(n);rescanNames.Add(n);versions[n]=eventRevision;}overflow=false;rescanPending=rescanNames.Count!=0;rescanFailed=false;}
     Status=rescanPending?"Approved rescan pending validation":"Approved empty rescan complete";return true;
   }
   private void HoldName(string name,DateTime now){foreach(var old in rows.Values.Where(x=>!x.Missing&&!x.Held&&String.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase)).ToArray())rows[old.Identity]=new CaptureReference(old,false,true,now);}
   private void RescanDone(string name,long version,bool verified){lock(gate){long current;if(!versions.TryGetValue(name,out current)||current!=version||queued.Contains(name)||pending.ContainsKey(name))return;if(rescanPending&&rescanNames.Contains(name)){if(!verified){rescanFailed=true;return;}rescanNames.Remove(name);}versions.Remove(name);if(rescanPending&&rescanNames.Count==0&&queued.Count==0&&pending.Count==0&&!rescanFailed&&!overflow){rescanPending=false;Status="Approved bounded rescan validated";}}}
   internal int Pump(DateTime now,long monotonicMs){if(disposed)return 0;if(now.Kind!=DateTimeKind.Utc||now<high||monotonicMs<0||monotonicMs<monotonicHigh){Status="Clock held";return 0;}high=now;monotonicHigh=monotonicMs;if(!reader.CurrentRoot()){RootHeld();return 0;}
     string[] names;lock(gate){if(overflow){Status="Watcher coverage incomplete; authorize rescan";return 0;}names=queued.Concat(pending.Keys).Distinct(StringComparer.OrdinalIgnoreCase).Take(MaxQueue).ToArray();foreach(string n in names)queued.Remove(n);}
     int changed=0;foreach(string name in names){long version;lock(gate){if(overflow){Status="Watcher coverage incomplete; authorize rescan";return changed;}if(!versions.TryGetValue(name,out version))continue;}FileMeta m;ProbeState state=reader.Probe(name,out m);if(state==ProbeState.RootHeld||!reader.CurrentRoot()){RootHeld();return changed;}lock(gate){if(overflow){Status="Watcher coverage incomplete; authorize rescan";return changed;}long current;if(!versions.TryGetValue(name,out current)||current!=version||queued.Contains(name)){pending.Remove(name);continue;}if(state==ProbeState.Held){pending.Remove(name);HoldName(name,now);RescanDone(name,version,false);Status="Reference held; exact metadata unavailable";continue;}if(state==ProbeState.Missing){pending.Remove(name);foreach(var old in rows.Values.Where(x=>!x.Missing&&String.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase)).ToArray()){rows[old.Identity]=new CaptureReference(old,true,false,now);changed++;}RescanDone(name,version,true);continue;}
       if(m==null||m.Bytes<=0){pending.Remove(name);HoldName(name,now);RescanDone(name,version,false);continue;}bool eligible=m.Modified<=now&&m.Created<=now;if(!eligible&&(m.Modified-now>TimeSpan.FromSeconds(3)||m.Created-now>TimeSpan.FromSeconds(3))){pending.Remove(name);HoldName(name,now);RescanDone(name,version,false);continue;}Pending first;if(!pending.TryGetValue(name,out first)||!first.Meta.Same(m)||!first.Eligible||!eligible||first.Version!=version){if(rows.Values.Any(x=>!x.Missing&&String.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase)&&(x.Identity!=m.Key||x.OriginalBytes!=m.Bytes||x.FileModified!=m.Modified)))HoldName(name,now);if(pending.Count<MaxQueue||pending.ContainsKey(name))pending[name]=new Pending(m,monotonicMs,eligible,version);else{Overflow();Status="Pending limit; authorize rescan";return changed;}continue;}
       if(monotonicMs-first.Seen<250)continue;pending.Remove(name);if(rows.Count>=MaxRows&&!rows.ContainsKey(m.Key)){Status="Reference capacity reached";RescanDone(name,version,false);continue;}
       foreach(var old in rows.Values.Where(x=>!x.Missing&&x.Identity!=m.Key&&String.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase)).ToArray()){rows[old.Identity]=new CaptureReference(old,true,false,now);changed++;}
       CaptureReference prior;if(rows.TryGetValue(m.Key,out prior)&&!prior.Missing&&!prior.Held&&String.Equals(prior.Name,m.Name,StringComparison.OrdinalIgnoreCase)&&prior.OriginalBytes==m.Bytes&&prior.FileModified==m.Modified){RescanDone(name,version,true);continue;}
       rows[m.Key]=new CaptureReference(grant,m,now,false);changed++;RescanDone(name,version,true);
     }}
     if(changed>0&&!rescanPending)Status="Local metadata observed; provider completion unverified";return changed;
   }
   internal CaptureReference[] Find(CaptureProvider? provider,string game,DateTime since,bool includeMissing){if(disposed||since.Kind!=DateTimeKind.Utc)return new CaptureReference[0];lock(gate){if(overflow){Status="Watcher coverage incomplete; authorize rescan";return new CaptureReference[0];}}if(!reader.CurrentRoot()){RootHeld();return new CaptureReference[0];}lock(gate){if(overflow||rescanPending){Status=overflow?"Watcher coverage incomplete; authorize rescan":rescanFailed?"Rescan held; exact metadata unavailable":"Rescan pending validation";return new CaptureReference[0];}return rows.Values.Where(x=>!x.Held&&!queued.Contains(x.Name)&&!pending.ContainsKey(x.Name)&&(!provider.HasValue||x.Provider==provider.Value)&&(String.IsNullOrEmpty(game)||String.Equals(x.Game,game,StringComparison.OrdinalIgnoreCase))&&x.FileModified>=since&&(includeMissing||!x.Missing)).OrderByDescending(x=>x.FileModified).ThenBy(x=>x.Identity,StringComparer.Ordinal).ToArray();}}
   // Exact point-in-time metadata read for explicit path use; never opens or reads media payload.
   private bool Listed(CaptureReference r){CaptureReference current;return !disposed&&!overflow&&!rescanPending&&!r.Missing&&!r.Held&&r.Revision==grant.Revision&&r.Provider==grant.Provider&&r.Game==grant.Game&&!queued.Contains(r.Name)&&!pending.ContainsKey(r.Name)&&rows.TryGetValue(r.Identity,out current)&&!current.Missing&&!current.Held&&current.Name==r.Name&&current.OriginalBytes==r.OriginalBytes&&current.FileModified==r.FileModified;}
   internal bool ValidateCurrent(CaptureReference r){
     if(r==null||!CapturePaths.Media(grant.Provider,r.Name))return false;long before;
     lock(gate){if(!Listed(r))return false;before=eventRevision;}
     FileMeta m;ProbeState state;try{if(!reader.CurrentRoot()){RootHeld();return false;}state=reader.Probe(r.Name,out m);if(state==ProbeState.RootHeld||!reader.CurrentRoot()){RootHeld();return false;}}catch{Overflow();return false;}
     lock(gate){if(before!=eventRevision||!Listed(r))return false;
       if(state!=ProbeState.Ready||m==null||m.Key!=r.Identity||m.Name!=r.Name||m.Bytes!=r.OriginalBytes||m.Modified!=r.FileModified){Notify(r.Name);return false;}
       return true;}
   }
   public void Dispose(){lock(gate){disposed=true;queued.Clear();versions.Clear();rescanNames.Clear();}pending.Clear();rows.Clear();reader.Dispose();}
 }
 internal sealed class NativeCaptureWatcher:IDisposable {
   private readonly FileSystemWatcher watcher;internal readonly CaptureIndex Index;
   internal NativeCaptureWatcher(CaptureGrant grant){var r=new WindowsMetaReader(grant);Index=new CaptureIndex(grant,r);try{watcher=new FileSystemWatcher(grant.Root){IncludeSubdirectories=false,InternalBufferSize=8192,NotifyFilter=NotifyFilters.FileName|NotifyFilters.LastWrite|NotifyFilters.Size};watcher.Created+=(s,e)=>Index.Notify(e.Name);watcher.Changed+=(s,e)=>Index.Notify(e.Name);watcher.Deleted+=(s,e)=>Index.Notify(e.Name);watcher.Renamed+=(s,e)=>{Index.Notify(e.OldName);Index.Notify(e.Name);};watcher.Error+=(s,e)=>Index.Overflow();watcher.EnableRaisingEvents=true;}catch{Index.Dispose();throw;}}
   public void Dispose(){watcher.EnableRaisingEvents=false;watcher.Dispose();Index.Dispose();}
 }
}
