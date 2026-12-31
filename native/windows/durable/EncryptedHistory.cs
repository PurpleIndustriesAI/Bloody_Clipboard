using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
namespace BloodyClipboard {
 // Astra original native DPAPI adapter; exact served model unknown. No automatic persistence.
 internal enum DurableKind:byte { Text=1,Image=2,FileReferences=3 }
 internal enum DurableSource:byte { WindowsNotepad=1,WindowsPaint=2,WindowsExplorer=3 }
 internal sealed class DurableGrant {
   internal readonly int Revision,MaxEntries,MaxImages,MaxBytes,Days;
   internal DurableGrant(bool ownerOptIn,int revision,int entries,int images,int bytes,int days){
     if(!ownerOptIn||revision<=0||entries<1||entries>1000||images<0||images>entries||bytes<1024||bytes>64*1024*1024||days<1||days>30)throw new ArgumentException("Invalid durable grant");
     Revision=revision;MaxEntries=entries;MaxImages=images;MaxBytes=bytes;Days=days;
   }
 }
 internal sealed class DurableRecord {
   private readonly byte[] data;internal readonly DurableKind Kind;internal readonly DurableSource Source;internal readonly DateTime Created;
   internal int Size{get{return data.Length;}}
   internal byte[] Copy(){return (byte[])data.Clone();}
   internal DurableRecord(DurableKind kind,DurableSource source,DateTime utc,byte[] bytes,bool captureApproved){
     if(!captureApproved||utc.Kind!=DateTimeKind.Utc||bytes==null||bytes.Length<1||bytes.Length>History.MaxItem||!Allowed(kind,source))throw new ArgumentException("Invalid durable record");
     Kind=kind;Source=source;Created=utc;data=(byte[])bytes.Clone();if(!ValidPayload(kind,data))throw new ArgumentException("Invalid durable payload");
   }
   private static bool Allowed(DurableKind k,DurableSource s){return(k==DurableKind.Text&&s==DurableSource.WindowsNotepad)||(k==DurableKind.Image&&s==DurableSource.WindowsPaint)||(k==DurableKind.FileReferences&&s==DurableSource.WindowsExplorer);}
   private static bool ValidPayload(DurableKind k,byte[] b){
     if(k==DurableKind.Image){if(b.Length<54||b[0]!=0x42||b[1]!=0x4d||BitConverter.ToInt32(b,10)!=54)return false;byte[] dib=new byte[b.Length-14];Buffer.BlockCopy(b,14,dib,0,dib.Length);byte[] rebuilt=Native.DibToBmp(dib);return rebuilt!=null&&rebuilt.SequenceEqual(b);}
     if(b.Length>256*1024)return false;try{string text=new UTF8Encoding(false,true).GetString(b);if(text.Length==0||text.IndexOf('\0')>=0)return false;if(k==DurableKind.FileReferences){string[] paths=text.Split('\n');if(paths.Length>32)return false;foreach(string path in paths){if(path.Length<4||path.Length>2048||!Char.IsLetter(path[0])||path[1]!=':'||path[2]!='\\'||path.Substring(3).Split('\\').Any(x=>String.IsNullOrEmpty(x)||x=="."||x==".."||x.IndexOf(':')>=0||x.Any(Char.IsControl)))return false;}}return true;}catch{return false;}
   }
 }
 internal sealed class DurableSnapshot {
   internal readonly int Revision;internal readonly DateTime Saved;private readonly DurableRecord[] records;private readonly int entries,images,bytes,days;
   internal DurableSnapshot(DurableGrant grant,DateTime saved,DurableRecord[] items){if(grant==null)throw new ArgumentException("Snapshot grant unavailable");Revision=grant.Revision;entries=grant.MaxEntries;images=grant.MaxImages;bytes=grant.MaxBytes;days=grant.Days;Saved=saved;records=(DurableRecord[])items.Clone();}
   internal bool Matches(DurableGrant g){return g!=null&&g.Revision==Revision&&g.MaxEntries==entries&&g.MaxImages==images&&g.MaxBytes==bytes&&g.Days==days;}
   internal DurableRecord[] Records(){return (DurableRecord[])records.Clone();}
 }
 internal static class DurableCodec {
   internal const int MaxPlain=64*1024*1024+32768,MaxCipher=MaxPlain+1024*1024;
   private static readonly byte[] Magic=Encoding.ASCII.GetBytes("BCH2");
   internal static void WriteGrant(BinaryWriter w,DurableGrant g){w.Write(g.Revision);w.Write(g.MaxEntries);w.Write(g.MaxImages);w.Write(g.MaxBytes);w.Write(g.Days);w.Write((byte)1);}
   internal static void CheckGrant(BinaryReader r,DurableGrant g){if(r.ReadInt32()!=g.Revision||r.ReadInt32()!=g.MaxEntries||r.ReadInt32()!=g.MaxImages||r.ReadInt32()!=g.MaxBytes||r.ReadInt32()!=g.Days||r.ReadByte()!=1)throw new ArgumentException("Consent commitment mismatch");}
   internal static DurableSnapshot Select(DurableGrant g,DateTime now,IEnumerable<DurableRecord> input){
     if(g==null||now.Kind!=DateTimeKind.Utc||input==null)throw new ArgumentException("Invalid snapshot");
     var source=input.Take(1001).ToArray();if(source.Length>1000||source.Any(x=>x==null||x.Created>now))throw new ArgumentException("Unbounded or future record");
     var rows=new List<DurableRecord>();int images=0;long bytes=0;
     foreach(var r in source.OrderByDescending(x=>x.Created)){if(now-r.Created>TimeSpan.FromDays(g.Days))continue;if(rows.Count>=g.MaxEntries||(r.Kind==DurableKind.Image&&images>=g.MaxImages)||bytes+r.Size>g.MaxBytes)continue;rows.Add(r);bytes+=r.Size;if(r.Kind==DurableKind.Image)images++;}
     return new DurableSnapshot(g,now,rows.ToArray());
   }
   internal static byte[] Encode(DurableSnapshot snapshot,DurableGrant grant){
     if(snapshot==null||grant==null||!snapshot.Matches(grant)||snapshot.Saved.Kind!=DateTimeKind.Utc)throw new ArgumentException("Invalid snapshot");
     DurableRecord[] rows=snapshot.Records();var selected=Select(grant,snapshot.Saved,rows).Records();if(selected.Length!=rows.Length||!selected.SequenceEqual(rows))throw new ArgumentException("Snapshot violates limits");
     using(var ms=new MemoryStream())using(var w=new BinaryWriter(ms,Encoding.UTF8)){w.Write(Magic);WriteGrant(w,grant);w.Write(snapshot.Saved.Ticks);w.Write(rows.Length);foreach(var r in rows){w.Write((byte)r.Kind);w.Write((byte)r.Source);w.Write(r.Created.Ticks);byte[] bytes=r.Copy();try{w.Write(bytes.Length);w.Write(bytes);}finally{Array.Clear(bytes,0,bytes.Length);}}w.Flush();if(ms.Length>MaxPlain)throw new ArgumentException("Snapshot too large");return ms.ToArray();}
   }
   internal static DurableSnapshot Decode(byte[] plain,DurableGrant grant,DateTime now){
     if(plain==null||plain.Length<37||plain.Length>MaxPlain||grant==null||now.Kind!=DateTimeKind.Utc)throw new ArgumentException("Invalid snapshot");
     using(var ms=new MemoryStream(plain,false))using(var r=new BinaryReader(ms,Encoding.UTF8)){if(!r.ReadBytes(4).SequenceEqual(Magic))throw new ArgumentException("Invalid header");CheckGrant(r,grant);long ticks=r.ReadInt64();var saved=new DateTime(ticks,DateTimeKind.Utc);if(saved>now)throw new ArgumentException("Snapshot revision or clock held");int count=r.ReadInt32();if(count<0||count>grant.MaxEntries)throw new ArgumentException("Invalid row count");var rows=new List<DurableRecord>();long bytes=0;int images=0;DateTime prior=saved;
       for(int i=0;i<count;i++){var kind=(DurableKind)r.ReadByte();var src=(DurableSource)r.ReadByte();var at=new DateTime(r.ReadInt64(),DateTimeKind.Utc);int len=r.ReadInt32();if(at>prior||at>saved||len<1||len>History.MaxItem||len>ms.Length-ms.Position||bytes+len>grant.MaxBytes)throw new ArgumentException("Invalid row");if(kind==DurableKind.Image&&++images>grant.MaxImages)throw new ArgumentException("Too many images");byte[] data=r.ReadBytes(len);try{rows.Add(new DurableRecord(kind,src,at,data,true));}finally{Array.Clear(data,0,data.Length);}bytes+=len;prior=at;}
       if(ms.Position!=ms.Length)throw new ArgumentException("Trailing record bytes");return Select(grant,now,rows);
     }
   }
 }
 internal interface IHistoryProtection { byte[] Protect(byte[] plain);byte[] Unprotect(byte[] encrypted); }
 internal sealed class CurrentUserDpapi:IHistoryProtection {
   private static readonly byte[] Entropy=Encoding.ASCII.GetBytes("BloodyClipboard.CurrentUser.History.v1");
   public byte[] Protect(byte[] plain){if(plain==null||plain.Length>DurableCodec.MaxPlain)throw new ArgumentException("Invalid plaintext");return ProtectedData.Protect(plain,Entropy,DataProtectionScope.CurrentUser);}
   public byte[] Unprotect(byte[] encrypted){if(encrypted==null||encrypted.Length==0||encrypted.Length>DurableCodec.MaxCipher)throw new ArgumentException("Invalid ciphertext");return ProtectedData.Unprotect(encrypted,Entropy,DataProtectionScope.CurrentUser);}
 }
 internal static class DurableCrypto {
   internal static byte[] Seal(DurableSnapshot snapshot,DurableGrant grant,IHistoryProtection provider){byte[] plain=DurableCodec.Encode(snapshot,grant);try{byte[] data=provider.Protect(plain);if(data==null||data.Length==0||data.Length>DurableCodec.MaxCipher)throw new ArgumentException("Invalid encrypted size");return data;}finally{Array.Clear(plain,0,plain.Length);}}
   internal static DurableSnapshot Open(byte[] encrypted,DurableGrant grant,DateTime now,IHistoryProtection provider){if(encrypted==null||encrypted.Length==0||encrypted.Length>DurableCodec.MaxCipher)throw new ArgumentException("Invalid ciphertext");byte[] plain=provider.Unprotect(encrypted);if(plain==null)throw new ArgumentException("Invalid decrypted data");try{return DurableCodec.Decode(plain,grant,now);}finally{Array.Clear(plain,0,plain.Length);}}
   internal static string Digest(byte[] b){using(var h=SHA256.Create()){return Convert.ToBase64String(h.ComputeHash(b));}}
 }
 internal enum AdmissionOutcome { Ready, Conflict, Held }
 internal static class HistoryAdmission {
   // Existing bytes must authenticate with the exact current consent before any new stage.
   internal static AdmissionOutcome Prior(byte[] current,string expected,DurableGrant grant,DateTime now,IHistoryProtection protection){
     if((current==null)!=(expected==null)||(current!=null&&DurableCrypto.Digest(current)!=expected))return AdmissionOutcome.Conflict;
     if(current==null)return AdmissionOutcome.Ready;
     try{DurableCrypto.Open(current,grant,now,protection);return AdmissionOutcome.Ready;}catch{return AdmissionOutcome.Held;}
   }
 }
 internal enum ReconcileState { TargetObserved, PriorObserved, Held }
 internal sealed class HistoryIntent {
   internal readonly Guid Attempt;internal readonly string Prior,Target,Stage;internal readonly DateTime At;
   internal HistoryIntent(Guid id,string prior,string target,string stage,DateTime at){
     if(id==Guid.Empty||!DigestValid(target)||(prior!=null&&!DigestValid(prior))||prior==target||String.IsNullOrEmpty(stage)||!System.Text.RegularExpressions.Regex.IsMatch(stage,@"\Astage-[0-9a-f]{32}\.dpapi\z")||at.Kind!=DateTimeKind.Utc)throw new ArgumentException("Invalid reconciliation intent");
     Attempt=id;Prior=prior;Target=target;Stage=stage;At=at;
   }
   private static bool DigestValid(string x){if(x==null||x.Length!=44)return false;try{byte[] b=Convert.FromBase64String(x);return b.Length==32&&Convert.ToBase64String(b)==x;}catch{return false;}}
   internal ReconcileState Classify(string current,bool currentValidated){if(current==Target&&currentValidated)return ReconcileState.TargetObserved;if(current==Prior&&(current==null||currentValidated))return ReconcileState.PriorObserved;return ReconcileState.Held;}
 }
 internal static class IntentCodec {
   private static readonly byte[] Magic=Encoding.ASCII.GetBytes("BCI2");
   internal static byte[] Encode(HistoryIntent intent,DurableGrant grant,IHistoryProtection protection){
     if(intent==null||grant==null)throw new ArgumentException("Invalid intent");
     using(var m=new MemoryStream())using(var w=new BinaryWriter(m)){w.Write(Magic);DurableCodec.WriteGrant(w,grant);w.Write(intent.Attempt.ToByteArray());w.Write(intent.At.Ticks);w.Write(intent.Prior!=null);if(intent.Prior!=null)w.Write(Convert.FromBase64String(intent.Prior));w.Write(Convert.FromBase64String(intent.Target));w.Write(Encoding.ASCII.GetBytes(intent.Stage));w.Flush();byte[] plain=m.ToArray();try{byte[] enc=protection.Protect(plain);if(enc==null||enc.Length==0||enc.Length>4096)throw new ArgumentException("Intent size");return enc;}finally{Array.Clear(plain,0,plain.Length);}}
   }
   internal static HistoryIntent Decode(byte[] encrypted,DurableGrant grant,DateTime now,IHistoryProtection provider){
     if(encrypted==null||encrypted.Length==0||encrypted.Length>4096||now.Kind!=DateTimeKind.Utc)throw new ArgumentException("Invalid intent");byte[] plain=provider.Unprotect(encrypted);try{if(plain==null||plain.Length>200)throw new ArgumentException("Invalid intent");using(var m=new MemoryStream(plain,false))using(var r=new BinaryReader(m)){if(!r.ReadBytes(4).SequenceEqual(Magic))throw new ArgumentException("Intent header");DurableCodec.CheckGrant(r,grant);Guid id=new Guid(r.ReadBytes(16));DateTime at=new DateTime(r.ReadInt64(),DateTimeKind.Utc);if(at>now)throw new ArgumentException("Intent clock held");byte marker=r.ReadByte();if(marker>1)throw new ArgumentException("Intent marker");string prior=marker==1?Convert.ToBase64String(r.ReadBytes(32)):null;string target=Convert.ToBase64String(r.ReadBytes(32));string stage=Encoding.ASCII.GetString(r.ReadBytes(44));if(m.Position!=m.Length)throw new ArgumentException("Trailing intent");return new HistoryIntent(id,prior,target,stage,at);}}finally{if(plain!=null)Array.Clear(plain,0,plain.Length);}
   }
 }
 internal sealed class ReconcileReceipt {
   internal readonly Guid Attempt;internal readonly ReconcileState State;internal readonly string ObservedCipherRevision,IntentCipherRevision;
   internal ReconcileReceipt(Guid attempt,ReconcileState state,string observed,string intentRevision){Attempt=attempt;State=state;ObservedCipherRevision=observed;IntentCipherRevision=intentRevision;}
 }
 internal enum StoreOutcome { Saved,Conflict,Held,Unknown }
 internal sealed class StoreRead {
   internal readonly DurableSnapshot Snapshot;internal readonly string CipherRevision;internal readonly bool Exists;
   internal StoreRead(DurableSnapshot snapshot,string revision,bool exists){Snapshot=snapshot;CipherRevision=revision;Exists=exists;}
 }
 internal sealed class WindowsHistoryStore:IDisposable {
   private readonly DurableGrant grant;private readonly CurrentUserDpapi provider=new CurrentUserDpapi();private readonly string directory,path,lockPath,intentPath,appIdentity,directoryIdentity;private readonly SecurityIdentifier owner,system=new SecurityIdentifier(WellKnownSidType.LocalSystemSid,null);private bool disposed;private DateTime high;
   // Owner consent and exact grant mandatory. No arbitrary caller-selected production path.
   internal WindowsHistoryStore(DurableGrant g){
     if(g==null)throw new ArgumentNullException("grant");grant=g;owner=WindowsIdentity.GetCurrent().User;if(owner==null)throw new IOException("Owner unavailable");
     string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);if(String.IsNullOrWhiteSpace(local)||!String.Equals(new DriveInfo(Path.GetPathRoot(local)).DriveFormat,"NTFS",StringComparison.OrdinalIgnoreCase))throw new IOException("Protected NTFS storage unavailable");
     for(string p=local;!String.IsNullOrEmpty(p);p=Path.GetDirectoryName(p)){if(!Directory.Exists(p)||(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new IOException("Storage ancestry unavailable");}
     string app=Path.Combine(local,"BloodyClipboard");directory=Path.Combine(app,"History");CreatePrivate(app);CreatePrivate(directory);appIdentity=Identity(app,true);directoryIdentity=Identity(directory,true);if(appIdentity==null||directoryIdentity==null)throw new IOException("Directory identity unavailable");path=Path.Combine(directory,"history.dpapi");lockPath=Path.Combine(directory,"writer.lock");intentPath=Path.Combine(directory,"intent.dpapi");
   }
   [StructLayout(LayoutKind.Sequential)]private struct FileInfoNative{internal uint Attr,CreateLow,CreateHigh,AccessLow,AccessHigh,WriteLow,WriteHigh,Volume,SizeHigh,SizeLow,Links,IndexHigh,IndexLow;}
   [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]private static extern SafeFileHandle CreateFile(string name,uint access,uint share,IntPtr security,uint disposition,uint flags,IntPtr template);
   [DllImport("kernel32.dll",SetLastError=true)]private static extern bool GetFileInformationByHandle(SafeFileHandle h,out FileInfoNative info);
   [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]private static extern uint GetFinalPathNameByHandle(SafeFileHandle h,StringBuilder path,uint size,uint flags);
   private static string HandleIdentity(SafeFileHandle h,string name,bool directory){FileInfoNative i;if(h.IsInvalid||!GetFileInformationByHandle(h,out i)||(i.Attr&0x400)!=0||((i.Attr&0x10)!=0)!=directory||(!directory&&i.Links!=1)||(i.IndexHigh==0&&i.IndexLow==0))return null;var path=new StringBuilder(1024);uint n=GetFinalPathNameByHandle(h,path,(uint)path.Capacity,0);if(n==0||n>=(uint)path.Capacity||!String.Equals(path.ToString(),@"\\?\"+name,StringComparison.OrdinalIgnoreCase))return null;return i.Volume.ToString("X8")+":"+i.IndexHigh.ToString("X8")+i.IndexLow.ToString("X8")+":"+i.CreateHigh+":"+i.CreateLow;}
   private static string Identity(string name,bool directory){using(var h=CreateFile(name,0x80,7,IntPtr.Zero,3,0x00200000|(directory?0x02000000u:0),IntPtr.Zero)){return HandleIdentity(h,name,directory);}}
   private DirectorySecurity DirectoryAcl(){var acl=new DirectorySecurity();acl.SetOwner(owner);acl.SetAccessRuleProtection(true,false);foreach(var sid in new[]{owner,system})acl.AddAccessRule(new FileSystemAccessRule(sid,FileSystemRights.FullControl,InheritanceFlags.ContainerInherit|InheritanceFlags.ObjectInherit,PropagationFlags.None,AccessControlType.Allow));return acl;}
   private void CreatePrivate(string name){if(!Directory.Exists(name))Directory.CreateDirectory(name,DirectoryAcl());CheckDirectory(name);}
   private bool AllowedSecurity(FileSystemSecurity security){if(!owner.Equals(security.GetOwner(typeof(SecurityIdentifier))))return false;bool hasOwner=false;foreach(FileSystemAccessRule r in security.GetAccessRules(true,true,typeof(SecurityIdentifier))){if(r.AccessControlType!=AccessControlType.Allow||(!owner.Equals(r.IdentityReference)&&!system.Equals(r.IdentityReference)))return false;if(owner.Equals(r.IdentityReference)&&(r.FileSystemRights&FileSystemRights.FullControl)==FileSystemRights.FullControl)hasOwner=true;}return hasOwner;}
   private void CheckDirectory(string name){if(!Directory.Exists(name)||(File.GetAttributes(name)&FileAttributes.ReparsePoint)!=0)throw new IOException("Protected directory unavailable");var acl=Directory.GetAccessControl(name);if(!acl.AreAccessRulesProtected||!AllowedSecurity(acl))throw new IOException("Protected directory ACL unavailable");}
   private bool Present(string name){try{File.GetAttributes(name);return true;}catch(FileNotFoundException){CheckPath();return false;}catch(DirectoryNotFoundException){CheckPath();return false;}}
   private void CheckFile(string name){if(!Present(name)||(File.GetAttributes(name)&(FileAttributes.ReparsePoint|FileAttributes.Directory))!=0||!AllowedSecurity(File.GetAccessControl(name))||Identity(name,false)==null)throw new IOException("Protected file unavailable");}
   private void CheckPath(){if(disposed)throw new ObjectDisposedException("history");for(string p=directory;!String.IsNullOrEmpty(p);p=Path.GetDirectoryName(p)){if(!Directory.Exists(p)||(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new IOException("Storage ancestry unavailable");}string app=Path.GetDirectoryName(directory);CheckDirectory(app);CheckDirectory(directory);if(Identity(app,true)!=appIdentity||Identity(directory,true)!=directoryIdentity)throw new IOException("Directory identity changed");}
   private FileStream Lock(){CheckPath();bool exists=Present(lockPath);string before=null;if(exists){CheckFile(lockPath);before=Identity(lockPath,false);if(before==null)throw new IOException("Writer lock unavailable");}var stream=new FileStream(lockPath,exists?FileMode.Open:FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None);try{CheckPath();string id=HandleIdentity(stream.SafeFileHandle,lockPath,false);if(id==null||(exists&&before!=id)||!AllowedSecurity(stream.GetAccessControl()))throw new IOException("Writer lock identity changed");return stream;}catch{stream.Dispose();throw;}}
   private byte[] ReadCipher(){if(!Present(path))return null;CheckFile(path);using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){string id=HandleIdentity(f.SafeFileHandle,path,false);if(id==null||id!=Identity(path,false))throw new IOException("Read identity changed");if(f.Length<=0||f.Length>DurableCodec.MaxCipher)throw new IOException("Encrypted history size held");byte[] data=new byte[(int)f.Length];int at=0;while(at<data.Length){int n=f.Read(data,at,data.Length-at);if(n==0)throw new IOException("Encrypted history truncated");at+=n;}if(f.ReadByte()!=-1||id!=Identity(path,false))throw new IOException("Encrypted history changed");return data;}}
   private byte[] ReadBounded(string name,int maximum){CheckFile(name);using(var f=new FileStream(name,FileMode.Open,FileAccess.Read,FileShare.Read)){string id=HandleIdentity(f.SafeFileHandle,name,false);if(id==null||id!=Identity(name,false)||f.Length<=0||f.Length>maximum)throw new IOException("Protected read held");byte[] bytes=new byte[(int)f.Length];int at=0;while(at<bytes.Length){int n=f.Read(bytes,at,bytes.Length-at);if(n==0)throw new IOException("Protected read truncated");at+=n;}if(f.ReadByte()!=-1||id!=Identity(name,false))throw new IOException("Protected read changed");return bytes;}}
   private string WriteIntent(HistoryIntent intent){byte[] enc=IntentCodec.Encode(intent,grant,provider);string expected=DurableCrypto.Digest(enc);using(var f=new FileStream(intentPath,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(enc,0,enc.Length);f.Flush(true);}CheckPath();byte[] observed=ReadBounded(intentPath,4096);if(DurableCrypto.Digest(observed)!=expected||IntentCodec.Decode(observed,grant,intent.At,provider).Attempt!=intent.Attempt)throw new IOException("Intent write uncertain");return expected;}
   private bool RemoveExact(string file,string digest,int maximum){if(!Present(file))return false;CheckPath();string id=Identity(file,false);if(id==null||DurableCrypto.Digest(ReadBounded(file,maximum))!=digest||Identity(file,false)!=id)return false;File.Delete(file);CheckPath();return !Present(file);}
   private ReconcileReceipt ObserveIntent(DateTime now,out HistoryIntent intent){intent=null;if(!Present(intentPath))return null;byte[] encoded=ReadBounded(intentPath,4096);intent=IntentCodec.Decode(encoded,grant,now,provider);byte[] current=ReadCipher();string observed=current==null?null:DurableCrypto.Digest(current);bool valid=current==null;if(current!=null){try{DurableCrypto.Open(current,grant,now,provider);valid=true;}catch{valid=false;}}CheckPath();return new ReconcileReceipt(intent.Attempt,intent.Classify(observed,valid),observed,DurableCrypto.Digest(encoded));}
   internal ReconcileReceipt Reconcile(DateTime now){if(!Clock(now))throw new IOException("History clock held");using(Lock()){HistoryIntent intent;return ObserveIntent(now,out intent);}}
   // Explicit owner approval of the exact observed receipt, never a replay of the original save.
   internal StoreOutcome Acknowledge(ReconcileReceipt expected,bool ownerApproved,DateTime now){if(!ownerApproved||expected==null||expected.State==ReconcileState.Held||!Clock(now))return StoreOutcome.Held;try{using(Lock()){HistoryIntent intent;var observed=ObserveIntent(now,out intent);if(observed==null||observed.Attempt!=expected.Attempt||observed.State!=expected.State||observed.ObservedCipherRevision!=expected.ObservedCipherRevision||observed.IntentCipherRevision!=expected.IntentCipherRevision)return StoreOutcome.Conflict;string stage=Path.Combine(directory,intent.Stage);if(Present(stage)&&!RemoveExact(stage,intent.Target,DurableCodec.MaxCipher))return StoreOutcome.Unknown;return RemoveExact(intentPath,observed.IntentCipherRevision,4096)?StoreOutcome.Saved:StoreOutcome.Unknown;}}catch{return StoreOutcome.Unknown;}}
   private bool Clock(DateTime now){if(now.Kind!=DateTimeKind.Utc||now<high)return false;high=now;return true;}
   internal StoreRead Read(DateTime now){if(!Clock(now))throw new IOException("History clock held");using(Lock()){if(Present(intentPath))throw new IOException("History reconciliation required");byte[] encrypted=ReadCipher();if(encrypted==null)return new StoreRead(null,null,false);DurableSnapshot snap=DurableCrypto.Open(encrypted,grant,now,provider);CheckPath();return new StoreRead(snap,DurableCrypto.Digest(encrypted),true);}}
   // Only explicit consent invokes save. Caller must supply previous exact cipher revision or null for first write.
   internal StoreOutcome Save(DurableSnapshot snapshot,string expectedCipherRevision,DateTime now){
     if(!Clock(now)||snapshot==null||!snapshot.Matches(grant)||snapshot.Saved!=now)return StoreOutcome.Held;bool attempted=false;string stage=null;
     try{using(Lock()){if(Present(intentPath))return StoreOutcome.Held;if(Directory.EnumerateFileSystemEntries(directory,"stage-*.dpapi",SearchOption.TopDirectoryOnly).Take(1).Any())return StoreOutcome.Held;byte[] current=ReadCipher();var admission=HistoryAdmission.Prior(current,expectedCipherRevision,grant,now,provider);if(admission!=AdmissionOutcome.Ready)return admission==AdmissionOutcome.Conflict?StoreOutcome.Conflict:StoreOutcome.Held;byte[] encrypted=DurableCrypto.Seal(snapshot,grant,provider);string wanted=DurableCrypto.Digest(encrypted);stage=Path.Combine(directory,"stage-"+Guid.NewGuid().ToString("N")+".dpapi");using(var f=new FileStream(stage,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(encrypted,0,encrypted.Length);f.Flush(true);}CheckPath();CheckFile(stage);string stageId=Identity(stage,false);if(stageId==null)throw new IOException("Stage identity unavailable");using(var f=new FileStream(stage,FileMode.Open,FileAccess.Read,FileShare.Read)){if(HandleIdentity(f.SafeFileHandle,stage,false)!=stageId||f.Length!=encrypted.Length)throw new IOException("Stage identity changed");using(var h=SHA256.Create()){if(Convert.ToBase64String(h.ComputeHash(f))!=wanted)throw new IOException("Stage readback changed");}}
       byte[] check=ReadCipher();if((check==null)!=(current==null)||(check!=null&&DurableCrypto.Digest(check)!=expectedCipherRevision))return StoreOutcome.Conflict;
       CheckPath();if(Identity(stage,false)!=stageId)throw new IOException("Stage identity changed");var intent=new HistoryIntent(Guid.NewGuid(),expectedCipherRevision,wanted,Path.GetFileName(stage),now);attempted=true;string intentRevision=WriteIntent(intent);CheckPath();if(Identity(stage,false)!=stageId)return StoreOutcome.Unknown;byte[] prior=ReadCipher();if((prior==null)!=(current==null)||(prior!=null&&DurableCrypto.Digest(prior)!=expectedCipherRevision))return StoreOutcome.Unknown;if(current==null)File.Move(stage,path);else File.Replace(stage,path,null);stage=null;CheckPath();byte[] after=ReadCipher();if(after==null||DurableCrypto.Digest(after)!=wanted)return StoreOutcome.Unknown;DurableCrypto.Open(after,grant,now,provider);return RemoveExact(intentPath,intentRevision,4096)?StoreOutcome.Saved:StoreOutcome.Unknown;
     }}catch{return attempted?StoreOutcome.Unknown:StoreOutcome.Held;}
     // No blind deletion of a stage after an uncertain filesystem effect. Stage contains ciphertext only.
   }
   public void Dispose(){disposed=true;}
 }
}
