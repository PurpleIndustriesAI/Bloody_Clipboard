using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using System.Diagnostics;
using System.Reflection;
[assembly:AssemblyTitle("Bloody Clipboard")]
[assembly:AssemblyVersion("0.1.1.4")]
[assembly:AssemblyFileVersion("0.1.1.4")]
namespace BloodyClipboard {
  // Astra: OpenAI assistant; exact served model unknown. Original native bridge, not Blood runtime.
  internal sealed class Item {
    internal readonly string Kind, Text, Key; internal readonly byte[] Bytes; internal readonly DateTime Created;
    internal int Size {get{return Bytes!=null?Bytes.Length:Encoding.UTF8.GetByteCount(Text);}}
    internal Item(string kind,string text,byte[] bytes,DateTime at){Kind=kind;Text=text;Bytes=bytes==null?null:(byte[])bytes.Clone();Created=at;using(var h=SHA256.Create()){Key=Convert.ToBase64String(h.ComputeHash(Bytes??Encoding.UTF8.GetBytes(kind+"\0"+text)));}}
    internal string Summary {get{return Kind=="Images"?"Bitmap image":Text.Length>90?Text.Substring(0,90)+"…":Text;}}
  }
  internal sealed class History {
    internal const int MaxItem=8*1024*1024; internal int MaxEntries=1000,MaxImages=100,MaxBytes=32*1024*1024,Days=1;
    private readonly List<Item> rows=new List<Item>();
    internal void Clear(){rows.Clear();}
    internal bool Add(Item i,DateTime now){Prune(now);if(i==null||i.Size==0||i.Size>MaxItem||i.Size>MaxBytes||(i.Kind=="Images"&&MaxImages==0))return false;rows.RemoveAll(x=>x.Key==i.Key&&x.Kind==i.Kind);rows.Insert(0,i);Prune(now);return rows.Contains(i);}
    internal void Prune(DateTime now){rows.RemoveAll(x=>x.Created>now||now-x.Created>TimeSpan.FromDays(Days));int images=0;long bytes=0;for(int i=0;i<rows.Count;){Item x=rows[i];if(i>=MaxEntries||(x.Kind=="Images"&&images>=MaxImages)||bytes+x.Size>MaxBytes){rows.RemoveAt(i);continue;}bytes+=x.Size;if(x.Kind=="Images")images++;i++;}}
    internal List<Item> Find(string kind,string q,DateTime now){Prune(now);return rows.Where(x=>(kind=="All"||x.Kind==kind)&&(q==""||x.Summary.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0||x.Text.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0)).ToList();}
  }
  internal static class Native {
    internal const int WM_CLIPBOARDUPDATE=0x031D, WM_HOTKEY=0x0312, HOTKEY_ID=10;
    internal const uint CF_TEXT=1,CF_BITMAP=2,CF_OEMTEXT=7,CF_DIB=8,CF_UNICODETEXT=13,CF_HDROP=15,CF_LOCALE=16,CF_DIBV5=17;
    [DllImport("user32.dll",SetLastError=true)] internal static extern bool AddClipboardFormatListener(IntPtr h);
    [DllImport("user32.dll",SetLastError=true)] internal static extern bool RemoveClipboardFormatListener(IntPtr h);
    [DllImport("user32.dll",SetLastError=true)] internal static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint vk);
    [DllImport("user32.dll",SetLastError=true)] internal static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll",SetLastError=true)] internal static extern bool OpenClipboard(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool CloseClipboard();
    [DllImport("user32.dll")] internal static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] internal static extern IntPtr GetClipboardOwner();
    [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll",SetLastError=true)] internal static extern uint EnumClipboardFormats(uint fmt);
    [DllImport("user32.dll")] internal static extern IntPtr GetClipboardData(uint fmt);
    [DllImport("user32.dll",SetLastError=true)] internal static extern bool EmptyClipboard();
    [DllImport("user32.dll",SetLastError=true)] internal static extern IntPtr SetClipboardData(uint fmt,IntPtr memory);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)] internal static extern uint RegisterClipboardFormat(string name);
    [DllImport("kernel32.dll",SetLastError=true)] internal static extern IntPtr GlobalAlloc(uint flags,UIntPtr bytes);
    [DllImport("kernel32.dll")] internal static extern IntPtr GlobalFree(IntPtr memory);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int GetClipboardFormatName(uint fmt,StringBuilder name,int count);
    [DllImport("kernel32.dll")] internal static extern void SetLastError(uint error);
    [DllImport("kernel32.dll")] internal static extern UIntPtr GlobalSize(IntPtr h);
    [DllImport("kernel32.dll")] internal static extern IntPtr GlobalLock(IntPtr h);
    [DllImport("kernel32.dll")] internal static extern bool GlobalUnlock(IntPtr h);
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)] internal static extern uint DragQueryFile(IntPtr h,uint i,StringBuilder path,uint size);
    internal static bool TrustedPath(string path,string windows,string programFiles){
      if(String.IsNullOrEmpty(path))return false;
      string p=Path.GetFullPath(path),w=Path.GetFullPath(windows).TrimEnd('\\'),pf=Path.GetFullPath(programFiles).TrimEnd('\\');
      foreach(string name in new[]{"notepad.exe","mspaint.exe","explorer.exe"})foreach(string dir in new[]{w,Path.Combine(w,"System32")})if(String.Equals(p,Path.Combine(dir,name),StringComparison.OrdinalIgnoreCase))return true;
      // Packaged sources and arbitrary applications remain held until a protected owner identity is available.
      return false;
    }
    internal static bool TrustedOwner(IntPtr owner){if(owner==IntPtr.Zero)return false;uint pid;GetWindowThreadProcessId(owner,out pid);if(pid==0)return false;try{using(var p=Process.GetProcessById((int)pid)){return TrustedPath(p.MainModule.FileName,Environment.GetFolderPath(Environment.SpecialFolder.Windows),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));}}catch{return false;}}
    internal static bool AllowedFormat(uint id,string name){if(id<0xc000)return id==CF_TEXT||id==CF_BITMAP||id==CF_OEMTEXT||id==CF_DIB||id==CF_UNICODETEXT||id==CF_HDROP||id==CF_LOCALE||id==CF_DIBV5;return name=="CanIncludeInClipboardHistory"||name=="Preferred DropEffect"||name=="Shell IDList Array"||name=="FileNameW"||name=="FileName"||name=="Performed DropEffect"||name=="Logical Performed DropEffect"||name=="Paste Succeeded";}
    internal static byte[] ReadBytes(uint fmt,int max){IntPtr h=GetClipboardData(fmt);if(h==IntPtr.Zero)return null;ulong len=GlobalSize(h).ToUInt64();if(len==0||len>(ulong)max)return null;IntPtr p=GlobalLock(h);if(p==IntPtr.Zero)return null;try{byte[] b=new byte[(int)len];Marshal.Copy(p,b,0,b.Length);return b;}finally{GlobalUnlock(h);}}
    internal static string DecodeText(byte[] b){if(b==null||b.Length<2||b.Length%2!=0)return null;int end=-1;for(int i=0;i<b.Length-1;i+=2)if(b[i]==0&&b[i+1]==0){end=i;break;}if(end<=0)return null;try{return new UnicodeEncoding(false,false,true).GetString(b,0,end);}catch{return null;}}
    internal static byte[] DibToBmp(byte[] dib){if(dib==null||dib.Length<40)return null;uint hs=BitConverter.ToUInt32(dib,0);int w=BitConverter.ToInt32(dib,4),h=BitConverter.ToInt32(dib,8);ushort planes=BitConverter.ToUInt16(dib,12),bits=BitConverter.ToUInt16(dib,14);uint compression=BitConverter.ToUInt32(dib,16);if(hs!=40||w<=0||w>2048||h==0||h==Int32.MinValue||Math.Abs(h)>2048||planes!=1||(bits!=24&&bits!=32)||compression!=0||BitConverter.ToUInt32(dib,32)!=0)return null;long stride=((long)w*bits+31)/32*4;long expected=40+stride*Math.Abs(h);if(expected!=dib.Length||expected+14>History.MaxItem)return null;byte[] bmp=new byte[dib.Length+14];bmp[0]=0x42;bmp[1]=0x4d;Buffer.BlockCopy(BitConverter.GetBytes(bmp.Length),0,bmp,2,4);Buffer.BlockCopy(BitConverter.GetBytes(54),0,bmp,10,4);Buffer.BlockCopy(dib,0,bmp,14,dib.Length);return bmp;}
    internal static string DecodeDrop(byte[] b){
      // DROPFILES has five DWORD fields, followed by the double-NUL terminated wide filename list.
      if(b==null||b.Length<24||b.Length>65536)return null;
      uint offset=BitConverter.ToUInt32(b,0),wide=BitConverter.ToUInt32(b,16);
      if(wide!=1||offset<20||offset>(uint)(b.Length-4)||offset%2!=0||(b.Length-offset)%2!=0)return null;
      string decoded;try{decoded=new UnicodeEncoding(false,false,true).GetString(b,(int)offset,b.Length-(int)offset);}catch{return null;}
      int end=decoded.IndexOf("\0\0",StringComparison.Ordinal);if(end<=0)return null;
      for(int i=end+2;i<decoded.Length;i++)if(decoded[i]!='\0')return null;
      string[] paths=decoded.Substring(0,end).Split('\0');if(paths.Length==0||paths.Length>32||paths.Any(x=>x.Length==0||x.Length>2048||x.IndexOfAny(new[]{'\r','\n'})>=0))return null;
      return String.Join("\n",paths);
    }
    internal enum CopyOutcome {NotCopied, Copied, Uncertain}
    internal static byte[][] CopyPayload(Item item){
      if(item==null)return null;
      byte[] payload;
      if(item.Kind=="Images"){
        byte[] bmp=item.Bytes;if(bmp==null||bmp.Length<54||bmp[0]!=0x42||bmp[1]!=0x4d||BitConverter.ToInt32(bmp,10)!=54)return null;
        payload=new byte[bmp.Length-14];Buffer.BlockCopy(bmp,14,payload,0,payload.Length);byte[] validated=DibToBmp(payload);if(validated==null||!validated.SequenceEqual(bmp))return null;
      }else if(item.Kind=="Text"||item.Kind=="Files"){
        if(String.IsNullOrEmpty(item.Text)||item.Text.IndexOf('\0')>=0)return null;
        try{payload=new UnicodeEncoding(false,false,true).GetBytes(item.Text+"\0");}catch{return null;}
        if(payload.Length>256*1024)return null;
      }else return null;
      return new[]{new byte[4],new byte[4],new byte[4],payload};
    }
    internal static CopyOutcome CopyPrivate(IntPtr window,Item item){
      byte[][] values=CopyPayload(item);if(values==null||window==IntPtr.Zero)return CopyOutcome.NotCopied;
      uint[] formats={RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing"),RegisterClipboardFormat("CanIncludeInClipboardHistory"),RegisterClipboardFormat("CanUploadToCloudClipboard"),item.Kind=="Images"?CF_DIB:CF_UNICODETEXT};
      if(formats.Any(x=>x==0)||formats.Distinct().Count()!=formats.Length)return CopyOutcome.NotCopied;
      IntPtr[] handles=new IntPtr[values.Length];bool opened=false,changed=false,published=false,closed=false;
      try{
        for(int i=0;i<values.Length;i++){handles[i]=GlobalAlloc(0x42,new UIntPtr((uint)values[i].Length));if(handles[i]==IntPtr.Zero)return CopyOutcome.NotCopied;IntPtr mem=GlobalLock(handles[i]);if(mem==IntPtr.Zero)return CopyOutcome.NotCopied;try{Marshal.Copy(values[i],0,mem,values[i].Length);}finally{GlobalUnlock(handles[i]);}}
        if(!OpenClipboard(window))return CopyOutcome.NotCopied;opened=true;
        if(!EmptyClipboard())return CopyOutcome.NotCopied;changed=true;
        // Publish all privacy markers before the payload; no payload on a marker failure.
        for(int i=0;i<handles.Length;i++){if(SetClipboardData(formats[i],handles[i])==IntPtr.Zero)return CopyOutcome.Uncertain;handles[i]=IntPtr.Zero;}
        published=true;
      }catch{return changed?CopyOutcome.Uncertain:CopyOutcome.NotCopied;}
      finally{
        if(opened)closed=CloseClipboard();
        for(int i=0;i<handles.Length;i++)if(handles[i]!=IntPtr.Zero)GlobalFree(handles[i]);
      }
      return published&&closed?CopyOutcome.Copied:CopyOutcome.Uncertain;
    }
    internal static Item Capture(IntPtr target,uint sequence,IntPtr owner,DateTime now){
      if(sequence==0||!TrustedOwner(owner)||!OpenClipboard(target))return null;
      try {
        if(GetClipboardSequenceNumber()!=sequence||GetClipboardOwner()!=owner||!TrustedOwner(owner))return null;
        var formats=new HashSet<uint>();uint f=0;int count=0;uint opt=0;while(true){SetLastError(0);f=EnumClipboardFormats(f);if(f==0){if(Marshal.GetLastWin32Error()!=0)return null;break;}if(++count>32)return null;StringBuilder n=new StringBuilder(256);if(f>=0xc000)GetClipboardFormatName(f,n,n.Capacity);string name=n.ToString();if(!AllowedFormat(f,name))return null;if(name=="CanIncludeInClipboardHistory")opt=f;formats.Add(f);}
        if(opt!=0){byte[] value=ReadBytes(opt,4);if(value==null||value.Length!=4||BitConverter.ToUInt32(value,0)!=1)return null;}
        if(GetClipboardSequenceNumber()!=sequence||GetClipboardOwner()!=owner)return null;
        Item result=null;
        if(formats.Contains(CF_HDROP)){string paths=DecodeDrop(ReadBytes(CF_HDROP,65536));if(paths==null)return null;result=new Item("Files",paths,null,now);}
        else if(formats.Contains(CF_UNICODETEXT)){string t=DecodeText(ReadBytes(CF_UNICODETEXT,256*1024));if(!String.IsNullOrEmpty(t))result=new Item("Text",t,null,now);}
        else if(formats.Contains(CF_DIB)){byte[] b=DibToBmp(ReadBytes(CF_DIB,History.MaxItem));if(b!=null)result=new Item("Images","",b,now);}
        if(GetClipboardSequenceNumber()!=sequence||GetClipboardOwner()!=owner)return null;return result;
      }finally{CloseClipboard();}
    }
  }
  internal sealed class MainForm:Form {
    private readonly History history=new History();private readonly CaptureSources captureSources=new CaptureSources();private readonly ComboBox gameFilter=new ComboBox(),dateFilter=new ComboBox();private readonly System.Windows.Forms.Timer captureTimer=new System.Windows.Forms.Timer();private string lastRows="";private bool listening;private bool shortcutChanging,rememberShortcut,explicitExit,closingNow;private NotifyIcon tray;private ProductShortcut shortcutControl;private readonly Label shortcutStatus=new Label();private readonly System.Windows.Forms.Timer shortcutTimer=new System.Windows.Forms.Timer();private uint seq;private readonly bool fixture;
    private readonly ListBox list=new ListBox();private readonly TextBox search=new TextBox(),detail=new TextBox();private readonly ComboBox category=new ComboBox();private readonly Label status=new Label();private readonly PictureBox picture=new PictureBox();private readonly CheckBox capture=new CheckBox();private readonly ComboBox shortcut=new ComboBox();private readonly System.Windows.Forms.Timer prune=new System.Windows.Forms.Timer();
    private readonly Color bg=Color.FromArgb(32,32,32),panel=Color.FromArgb(43,43,45),fg=Color.WhiteSmoke,accent=Color.FromArgb(197,160,225);
    internal MainForm(bool synthetic,bool setupTray=false,bool startTray=false){fixture=synthetic;Text="Bloody Clipboard";Size=new Size(900,650);MinimumSize=new Size(470,420);StartPosition=FormStartPosition.CenterScreen;BackColor=bg;ForeColor=fg;Font=new Font("Segoe UI",10);
      var grid=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=4,BackColor=bg,Padding=new Padding(12)};grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,62));grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,38));grid.RowStyles.Add(new RowStyle(SizeType.Absolute,42));grid.RowStyles.Add(new RowStyle(SizeType.Absolute,74));grid.RowStyles.Add(new RowStyle(SizeType.Percent,100));grid.RowStyles.Add(new RowStyle(SizeType.Absolute,105));Controls.Add(grid);
      var top=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,FlowDirection=FlowDirection.LeftToRight};top.Controls.Add(new Label{Text="Bloody Clipboard",AutoSize=true,ForeColor=accent,Padding=new Padding(0,8,10,0)});search.Width=260;search.BackColor=panel;search.ForeColor=fg;search.AccessibleName="Search history";top.Controls.Add(search);grid.Controls.Add(top,0,0);grid.SetColumnSpan(top,2);
      var filters=new FlowLayoutPanel{Dock=DockStyle.Fill};category.DropDownStyle=ComboBoxStyle.DropDownList;category.Items.AddRange(new object[]{"All","Text","Images","Files","Steam","Medal"});category.SelectedIndex=0;category.Width=105;filters.Controls.Add(category);gameFilter.DropDownStyle=ComboBoxStyle.DropDownList;gameFilter.Width=115;gameFilter.Items.Add("All games");gameFilter.SelectedIndex=0;gameFilter.AccessibleName="Capture game filter";filters.Controls.Add(gameFilter);dateFilter.DropDownStyle=ComboBoxStyle.DropDownList;dateFilter.Width=100;dateFilter.Items.AddRange(new object[]{"Any date","Today","Past 7 days"});dateFilter.SelectedIndex=0;dateFilter.AccessibleName="Date filter";filters.Controls.Add(dateFilter);var clear=new Button{Text="Clear clipboard",AutoSize=true,BackColor=panel,ForeColor=fg,FlatStyle=FlatStyle.Flat};clear.Click+=(s,e)=>{history.Clear();RefreshRows();};filters.Controls.Add(clear);var copy=new Button{Text="Copy selected",AutoSize=true,BackColor=panel,ForeColor=fg,FlatStyle=FlatStyle.Flat,Enabled=!fixture};copy.Click+=(a,b)=>CopySelected();filters.Controls.Add(copy);var settings=new Button{Text="Settings",AutoSize=true,BackColor=panel,ForeColor=fg,FlatStyle=FlatStyle.Flat};settings.Click+=(a,b)=>Settings();filters.Controls.Add(settings);var sourcesButton=new Button{Text="Recording sources",AutoSize=true,BackColor=panel,ForeColor=fg,FlatStyle=FlatStyle.Flat};sourcesButton.Click+=(a,b)=>{using(var dialog=new CaptureSourceDialog(captureSources,UpdateCaptureGames,fixture))dialog.ShowDialog(this);UpdateCaptureGames();};filters.Controls.Add(sourcesButton);grid.Controls.Add(filters,0,1);grid.SetColumnSpan(filters,2);
      list.Dock=DockStyle.Fill;list.BackColor=panel;list.ForeColor=fg;list.AccessibleName="Clipboard history";list.IntegralHeight=false;grid.Controls.Add(list,0,2);
      var inspector=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=2,ColumnCount=1};inspector.RowStyles.Add(new RowStyle(SizeType.Percent,45));inspector.RowStyles.Add(new RowStyle(SizeType.Percent,55));detail.Multiline=true;detail.ReadOnly=true;detail.Dock=DockStyle.Fill;detail.BackColor=panel;detail.ForeColor=fg;detail.ScrollBars=ScrollBars.Vertical;detail.AccessibleName="Selected item details";inspector.Controls.Add(detail,0,0);picture.Dock=DockStyle.Fill;picture.SizeMode=PictureBoxSizeMode.Zoom;picture.BackColor=bg;inspector.Controls.Add(picture,0,1);grid.Controls.Add(inspector,1,2);
      var bottom=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=true};capture.Text="Enable capture (trusted Windows apps only)";capture.AutoSize=true;capture.ForeColor=fg;bottom.Controls.Add(capture);shortcut.DropDownStyle=ComboBoxStyle.DropDownList;shortcut.Items.AddRange(new object[]{"Shortcut off","Ctrl+Shift+V","Win+V (Windows registration)","Win+V replacement (opt in)"});shortcut.SelectedIndex=0;shortcut.Width=205;shortcut.AccessibleName="Clipboard shortcut mode";bottom.Controls.Add(shortcut);shortcutStatus.AutoSize=true;shortcutStatus.MaximumSize=new Size(800,40);shortcutStatus.Text="Shortcut off.";bottom.Controls.Add(shortcutStatus);var rememberButton=new Button{Text="Keep Win+V in tray",AutoSize=true,Enabled=!fixture};rememberButton.Click+=(s,e)=>{if(MessageBox.Show(this,"Remember Win+V replacement and keep it running when this window closes? Capture remains separate. Choose Stop and forget in the tray to disable.","Remember shortcut",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes)EnableRemembered(false);};bottom.Controls.Add(rememberButton);status.AutoSize=true;status.MaximumSize=new Size(800,48);status.Text="Capture off. Session only. No recording folders selected.";bottom.Controls.Add(status);grid.Controls.Add(bottom,0,3);grid.SetColumnSpan(bottom,2);
      capture.Enabled=!fixture;shortcut.Enabled=!fixture;shortcutTimer.Interval=50;shortcutTimer.Tick+=(s,e)=>{if(shortcutControl!=null){shortcutControl.Refresh();if(shortcutControl.Mode!=ShortcutMode.WindowsReplacement){shortcutTimer.Stop();if(rememberShortcut){rememberShortcut=false;bool cleared=ShortcutPreference.Write(false);ShowWindow();ShowShortcutStatus();if(!cleared)shortcutStatus.Text+=" Preference could not be cleared.";RemoveTray();}else ShowShortcutStatus();}}};capture.CheckedChanged+=(s,e)=>Toggle();shortcut.SelectedIndexChanged+=(s,e)=>Hotkey();search.TextChanged+=(s,e)=>RefreshRows();category.SelectedIndexChanged+=(s,e)=>RefreshRows();gameFilter.SelectedIndexChanged+=(s,e)=>RefreshRows();dateFilter.SelectedIndexChanged+=(s,e)=>RefreshRows();list.SelectedIndexChanged+=(s,e)=>ShowItem();
      prune.Interval=60000;prune.Tick+=(s,e)=>RefreshRows();prune.Start();captureTimer.Interval=250;captureTimer.Tick+=(s,e)=>{try{int before=captureSources.Sources().Length;captureSources.Pump(DateTime.UtcNow);if(captureSources.Sources().Length!=before)UpdateCaptureGames();else RefreshRows();}catch{status.Text="Recording source status unavailable.";}};if(!fixture)captureTimer.Start();
      if(!fixture)Shown+=(s,e)=>{if(setupTray||ShortcutPreference.Read())EnableRemembered(setupTray||startTray);};
       if(fixture){history.Add(new Item("Text","Fictional meeting notes",null,DateTime.UtcNow),DateTime.UtcNow);history.Add(new Item("Files","fixture://example/document.txt",null,DateTime.UtcNow),DateTime.UtcNow);status.Text="Synthetic test mode. No clipboard access.";RefreshRows();}
    }
    private void Toggle(){if(fixture)return;if(capture.Checked){seq=Native.GetClipboardSequenceNumber();listening=Native.AddClipboardFormatListener(Handle);if(!listening){capture.Checked=false;status.Text="Capture registration unavailable.";return;}status.Text="Capture active for trusted Windows sources. Session only.";}else{if(listening)Native.RemoveClipboardFormatListener(Handle);listening=false;status.Text="Capture off. Session only.";} }
    private void ShowWindow(){Show();WindowState=FormWindowState.Normal;Activate();}
    private void HideToTray(){if(tray==null)return;Hide();}
    private void EnsureTray(){if(tray!=null)return;var menu=new ContextMenuStrip();menu.Items.Add("Show Bloody Clipboard",null,(s,e)=>ShowWindow());menu.Items.Add("Stop and forget Win+V",null,(s,e)=>ForgetReplacement());menu.Items.Add("Exit Bloody Clipboard",null,(s,e)=>{explicitExit=true;Close();});tray=new NotifyIcon{Icon=SystemIcons.Application,Text="Bloody Clipboard",ContextMenuStrip=menu,Visible=true};tray.DoubleClick+=(s,e)=>ShowWindow();}
    private void RemoveTray(){if(tray==null)return;tray.Visible=false;var menu=tray.ContextMenuStrip;tray.Dispose();tray=null;if(menu!=null)menu.Dispose();}
    private void ForgetReplacement(){bool saved=ShortcutPreference.Write(false);rememberShortcut=false;shortcutTimer.Stop();bool stopped=shortcutControl==null||shortcutControl.Select(ShortcutMode.Off,true);ShowWindow();ShowShortcutStatus();if(!saved)shortcutStatus.Text="Shortcut preference could not be cleared. Inspect settings before restarting.";if(!stopped)shortcutStatus.Text="Shortcut cleanup unconfirmed. Exit normally; no restart.";RemoveTray();}
    private void EnableRemembered(bool hide){if(fixture)return;if(shortcutControl==null)shortcutControl=new ProductShortcut(new NativeShortcutPort(Handle));shortcutTimer.Stop();bool accepted=shortcutControl.Select(ShortcutMode.WindowsReplacement,true);ShowShortcutStatus();
      if(!accepted){rememberShortcut=false;bool cleared=ShortcutPreference.Write(false);shortcutStatus.Text=shortcutControl.Mode==ShortcutMode.Held?"Shortcut startup cleanup unconfirmed; exit normally.": "Win+V replacement unavailable; no fallback.";if(!cleared)shortcutStatus.Text+=" Preference could not be cleared.";return;}
      shortcutTimer.Start();rememberShortcut=ShortcutPreference.Write(true);if(!rememberShortcut){shortcutStatus.Text="Win+V enabled for this session only. Preference could not be saved.";return;}EnsureTray();shortcutStatus.Text="Win+V replacement remembered; tray resident in supported ordinary foreground. Physical delivery unverified.";if(hide)HideToTray();
    }
    private void ShowShortcutStatus(){
      var mode=shortcutControl==null?ShortcutMode.Off:shortcutControl.Mode;
      if(mode==ShortcutMode.Held){shortcutStatus.Text="Shortcut cleanup or registration unconfirmed. No new shortcut admitted; exit normally.";shortcut.Enabled=false;return;}
      shortcutChanging=true;try{shortcut.SelectedIndex=(int)mode;}finally{shortcutChanging=false;}
      shortcutStatus.Text=mode==ShortcutMode.WindowsReplacement?"Win+V replacement enabled for this session in supported foreground apps only; physical delivery unverified.":mode==ShortcutMode.WindowsNative?"Windows Win+V registration accepted.":mode==ShortcutMode.Alternate?"Ctrl+Shift+V registered.":"Shortcut off.";
    }
    private void Hotkey(){if(fixture||shortcutChanging||shortcut.SelectedIndex<0)return;
      var requested=(ShortcutMode)shortcut.SelectedIndex;
      if(requested==ShortcutMode.WindowsReplacement&&MessageBox.Show(this,"Enable the narrow Win+V replacement for this session? Only supported normal desktop foreground apps qualify. Other input is not recorded or remapped; secure or elevated desktops remain excluded. Windows may reserve or remove hooks. Select Shortcut off to disable.","Win+V replacement",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes){ShowShortcutStatus();return;}
      if(shortcutControl==null)shortcutControl=new ProductShortcut(new NativeShortcutPort(Handle));
      shortcutTimer.Stop();bool accepted=shortcutControl.Select(requested,true);ShowShortcutStatus();
      if(requested!=ShortcutMode.WindowsReplacement){rememberShortcut=false;bool cleared=ShortcutPreference.Write(false);RemoveTray();if(!cleared)shortcutStatus.Text="Shortcut preference could not be cleared. Inspect before restarting.";}
      if(shortcutControl.Mode==ShortcutMode.WindowsReplacement)shortcutTimer.Start();
      if(!accepted&&shortcutControl.Mode==ShortcutMode.Off)shortcutStatus.Text=requested==ShortcutMode.WindowsNative?"Windows Win+V registration unavailable. No fallback selected.":requested==ShortcutMode.WindowsReplacement?"Win+V replacement unavailable. No fallback selected.":"Shortcut unavailable. No fallback selected.";
    }
    private void CopySelected(){if(fixture)return;var row=list.SelectedItem as DisplayRow;var recording=list.SelectedItem as CaptureDisplayRow;Item selected=row==null?null:row.Value;if(recording!=null){string path=captureSources.ResolveCurrentPath(recording);if(path==null){status.Text="Recording reference held; no copy.";return;}selected=new Item("Files",path,null,DateTime.UtcNow);}if(selected==null)return;try{var result=Native.CopyPrivate(Handle,selected);status.Text=result==Native.CopyOutcome.Copied?"Selected item copied with Windows history/cloud exclusion markers. No automatic paste.":result==Native.CopyOutcome.Uncertain?"Clipboard outcome uncertain; clipboard may have changed. Inspect before retrying.":"Clipboard copy unavailable; no data submitted.";}catch{status.Text="Clipboard outcome uncertain. Inspect before retrying.";}}
    private void Settings(){using(var f=new Form{Text="Session settings",Size=new Size(350,275),StartPosition=FormStartPosition.CenterParent,BackColor=bg,ForeColor=fg,Font=Font,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){var table=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=6,Padding=new Padding(12)};table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,70));table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,30));f.Controls.Add(table);string[] labels={"Retention days","Maximum items","Maximum images","Maximum memory MiB"};int[] vals={history.Days,history.MaxEntries,history.MaxImages,history.MaxBytes/(1024*1024)},mins={1,1,0,1},maxs={30,1000,500,64};var nums=new NumericUpDown[4];for(int i=0;i<4;i++){table.Controls.Add(new Label{Text=labels[i],AutoSize=true},0,i);nums[i]=new NumericUpDown{Minimum=mins[i],Maximum=maxs[i],Value=vals[i],Dock=DockStyle.Fill};table.Controls.Add(nums[i],1,i);}var note=new Label{Text="Session only. History clears on exit.",AutoSize=true};table.Controls.Add(note,0,4);table.SetColumnSpan(note,2);var ok=new Button{Text="Apply",DialogResult=DialogResult.OK};table.Controls.Add(ok,1,5);f.AcceptButton=ok;if(f.ShowDialog(this)==DialogResult.OK){if(nums[2].Value>nums[1].Value){status.Text="Image limit cannot exceed item limit.";return;}history.Days=(int)nums[0].Value;history.MaxEntries=(int)nums[1].Value;history.MaxImages=(int)nums[2].Value;history.MaxBytes=(int)nums[3].Value*1024*1024;RefreshRows();status.Text="Session settings applied.";}}}
    private sealed class DisplayRow {internal readonly Item Value;internal DisplayRow(Item i){Value=i;}public override string ToString(){return Value.Kind+"  |  "+Value.Summary.Replace("\r"," ").Replace("\n"," ");}}
    private static string RowKey(object value){var clipboard=value as DisplayRow;if(clipboard!=null)return "clip:"+clipboard.Value.Kind+":"+clipboard.Value.Key;var capture=value as CaptureDisplayRow;return capture==null?"":capture.Key;}
    private void UpdateCaptureGames(){string old=gameFilter.SelectedItem as string;gameFilter.BeginUpdate();gameFilter.Items.Clear();gameFilter.Items.Add("All games");foreach(string name in captureSources.Sources().Select(x=>x.Grant.Game).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>x,StringComparer.OrdinalIgnoreCase))gameFilter.Items.Add(name);gameFilter.SelectedIndex=Math.Max(0,gameFilter.Items.IndexOf(old));gameFilter.EndUpdate();RefreshRows();}
    private void RefreshRows(){if(category.SelectedItem==null||gameFilter.SelectedItem==null||dateFilter.SelectedItem==null)return;DateTime now=DateTime.UtcNow,since=dateFilter.SelectedIndex==1?DateTime.Now.Date.ToUniversalTime():dateFilter.SelectedIndex==2?now.AddDays(-7):DateTime.SpecifyKind(DateTime.MinValue,DateTimeKind.Utc);string kind=category.SelectedItem.ToString(),game=gameFilter.SelectedIndex==0?"":gameFilter.SelectedItem.ToString(),query=search.Text;var rows=new List<object>();if(game=="")foreach(var i in history.Find(kind,query,now).Where(x=>x.Created>=since))rows.Add(new DisplayRow(i));rows.AddRange(captureSources.Find(kind,game,query,since).Cast<object>());string signature=String.Join("\n",rows.Select(x=>{var c=x as CaptureDisplayRow;return RowKey(x)+(c==null?"":":"+c.Reference.Name+":"+c.Reference.FileModified.Ticks+":"+c.Reference.OriginalBytes);}).ToArray());if(signature==lastRows)return;lastRows=signature;string selected=RowKey(list.SelectedItem);list.BeginUpdate();list.Items.Clear();foreach(var i in rows)list.Items.Add(i);list.EndUpdate();int target=-1;for(int i=0;i<list.Items.Count;i++)if(RowKey(list.Items[i])==selected){target=i;break;}if(list.Items.Count>0)list.SelectedIndex=target>=0?target:0;else ShowItem();}
    private void ShowItem(){if(picture.Image!=null){picture.Image.Dispose();picture.Image=null;}var captureRow=list.SelectedItem as CaptureDisplayRow;if(captureRow!=null){var c=captureRow.Reference;string path=captureSources.ResolveCurrentPath(captureRow);detail.Text=path==null?"Reference held; metadata unavailable.":c.Provider+" · "+c.Game+"\r\n"+c.Kind+" · "+c.OriginalBytes+" bytes\r\nFile modified (UTC): "+c.FileModified.ToString("u")+"\r\n"+path+"\r\nMetadata reference only; provider completion unverified.";return;}var row=list.SelectedItem as DisplayRow;detail.Text=row==null?"":row.Value.Kind=="Images"?"Bitmap image · "+row.Value.Size+" bytes":row.Value.Text;if(row!=null&&row.Value.Bytes!=null){try{using(var m=new MemoryStream(row.Value.Bytes))using(var im=Image.FromStream(m))picture.Image=new Bitmap(im);}catch{detail.Text="Image preview unavailable.";}}}
    protected override void WndProc(ref Message m){if(!fixture&&m.Msg==Native.WM_CLIPBOARDUPDATE&&listening){uint current=Native.GetClipboardSequenceNumber();if(current!=seq){seq=current;try{var i=Native.Capture(Handle,current,Native.GetClipboardOwner(),DateTime.UtcNow);if(i!=null){history.Add(i,DateTime.UtcNow);RefreshRows();}}catch{status.Text="Capture unavailable for this item.";}}}else if(!fixture&&shortcutControl!=null&&((m.Msg==Native.WM_HOTKEY&&shortcutControl.NativeNotice(m.WParam.ToInt32()))||(m.Msg==NarrowWinV.NotifyMessage&&m.LParam==IntPtr.Zero&&shortcutControl.ReplacementNotice(m.WParam.ToInt64())))){ShowWindow();}base.WndProc(ref m);}
    protected override void OnHandleDestroyed(EventArgs e){
      if(!fixture&&!closingNow&&shortcutControl!=null){shortcutTimer.Stop();bool stopped=shortcutControl.InvalidateOwner();rememberShortcut=false;bool cleared=ShortcutPreference.Write(false);RemoveTray();if(stopped)shortcutControl=null;shortcutStatus.Text=stopped?"Window identity changed. Shortcut off; select again.":"Window identity changed; shortcut cleanup unconfirmed. Exit normally.";if(!cleared)shortcutStatus.Text+=" Preference could not be cleared.";if(!stopped)shortcut.Enabled=false;}
      base.OnHandleDestroyed(e);
    }
    protected override void OnFormClosing(FormClosingEventArgs e){if(!fixture&&ShortcutPreference.HideOnClose(rememberShortcut,shortcutControl==null?ShortcutMode.Off:shortcutControl.Mode,explicitExit,e.CloseReason==CloseReason.UserClosing)){e.Cancel=true;HideToTray();return;}closingNow=true;RemoveTray();if(listening){Native.RemoveClipboardFormatListener(Handle);listening=false;}shortcutTimer.Stop();shortcutTimer.Dispose();if(shortcutControl!=null&&!shortcutControl.Select(ShortcutMode.Off,true)){ShortcutPreference.Write(false);shortcutStatus.Text="Shortcut cleanup unconfirmed; closing process normally.";}prune.Stop();captureTimer.Stop();captureTimer.Dispose();captureSources.Dispose();history.Clear();if(picture.Image!=null){picture.Image.Dispose();picture.Image=null;}base.OnFormClosing(e);}
  }
  internal static class Program {
    [STAThread] static int Main(string[] args){if(args.Length==1&&args[0]=="--self-test")return SelfTest();bool synthetic=args.Length==1&&args[0]=="--fixture",setup=args.Length==1&&args[0]=="--enable-winv-tray",startTray=args.Length==1&&args[0]=="--tray";if(args.Length!=0&&!synthetic&&!setup&&!startTray)return 2;
      Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
      if(synthetic){Application.Run(new MainForm(true));return 0;}
      bool newInstance;using(var mutex=new System.Threading.Mutex(true,@"Local\BloodyClipboard.UserSession",out newInstance)){if(!newInstance)return 3;try{Application.Run(new MainForm(false,setup,startTray));return 0;}finally{mutex.ReleaseMutex();}}
    }
    static int SelfTest(){int n=0;Action<bool> check=(ok)=>{if(!ok)throw new Exception("Fixture assertion "+n);n++;};var now=DateTime.UtcNow;var h=new History();check(h.Add(new Item("Text","fictional",null,now),now));check(h.Find("All","fiction",now).Count==1);check(h.Add(new Item("Text","fictional",null,now),now)&&h.Find("All","",now).Count==1);check(!h.Add(new Item("Text","old",null,now.AddDays(-2)),now));check(h.Find("Files","",now).Count==0);h.MaxEntries=1;h.Add(new Item("Files","fixture://doc",null,now),now);check(h.Find("All","",now).Count==1);check(Native.DecodeText(new byte[]{65,0,0,0})=="A");check(Native.DecodeText(new byte[]{65,0})==null);check(!Native.AllowedFormat(0xc001,"ExcludeClipboardContentFromMonitorProcessing"));check(!Native.AllowedFormat(0xc001,"unknown"));check(Native.AllowedFormat(0xc001,"CanIncludeInClipboardHistory"));check(Native.TrustedPath(@"C:\Windows\System32\notepad.exe",@"C:\Windows",@"C:\Program Files"));check(!Native.TrustedPath(@"C:\Users\example\notepad.exe",@"C:\Windows",@"C:\Program Files"));byte[] dib=new byte[44];Buffer.BlockCopy(BitConverter.GetBytes(40),0,dib,0,4);Buffer.BlockCopy(BitConverter.GetBytes(1),0,dib,4,4);Buffer.BlockCopy(BitConverter.GetBytes(1),0,dib,8,4);dib[12]=1;dib[14]=24;check(Native.DibToBmp(dib).Length==58);dib[14]=1;check(Native.DibToBmp(dib)==null);h.Clear();check(h.Find("All","",now).Count==0);check(Native.DecodeDrop(new byte[0])==null);check(Native.DecodeDrop(new byte[19])==null);byte[] names=Encoding.Unicode.GetBytes(@"C:\fictional\a.txt"+"\0\0");byte[] drop=new byte[20+names.Length];Buffer.BlockCopy(BitConverter.GetBytes(20),0,drop,0,4);drop[16]=1;Buffer.BlockCopy(names,0,drop,20,names.Length);check(Native.DecodeDrop(drop)==@"C:\fictional\a.txt");drop[0]=19;check(Native.DecodeDrop(drop)==null);drop[0]=20;drop[16]=0;check(Native.DecodeDrop(drop)==null);drop[16]=1;drop[drop.Length-2]=65;check(Native.DecodeDrop(drop)==null);var copy=Native.CopyPayload(new Item("Text","fictional",null,now));check(copy.Length==4&&copy.Take(3).All(x=>x.Length==4&&x.All(y=>y==0)));check(Native.DecodeText(copy[3])=="fictional");check(Native.CopyPayload(new Item("Text","bad\0text",null,now))==null);check(Native.CopyPayload(new Item("Steam","fictional",null,now))==null);Console.WriteLine("PASS "+n+" synthetic controls; no clipboard, hook or install");return 0;}
  }
}
