using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace BloodyClipboard {
 // Astra original native composition. No automatic provider discovery or media decoding.
 internal interface ICaptureSession:IDisposable {
   string Status{get;} int Pump(DateTime now);bool Rescan(bool approved);CaptureReference[] Find(CaptureProvider? provider,string game,DateTime since);bool ValidateCurrent(CaptureReference reference);
 }
 internal sealed class NativeCaptureSession:ICaptureSession {
   private readonly NativeCaptureWatcher watcher;private readonly Stopwatch clock=Stopwatch.StartNew();
   internal NativeCaptureSession(CaptureGrant grant){watcher=new NativeCaptureWatcher(grant);}
   public string Status{get{return watcher.Index.Status;}}
   public int Pump(DateTime now){return watcher.Index.Pump(now,clock.ElapsedMilliseconds);}
   public bool Rescan(bool approved){return watcher.Index.Rescan(approved);}
   public CaptureReference[] Find(CaptureProvider? provider,string game,DateTime since){return watcher.Index.Find(provider,game,since,false);}
   public bool ValidateCurrent(CaptureReference reference){return watcher.Index.ValidateCurrent(reference);}
   public void Dispose(){try{watcher.Dispose();}finally{watcher.Index.Dispose();}}
 }
 internal enum CaptureLifecycle { Starting, Active, Quarantined }
 internal sealed class CaptureSource {
   internal readonly int Id;internal readonly CaptureGrant Grant;
   internal ICaptureSession Session{get;private set;}internal CaptureLifecycle Lifecycle{get;private set;}
   internal CaptureSource(int id,CaptureGrant grant){Id=id;Grant=grant;Lifecycle=CaptureLifecycle.Starting;}
   internal void Activate(ICaptureSession session){if(Lifecycle!=CaptureLifecycle.Starting||session==null)throw new InvalidOperationException("Source admission changed");Session=session;Lifecycle=CaptureLifecycle.Active;}
   internal void Quarantine(){Lifecycle=CaptureLifecycle.Quarantined;}
   public override string ToString(){string state=Lifecycle==CaptureLifecycle.Quarantined?"Cleanup unconfirmed; restart blocked":Lifecycle==CaptureLifecycle.Starting?"Starting; projection withheld":"Status unavailable";if(Lifecycle==CaptureLifecycle.Active)try{state=Session.Status;}catch{}return Grant.Provider+" · "+Grant.Game+" · "+state;}
 }
 internal sealed class CaptureDisplayRow {
   internal readonly int SourceId;internal readonly CaptureReference Reference;
   internal CaptureDisplayRow(int id,CaptureReference reference){SourceId=id;Reference=reference;}
   internal string Key{get{return "capture:"+SourceId+":"+Reference.Identity;}}
   public override string ToString(){return Reference.Provider+"  |  "+Reference.Game+"  |  "+Reference.Name;}
 }
 internal sealed class CaptureSources:IDisposable {
   internal const int MaxSources=4;private readonly Func<CaptureGrant,ICaptureSession> factory;
   private readonly List<CaptureSource> sources=new List<CaptureSource>();private int serial;private bool disposed;
   internal CaptureSources():this(g=>new NativeCaptureSession(g)){}
   internal CaptureSources(Func<CaptureGrant,ICaptureSession> make){if(make==null)throw new ArgumentNullException("factory");factory=make;}
   internal CaptureSource[] Sources(){return sources.ToArray();}
   internal bool Start(CaptureProvider provider,string path,string game,bool ownerApproved){
     if(disposed||!ownerApproved||sources.Count>=MaxSources||serial==Int32.MaxValue||String.Equals(game,"All games",StringComparison.OrdinalIgnoreCase))return false;
     CaptureGrant grant;try{grant=new CaptureGrant(provider,path,game,serial+1,true);}catch{return false;}
     foreach(var item in sources){string a=item.Grant.Root,b=grant.Root;if(String.Equals(a,b,StringComparison.OrdinalIgnoreCase)||a.StartsWith(b+"\\",StringComparison.OrdinalIgnoreCase)||b.StartsWith(a+"\\",StringComparison.OrdinalIgnoreCase))return false;}
     var reservation=new CaptureSource(++serial,grant);sources.Add(reservation);ICaptureSession session=null;try{session=factory(grant);if(session==null){reservation.Quarantine();return false;}if(disposed||!sources.Contains(reservation)||reservation.Lifecycle!=CaptureLifecycle.Starting){reservation.Quarantine();try{session.Dispose();}catch{}return false;}reservation.Activate(session);return true;}catch{reservation.Quarantine();if(session!=null)try{session.Dispose();}catch{}return false;}
   }
   internal bool Stop(int id,bool ownerApproved){if(disposed||!ownerApproved)return false;var source=sources.FirstOrDefault(x=>x.Id==id);if(source==null||source.Lifecycle!=CaptureLifecycle.Active)return false;source.Quarantine();try{source.Session.Dispose();sources.Remove(source);return true;}catch{return false;}}
   internal bool Rescan(int id,bool ownerApproved){if(disposed||!ownerApproved)return false;var source=sources.FirstOrDefault(x=>x.Id==id);if(source==null||source.Lifecycle!=CaptureLifecycle.Active)return false;try{return source.Session.Rescan(true);}catch{return false;}}
   internal void Pump(DateTime now){if(disposed)return;foreach(var s in sources.Where(x=>x.Lifecycle==CaptureLifecycle.Active).ToArray()){try{s.Session.Pump(now);}catch{Stop(s.Id,true);}}}
   internal CaptureDisplayRow[] Find(string category,string game,string q,DateTime since){
     if(disposed||since.Kind!=DateTimeKind.Utc||(category!="All"&&category!="Steam"&&category!="Medal"))return new CaptureDisplayRow[0];
     CaptureProvider? p=category=="Steam"?(CaptureProvider?)CaptureProvider.Steam:category=="Medal"?(CaptureProvider?)CaptureProvider.Medal:null;
     var rows=new List<CaptureDisplayRow>();foreach(var src in sources.Where(x=>x.Lifecycle==CaptureLifecycle.Active).ToArray()){try{var found=src.Session.Find(p,game,since);if(disposed||!sources.Contains(src)||src.Lifecycle!=CaptureLifecycle.Active)continue;foreach(var r in found)if(r!=null&&!r.Missing&&!r.Held&&r.Revision==src.Grant.Revision&&r.Provider==src.Grant.Provider&&r.Game==src.Grant.Game&&(!p.HasValue||r.Provider==p.Value)&&(String.IsNullOrEmpty(game)||String.Equals(r.Game,game,StringComparison.OrdinalIgnoreCase))&&r.FileModified>=since&&CapturePaths.Media(r.Provider,r.Name)&&(String.IsNullOrEmpty(q)||r.Name.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0||r.Game.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0))rows.Add(new CaptureDisplayRow(src.Id,r));}catch{}}
     return rows.Where(r=>!disposed&&sources.Any(x=>x.Id==r.SourceId&&x.Lifecycle==CaptureLifecycle.Active)).OrderByDescending(r=>r.Reference.FileModified).ThenBy(r=>r.Key,StringComparer.Ordinal).Take(1000).ToArray();
   }
   internal string ResolveCurrentPath(CaptureDisplayRow row){
     if(disposed||row==null)return null;CaptureSource src=sources.FirstOrDefault(s=>s.Id==row.SourceId);if(src==null||src.Lifecycle!=CaptureLifecycle.Active)return null;
     CaptureDisplayRow current=Find(src.Grant.Provider.ToString(),src.Grant.Game,"",DateTime.SpecifyKind(DateTime.MinValue,DateTimeKind.Utc)).FirstOrDefault(x=>x.Key==row.Key&&String.Equals(x.Reference.Name,row.Reference.Name,StringComparison.OrdinalIgnoreCase)&&x.Reference.FileModified==row.Reference.FileModified&&x.Reference.OriginalBytes==row.Reference.OriginalBytes);
     if(current==null||disposed||!sources.Contains(src)||src.Lifecycle!=CaptureLifecycle.Active)return null;
     try{if(!src.Session.ValidateCurrent(current.Reference)||disposed||!sources.Contains(src)||src.Lifecycle!=CaptureLifecycle.Active)return null;return Path.Combine(src.Grant.Root,current.Reference.Name);}catch{return null;}
   }
   public void Dispose(){if(disposed)return;disposed=true;foreach(var s in sources.Where(x=>x.Lifecycle==CaptureLifecycle.Active).ToArray()){s.Quarantine();try{s.Session.Dispose();}catch{}}sources.Clear();}
 }
 internal enum LocationEvidence { KnownHint, OwnerSelected, OwnerReportedProviderSetting }
 internal sealed class CaptureLocation {
   internal readonly CaptureProvider Provider;internal readonly string Path;internal readonly LocationEvidence Evidence;
   internal CaptureLocation(CaptureProvider provider,string path,LocationEvidence evidence){Provider=provider;Path=path;Evidence=evidence;}
   public override string ToString(){return Path+"  |  "+(Evidence==LocationEvidence.KnownHint?"Unverified hint":Evidence==LocationEvidence.OwnerReportedProviderSetting?"Owner reported setting":"Owner selected folder");}
 }
 internal static class CaptureDiscovery {
   internal static string Instructions(CaptureProvider p){switch(p){case CaptureProvider.Steam:return "Steam: Settings > Game Recording shows the configured recording location. Use Recordings & Screenshots to locate the actual saved file or export a clip as MP4. Paste or browse to the exact local folder containing the files, on any drive; choose a game label. No whole-drive scan.";case CaptureProvider.Medal:return "Medal: Settings > PC Storage > Capture Folder Location shows the configured folder. Open the exact local Clips or Screenshots leaf folder for the game; paste or browse its path on any drive. Medal may have custom locations. No automatic scanning or cloud retrieval.";default:return "Unknown provider.";}}
   private static bool DriveRoot(string p){return p!=null&&p.Length==3&&p[1]==':'&&p[2]=='\\'&&((p[0]>='A'&&p[0]<='Z')||(p[0]>='a'&&p[0]<='z'));}
   // Hints only: exact owner supplied drive or root, never automatic filesystem enumeration.
   internal static string[] MedalHints(string approvedDrive){return DriveRoot(approvedDrive)?new[]{Path.Combine(approvedDrive,"Medal"),Path.Combine(approvedDrive,"MedalTV")}:new string[0];}
   internal static CaptureLocation[] Suggestions(CaptureProvider provider,string entered,bool ownerApproved,bool providerSetting){
     if(!ownerApproved||!Enum.IsDefined(typeof(CaptureProvider),provider)||String.IsNullOrWhiteSpace(entered))return new CaptureLocation[0];
     if(DriveRoot(entered))return provider==CaptureProvider.Medal?MedalHints(entered).Select(x=>new CaptureLocation(provider,x,LocationEvidence.KnownHint)).ToArray():new CaptureLocation[0];
     string root;try{root=CapturePaths.Root(entered);}catch{return new CaptureLocation[0];}
     var list=new List<CaptureLocation>{new CaptureLocation(provider,root,providerSetting?LocationEvidence.OwnerReportedProviderSetting:LocationEvidence.OwnerSelected)};
     if(provider==CaptureProvider.Medal&&providerSetting){foreach(string name in new[]{"Clips","Screenshots"}){try{list.Add(new CaptureLocation(provider,CapturePaths.Root(Path.Combine(root,name)),LocationEvidence.KnownHint));}catch{}}}
     // Owner reported provider settings are not independently authenticated provider assertions.
     return list.ToArray();
   }
 }
 internal sealed class CaptureSourceDialog:Form {
   private readonly CaptureSources sources;private readonly Action changed;private readonly ListBox list=new ListBox();private readonly ComboBox provider=new ComboBox();private readonly TextBox folder=new TextBox(),game=new TextBox();private readonly Label status=new Label();private readonly Timer timer=new Timer();
   internal CaptureSourceDialog(CaptureSources s,Action onChanged,bool fixture){sources=s;changed=onChanged;Text="Recording sources";StartPosition=FormStartPosition.CenterParent;Size=new Size(650,440);MinimumSize=new Size(500,400);BackColor=Color.FromArgb(32,32,32);ForeColor=Color.WhiteSmoke;Font=new Font("Segoe UI",10);
     var t=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(12),ColumnCount=2,RowCount=8};t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));for(int i=0;i<3;i++)t.RowStyles.Add(new RowStyle(SizeType.Absolute,32));t.RowStyles.Add(new RowStyle(SizeType.Absolute,38));t.RowStyles.Add(new RowStyle(SizeType.Absolute,52));t.RowStyles.Add(new RowStyle(SizeType.Percent,100));t.RowStyles.Add(new RowStyle(SizeType.Absolute,36));t.RowStyles.Add(new RowStyle(SizeType.Absolute,48));Controls.Add(t);
     provider.DropDownStyle=ComboBoxStyle.DropDownList;provider.Items.AddRange(new object[]{"Steam","Medal"});provider.SelectedIndex=0;provider.Dock=DockStyle.Fill;t.Controls.Add(new Label{Text="Provider",AutoSize=true},0,0);t.Controls.Add(provider,1,0);
     game.Dock=DockStyle.Fill;game.AccessibleName="Game label";t.Controls.Add(new Label{Text="Game label",AutoSize=true},0,1);t.Controls.Add(game,1,1);
     var pathPanel=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2};pathPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));pathPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,85));folder.ReadOnly=fixture;folder.Dock=DockStyle.Fill;folder.AccessibleName="Approved capture folder";var browse=new Button{Text="Browse",Dock=DockStyle.Fill};browse.Enabled=!fixture;browse.Click+=(a,b)=>{using(var picker=new FolderBrowserDialog{Description="Choose one exact local game capture folder",ShowNewFolderButton=false}){if(picker.ShowDialog(this)==DialogResult.OK)folder.Text=picker.SelectedPath;}};pathPanel.Controls.Add(folder,0,0);pathPanel.Controls.Add(browse,1,0);t.Controls.Add(new Label{Text="Folder",AutoSize=true},0,2);t.Controls.Add(pathPanel,1,2);
     var start=new Button{Text="Start selected folder",AutoSize=true,Enabled=!fixture};start.Click+=(a,b)=>{if(String.IsNullOrWhiteSpace(folder.Text)||String.IsNullOrWhiteSpace(game.Text)){status.Text="Choose a folder and game label.";return;}if(MessageBox.Show(this,"Watch metadata changes in this exact folder only? No media is copied. No earlier files are imported until you explicitly rescan.","Approve recording source",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;bool ok=sources.Start(provider.SelectedIndex==0?CaptureProvider.Steam:CaptureProvider.Medal,folder.Text,game.Text,true);status.Text=ok?"Source started. Waiting for new references.":"Source unavailable, duplicate, overlapping, or limit reached. Inspect any cleanup hold.";if(ok){folder.Clear();game.Clear();}changed();Reload();};t.Controls.Add(start,1,3);
     var hint=new Button{Text="Find configured location",AutoSize=true,Enabled=!fixture};hint.Click+=(a,b)=>{var p=provider.SelectedIndex==0?CaptureProvider.Steam:CaptureProvider.Medal;using(var d=new Form{Text="Provider capture location",Size=new Size(600,320),StartPosition=FormStartPosition.CenterParent,BackColor=BackColor,ForeColor=ForeColor,Font=Font}){var layout=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=5,ColumnCount=1,Padding=new Padding(10)};d.Controls.Add(layout);layout.RowStyles.Add(new RowStyle(SizeType.Absolute,70));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,28));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,34));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,34));layout.Controls.Add(new Label{Text=CaptureDiscovery.Instructions(p),Dock=DockStyle.Fill},0,0);var input=new TextBox{Text=folder.Text,Dock=DockStyle.Fill,AccessibleName="Provider setting or selected local path"};layout.Controls.Add(input,0,1);var reported=new CheckBox{Text="I copied this location from the provider settings",AutoSize=true};layout.Controls.Add(reported,0,2);var results=new ListBox{Dock=DockStyle.Fill,AccessibleName="Location candidates; unverified"};layout.Controls.Add(results,0,3);var actions=new FlowLayoutPanel{Dock=DockStyle.Fill};var preview=new Button{Text="Show candidates",AutoSize=true};var choose=new Button{Text="Use selected path",AutoSize=true,Enabled=false};actions.Controls.Add(preview);actions.Controls.Add(choose);layout.Controls.Add(actions,0,4);Action invalidate=()=>{results.Items.Clear();choose.Enabled=false;};input.TextChanged+=(x,y)=>invalidate();reported.CheckedChanged+=(x,y)=>invalidate();preview.Click+=(x,y)=>{invalidate();foreach(var candidate in CaptureDiscovery.Suggestions(p,input.Text,true,reported.Checked))results.Items.Add(candidate);if(results.Items.Count>0)results.SelectedIndex=0;};results.SelectedIndexChanged+=(x,y)=>choose.Enabled=results.SelectedItem is CaptureLocation;choose.Click+=(x,y)=>{var chosen=results.SelectedItem as CaptureLocation;if(chosen==null)return;folder.Text=chosen.Path;d.Close();};d.ShowDialog(this);}};t.Controls.Add(hint,0,4);t.SetColumnSpan(hint,2);
     list.Dock=DockStyle.Fill;list.AccessibleName="Active recording sources";t.Controls.Add(list,0,5);t.SetColumnSpan(list,2);
     var row=new FlowLayoutPanel{Dock=DockStyle.Fill};var stop=new Button{Text="Stop and clear references",AutoSize=true};var rescan=new Button{Text="Approved rescan",AutoSize=true};row.Controls.Add(stop);row.Controls.Add(rescan);t.Controls.Add(row,0,6);t.SetColumnSpan(row,2);
     stop.Click+=(a,b)=>{var item=list.SelectedItem as CaptureSource;if(item==null)return;if(item.Lifecycle==CaptureLifecycle.Quarantined){status.Text="Cleanup unconfirmed. Close the app normally; no retry.";return;}if(MessageBox.Show(this,"Stop this source and clear its session references? No original files will change.","Stop source",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;bool stopped=sources.Stop(item.Id,true);status.Text=stopped?"Source stopped; session references cleared.":"Stop uncertain; reference projection withdrawn, same/overlap restart held.";changed();Reload();};
     rescan.Click+=(a,b)=>{var item=list.SelectedItem as CaptureSource;if(item==null)return;if(MessageBox.Show(this,"Index existing eligible file metadata in this exact selected folder? No media will be read or copied.","Approve bounded rescan",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;status.Text=sources.Rescan(item.Id,true)?"Rescan requested; pending validation.":"Rescan held or unavailable.";changed();Reload();};stop.Enabled=rescan.Enabled=!fixture;
     status.Text="No automatic folder discovery. Session references only.";status.Dock=DockStyle.Fill;t.Controls.Add(status,0,7);t.SetColumnSpan(status,2);timer.Interval=750;timer.Tick+=(a,b)=>Reload();timer.Start();Reload();
   }
   private void Reload(){var selected=list.SelectedItem as CaptureSource;int id=selected==null?0:selected.Id;list.BeginUpdate();list.Items.Clear();foreach(var item in sources.Sources())list.Items.Add(item);list.EndUpdate();for(int i=0;i<list.Items.Count;i++)if(((CaptureSource)list.Items[i]).Id==id){list.SelectedIndex=i;break;}}
   protected override void OnFormClosed(FormClosedEventArgs e){timer.Stop();timer.Dispose();base.OnFormClosed(e);}
 }
}
