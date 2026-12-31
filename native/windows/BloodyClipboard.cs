using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using System.Diagnostics;
using System.Reflection;
[assembly:AssemblyTitle("Bloody Clipboard")]
[assembly:AssemblyVersion("0.1.2.0")]
[assembly:AssemblyFileVersion("0.1.2.0")]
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
  // Astra: original visual treatment only. Exact served model unavailable.
  // DWM and WinForms supported presentation APIs; no global theme or input changes.
  internal sealed class HistoryHeading {
    internal readonly string Title;internal HistoryHeading(string title){Title=title;}
    public override string ToString(){return Title;}
  }
  internal static class VisualTheme {
    internal static readonly Color Background=Color.FromArgb(32,32,32),Surface=Color.FromArgb(40,40,40),ControlSurface=Color.FromArgb(45,45,45),Border=Color.FromArgb(48,48,48),StrongBorder=Color.FromArgb(59,59,59),Foreground=Color.FromArgb(241,242,246),Muted=Color.FromArgb(169,173,187),Subdued=Color.FromArgb(111,115,132),Accent=Color.FromArgb(197,160,225),Selection=Color.FromArgb(59,53,68),Hover=Color.FromArgb(52,52,55);
    private const int ImmersiveDark=20,CaptionColor=35,CaptionText=36,ColorDefault=unchecked((int)0xffffffff);
    [DllImport("dwmapi.dll",PreserveSig=true)]private static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int size);
    internal static int ColorRef(Color c){return c.R|(c.G<<8)|(c.B<<16);}
    internal static double Contrast(Color a,Color b){double x=Luminance(a),y=Luminance(b);return (Math.Max(x,y)+0.05)/(Math.Min(x,y)+0.05);}
    private static double Channel(byte v){double x=v/255.0;return x<=0.04045?x/12.92:Math.Pow((x+0.055)/1.055,2.4);}
    private static double Luminance(Color c){return 0.2126*Channel(c.R)+0.7152*Channel(c.G)+0.0722*Channel(c.B);}
    private static bool Dwm(IntPtr window,int attribute,int value){try{return window!=IntPtr.Zero&&DwmSetWindowAttribute(window,attribute,ref value,4)==0;}catch(DllNotFoundException){return false;}catch(EntryPointNotFoundException){return false;}catch(BadImageFormatException){return false;}}
    internal static bool Caption(IntPtr window,bool highContrast){
      if(window==IntPtr.Zero)return false;
      if(highContrast){Dwm(window,CaptionColor,ColorDefault);Dwm(window,CaptionText,ColorDefault);Dwm(window,ImmersiveDark,0);return false;}
      bool immersive=Dwm(window,ImmersiveDark,1);
      // Supported Win11 caption/text COLORREF pair. If either unsupported, rollback both to system colors.
      bool caption=Dwm(window,CaptionColor,ColorRef(Background));bool text=Dwm(window,CaptionText,ColorRef(Foreground));
      if(!caption||!text){Dwm(window,CaptionColor,ColorDefault);Dwm(window,CaptionText,ColorDefault);return immersive;}
      return true;
    }
    private static void WindowCreated(object sender,EventArgs args){var form=sender as Form;if(form!=null&&form.IsHandleCreated)Caption(form.Handle,SystemInformation.HighContrast);}
    [ThreadStatic] private static int applyDepth;
    internal static bool IsApplying {get{return applyDepth!=0;}}
    private static void ColorsChanged(object sender,EventArgs args){var form=sender as Form;if(form!=null&&!form.IsDisposed)Apply(form);}
    internal static void Apply(Form form){
      if(form==null||form.IsDisposed||IsApplying)return;
      applyDepth++;try{ApplyControl(form,SystemInformation.HighContrast);}finally{applyDepth--;}
      // Hook only this form; never recreate its handle or touch shortcut registration.
      form.HandleCreated-=WindowCreated;form.HandleCreated+=WindowCreated;form.SystemColorsChanged-=ColorsChanged;form.SystemColorsChanged+=ColorsChanged;
      if(form.IsHandleCreated)Caption(form.Handle,SystemInformation.HighContrast);
    }
    private static void ApplyControl(Control c,bool high){
      Color bg=high?SystemColors.Control:Background, surface=high?SystemColors.Window:Surface, controls=high?SystemColors.Control:ControlSurface, fg=high?SystemColors.WindowText:Foreground;
      bool accent=c.ForeColor==Accent;
      c.ForeColor=accent&&!high?Accent:fg;
      if(c.Name=="SearchSurface"||c.Name=="HistorySearch"||c.Name=="SearchLabel"||c.Name=="SearchHint"||c.Name=="SearchGlyph"){c.BackColor=controls;if(c.Name=="SearchLabel"||c.Name=="SearchHint")c.ForeColor=high?SystemColors.WindowText:Muted;}
      else if(c is TextBoxBase||c is ListBox){c.BackColor=surface;}
      else if(c is ComboBox||c is NumericUpDown||c is ButtonBase){c.BackColor=controls;}
      else c.BackColor=bg;
      if(c.Name=="HistorySearch"){var edit=c as TextBox;var border=high?BorderStyle.FixedSingle:BorderStyle.None;if(edit!=null&&edit.BorderStyle!=border)edit.BorderStyle=border;}
      if(c.Name=="HistoryList"){c.BackColor=high?SystemColors.Window:Background;var history=c as ListBox;var border=high?BorderStyle.FixedSingle:BorderStyle.None;if(history!=null&&history.BorderStyle!=border)history.BorderStyle=border;}
      var button=c as ButtonBase;if(button!=null){button.UseVisualStyleBackColor=high;button.FlatStyle=high?FlatStyle.System:FlatStyle.Flat;if(!high){button.FlatAppearance.BorderColor=Border;button.FlatAppearance.BorderSize=1;button.FlatAppearance.MouseOverBackColor=Hover;button.FlatAppearance.MouseDownBackColor=Selection;}}
      var combo=c as ComboBox;if(combo!=null){int selected=combo.SelectedIndex;var flat=high?FlatStyle.System:FlatStyle.Flat;var mode=high?DrawMode.Normal:DrawMode.OwnerDrawFixed;if(combo.FlatStyle!=flat)combo.FlatStyle=flat;combo.DrawItem-=DrawCombo;if(!high)combo.DrawItem+=DrawCombo;if(combo.DrawMode!=mode)combo.DrawMode=mode;if(!high){int height=Math.Max(18,combo.Font.Height+5);if(combo.ItemHeight!=height)combo.ItemHeight=height;}if(combo.SelectedIndex!=selected&&selected<combo.Items.Count)combo.SelectedIndex=selected;}
      var list=c as ListBox;if(list!=null&&!(list is CheckedListBox)){int selected=list.SelectedIndex;var mode=high?DrawMode.Normal:DrawMode.OwnerDrawFixed;list.DrawItem-=DrawList;if(!high)list.DrawItem+=DrawList;if(list.DrawMode!=mode)list.DrawMode=mode;if(!high){int height=Math.Max(18,list.Font.Height+5);if(list.ItemHeight!=height)list.ItemHeight=height;}if(list.SelectionMode==SelectionMode.One&&list.SelectedIndex!=selected&&selected<list.Items.Count)list.SelectedIndex=selected;}
      // Keep native text editing, selection, scrollbar and keyboard/accessibility behavior.
      foreach(Control child in c.Controls)ApplyControl(child,high);
    }
    private static void DrawText(DrawItemEventArgs e,string text,bool enabled,bool history=false){
      bool high=SystemInformation.HighContrast,selected=(e.State&DrawItemState.Selected)!=0;
      Color back=high?(selected?SystemColors.Highlight:SystemColors.Window):(selected?Selection:history?Background:Surface);
      Color fore=high?(selected?SystemColors.HighlightText:enabled?SystemColors.WindowText:SystemColors.GrayText):(enabled?Foreground:Muted);
      using(var brush=new SolidBrush(back))e.Graphics.FillRectangle(brush,e.Bounds);
      var rect=new Rectangle(e.Bounds.X+4,e.Bounds.Y,Math.Max(0,e.Bounds.Width-8),e.Bounds.Height);
      if(rect.Width>0)TextRenderer.DrawText(e.Graphics,text??String.Empty,e.Font,rect,fore,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.PreserveGraphicsClipping);
      if((e.State&DrawItemState.Focus)!=0)e.DrawFocusRectangle();
    }
    private static void DrawCombo(object sender,DrawItemEventArgs e){
      var c=(ComboBox)sender;if(e.Index<0){DrawText(e,c.Text,c.Enabled);return;}if(e.Index>=c.Items.Count)return;DrawText(e,c.GetItemText(c.Items[e.Index]),c.Enabled);
    }
    private static void DrawList(object sender,DrawItemEventArgs e){
      var c=(ListBox)sender;if(e.Index<0||e.Index>=c.Items.Count)return;var heading=c.Items[e.Index] as HistoryHeading;
      if(heading==null){DrawText(e,c.GetItemText(c.Items[e.Index]),c.Enabled,true);return;}
      bool high=SystemInformation.HighContrast;using(var brush=new SolidBrush(high?SystemColors.Window:Background))e.Graphics.FillRectangle(brush,e.Bounds);
      var rect=new Rectangle(e.Bounds.X+4,e.Bounds.Y,Math.Max(0,e.Bounds.Width-8),e.Bounds.Height);
      using(var bold=new Font(e.Font,FontStyle.Bold))if(rect.Width>0)TextRenderer.DrawText(e.Graphics,heading.Title,bold,rect,high?SystemColors.WindowText:Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.PreserveGraphicsClipping);
      if((e.State&DrawItemState.Focus)!=0)e.DrawFocusRectangle();
    }
    private sealed class MenuColors:ProfessionalColorTable {
      public override Color ToolStripDropDownBackground{get{return Surface;}}
      public override Color ImageMarginGradientBegin{get{return Surface;}}
      public override Color ImageMarginGradientMiddle{get{return Surface;}}
      public override Color ImageMarginGradientEnd{get{return Surface;}}
      public override Color MenuBorder{get{return Border;}}
      public override Color MenuItemBorder{get{return Border;}}
      public override Color MenuItemSelected{get{return Selection;}}
      public override Color SeparatorDark{get{return Border;}}
      public override Color SeparatorLight{get{return Surface;}}
    }
    private static void MenuOpening(object sender,System.ComponentModel.CancelEventArgs args){var menu=sender as ContextMenuStrip;if(menu!=null&&!menu.IsDisposed)ApplyMenu(menu);}
    private static void ApplyMenuItem(ToolStripItem item,Color bg,Color fg){item.BackColor=bg;item.ForeColor=fg;var dropdown=item as ToolStripDropDownItem;if(dropdown!=null&&dropdown.HasDropDownItems){dropdown.DropDown.BackColor=bg;dropdown.DropDown.ForeColor=fg;foreach(ToolStripItem child in dropdown.DropDownItems)ApplyMenuItem(child,bg,fg);}}
    internal static void ApplyMenu(ContextMenuStrip menu){
      if(menu==null||menu.IsDisposed)return;menu.Opening-=MenuOpening;menu.Opening+=MenuOpening;
      bool high=SystemInformation.HighContrast;menu.Renderer=high?(ToolStripRenderer)new ToolStripSystemRenderer():new ToolStripProfessionalRenderer(new MenuColors());
      menu.BackColor=high?SystemColors.Menu:Surface;menu.ForeColor=high?SystemColors.MenuText:Foreground;
      foreach(ToolStripItem item in menu.Items)ApplyMenuItem(item,menu.BackColor,menu.ForeColor);
    }
  }
  // Astra: original WinForms presentation based on owner supplied style reference.
  internal static class CompactPaint {
    internal static void Surface(Graphics g,Rectangle bounds,Color fill,Color stroke,int radius){
      if(bounds.Width<2||bounds.Height<2)return;
      var old=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;
      try{using(var path=new GraphicsPath()){
        var r=new RectangleF(bounds.X+0.5f,bounds.Y+0.5f,bounds.Width-1,bounds.Height-1);
        float d=Math.Min(radius*2,Math.Min(r.Width,r.Height));if(d<2){path.AddRectangle(r);}else{
          path.AddArc(r.Left,r.Top,d,d,180,90);path.AddArc(r.Right-d,r.Top,d,d,270,90);
          path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.Left,r.Bottom-d,d,d,90,90);path.CloseFigure();
        }
        using(var brush=new SolidBrush(fill))g.FillPath(brush,path);using(var pen=new Pen(stroke))g.DrawPath(pen,path);
      }}finally{g.SmoothingMode=old;}
    }
  }
  internal sealed class CompactButton:Button {
    private bool hover,pressed;
    protected override void OnPaintBackground(PaintEventArgs e){
      if(SystemInformation.HighContrast){base.OnPaintBackground(e);return;}
      e.Graphics.Clear(Parent==null?VisualTheme.Background:Parent.BackColor);
    }
    protected override void OnPaint(PaintEventArgs e){
      if(SystemInformation.HighContrast){base.OnPaint(e);return;}
      Color fill=pressed?VisualTheme.Selection:hover?VisualTheme.Hover:VisualTheme.ControlSurface;
      CompactPaint.Surface(e.Graphics,ClientRectangle,fill,hover||Focused?VisualTheme.StrongBorder:VisualTheme.Border,4);
      var r=new Rectangle(2,1,Math.Max(0,Width-4),Math.Max(0,Height-2));
      TextRenderer.DrawText(e.Graphics,Text,Font,r,Enabled?ForeColor:VisualTheme.Subdued,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.PreserveGraphicsClipping);
      if(Focused&&ShowFocusCues&&Width>6&&Height>6)ControlPaint.DrawFocusRectangle(e.Graphics,new Rectangle(3,3,Width-6,Height-6),VisualTheme.Foreground,fill);
    }
    protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){hover=false;pressed=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){pressed=true;Invalidate();}base.OnMouseDown(e);}
    protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
    protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
    protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
  }
  internal sealed class CompactSearchTable:TableLayoutPanel {
    protected override void OnPaintBackground(PaintEventArgs e){
      if(SystemInformation.HighContrast){base.OnPaintBackground(e);return;}
      e.Graphics.Clear(Parent==null?VisualTheme.Background:Parent.BackColor);
      CompactPaint.Surface(e.Graphics,ClientRectangle,VisualTheme.ControlSurface,VisualTheme.Border,4);
    }
  }
  internal sealed class CompactSearchGlyph:Control {
    internal CompactSearchGlyph(){Name="SearchGlyph";TabStop=false;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
    protected override void OnPaint(PaintEventArgs e){
      base.OnPaint(e);Color ink=SystemInformation.HighContrast?SystemColors.WindowText:VisualTheme.Muted;
      int x=Math.Max(0,(Width-11)/2),y=Math.Max(0,(Height-11)/2);using(var pen=new Pen(ink,1.3f)){e.Graphics.DrawEllipse(pen,x,y,7,7);e.Graphics.DrawLine(pen,x+6,y+6,x+10,y+10);}
    }
  }
  internal sealed class CompactHeaderGlyph:Control {
    internal CompactHeaderGlyph(){AccessibleName="Bloody Clipboard window drag area";TabStop=false;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
    protected override void OnPaint(PaintEventArgs e){
      base.OnPaint(e);Color ink=SystemInformation.HighContrast?SystemColors.WindowText:VisualTheme.Accent;
      int y=Math.Max(1,(Height-17)/2);using(var pen=new Pen(ink,1.4f)){e.Graphics.DrawRectangle(pen,5,y+2,12,14);e.Graphics.DrawRectangle(pen,8,y,6,4);e.Graphics.DrawLine(pen,8,y+8,14,y+8);e.Graphics.DrawLine(pen,8,y+12,14,y+12);}
    }
  }
  internal static class PopupPolicy {
    internal static bool ShouldHide(bool visible,bool trayReady,bool active,bool focused,bool menuOpen,int modalDepth,bool closing){return visible&&trayReady&&!active&&!focused&&!menuOpen&&modalDepth==0&&!closing;}
  }
  internal static class ClipboardTrayIcon {
    [DllImport("user32.dll",SetLastError=true)]private static extern bool DestroyIcon(IntPtr icon);
    internal static Icon Create(){
      using(var bitmap=new Bitmap(32,32,PixelFormat.Format32bppArgb))using(var g=Graphics.FromImage(bitmap)){
        g.Clear(Color.Transparent);
        using(var body=new SolidBrush(VisualTheme.Background))g.FillRectangle(body,3,3,26,26);
        using(var pen=new Pen(VisualTheme.Accent,2)){g.DrawRectangle(pen,8,8,16,20);g.DrawRectangle(pen,12,5,8,5);g.DrawLine(pen,12,16,20,16);g.DrawLine(pen,12,21,20,21);}
        IntPtr handle=bitmap.GetHicon();if(handle==IntPtr.Zero)throw new InvalidOperationException("Tray icon unavailable");
        try{return (Icon)Icon.FromHandle(handle).Clone();}finally{DestroyIcon(handle);}
      }
    }
  }
  internal sealed class MainForm:Form {
    private readonly History history=new History();private readonly CaptureSources captureSources=new CaptureSources();private readonly ComboBox gameFilter=new ComboBox(),dateFilter=new ComboBox();private readonly System.Windows.Forms.Timer captureTimer=new System.Windows.Forms.Timer();private string lastRows="";private int visibleCount;private string compactNotice="";private readonly Label itemCount=new Label();private bool listening;private bool shortcutChanging,rememberShortcut,explicitExit,closingNow;private NotifyIcon tray;private Icon trayGlyph;private readonly List<ContextMenuStrip> ownedMenus=new List<ContextMenuStrip>();private readonly System.Windows.Forms.Timer hideTimer=new System.Windows.Forms.Timer();private int modalDepth;private ProductShortcut shortcutControl;private readonly Label shortcutStatus=new Label();private readonly System.Windows.Forms.Timer shortcutTimer=new System.Windows.Forms.Timer();private uint seq;private readonly bool fixture;
    private readonly ListBox list=new ListBox();private readonly TextBox search=new TextBox(),detail=new TextBox();private readonly ComboBox category=new ComboBox();private readonly Label status=new Label();private readonly PictureBox picture=new PictureBox();private readonly CheckBox capture=new CheckBox();private readonly ComboBox shortcut=new ComboBox();private readonly System.Windows.Forms.Timer prune=new System.Windows.Forms.Timer();
    private readonly Color bg=VisualTheme.Background,panel=VisualTheme.ControlSurface,fg=VisualTheme.Foreground,accent=VisualTheme.Accent;
    internal MainForm(bool synthetic,bool setupTray=false,bool startTray=false){fixture=synthetic;ShowInTaskbar=false;Text="Bloody Clipboard";FormBorderStyle=FormBorderStyle.None;MaximizeBox=false;MinimizeBox=false;AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;Size=new Size(420,480);MinimumSize=new Size(360,400);StartPosition=FormStartPosition.CenterScreen;BackColor=bg;ForeColor=fg;Font=new Font("Segoe UI Variable Text",9.25f);
      // Compact, resizeable popup. All sizes are 96 DPI design units; Windows Forms scales for the display.
      var grid=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,BackColor=bg,Padding=new Padding(10,5,10,7)};
      grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
      grid.RowStyles.Add(new RowStyle(SizeType.Absolute,34));grid.RowStyles.Add(new RowStyle(SizeType.Absolute,32));grid.RowStyles.Add(new RowStyle(SizeType.Percent,100));grid.RowStyles.Add(new RowStyle(SizeType.Absolute,0));grid.RowStyles.Add(new RowStyle(SizeType.Absolute,38));Controls.Add(grid);
      // Single titleless header: local drag glyph, centered search, and window actions.
      var top=new TableLayoutPanel{Name="CompactHeader",Dock=DockStyle.Fill,ColumnCount=3,RowCount=1,Margin=new Padding(0)};
      top.RowStyles.Add(new RowStyle(SizeType.Percent,100f));
      top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,78));top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,78));
      var glyph=new CompactHeaderGlyph{Dock=DockStyle.Fill,Margin=new Padding(0)};WireHeaderDrag(glyph);top.Controls.Add(glyph,0,0);
      var searchSurface=new CompactSearchTable{Name="SearchSurface",Dock=DockStyle.Fill,ColumnCount=4,RowCount=1,Margin=new Padding(2,3,2,3),Padding=new Padding(4,1,4,1)};
      searchSurface.RowStyles.Add(new RowStyle(SizeType.Percent,100f));
      searchSurface.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,18));searchSurface.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,54));searchSurface.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));searchSurface.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,49));
      var searchIcon=new CompactSearchGlyph{Dock=DockStyle.Fill,Margin=new Padding(0)};searchSurface.Controls.Add(searchIcon,0,0);var searchLabel=new Label{Name="SearchLabel",Text="Search",Dock=DockStyle.Fill,Margin=new Padding(0),TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=false,AccessibleName="Search"};searchSurface.Controls.Add(searchLabel,1,0);
      search.Name="HistorySearch";search.Dock=DockStyle.Fill;search.Margin=new Padding(0,3,0,0);search.BackColor=panel;search.ForeColor=fg;search.AccessibleName="Search history";search.TabIndex=0;searchSurface.Controls.Add(search,2,0);var hint=new Label{Name="SearchHint",Text="Ctrl+F",Dock=DockStyle.Fill,Margin=new Padding(0),TextAlign=ContentAlignment.MiddleCenter,AccessibleName="Search keyboard shortcut"};searchSurface.Controls.Add(hint,3,0);top.Controls.Add(searchSurface,1,0);
      var actions=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=new Padding(1,0,0,0)};actions.RowStyles.Add(new RowStyle(SizeType.Percent,100f));actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,25));
      var more=new CompactButton{Text="More",Dock=DockStyle.Fill,Margin=new Padding(1,3,1,3),Padding=new Padding(0),AutoEllipsis=false,UseMnemonic=false,TextAlign=ContentAlignment.MiddleCenter,AccessibleName="More options",AccessibleDescription="Capture, shortcut, settings, recordings and status",TabIndex=1};actions.Controls.Add(more,0,0);
      var close=new CompactButton{Text="×",Dock=DockStyle.Fill,Margin=new Padding(1,3,1,3),Padding=new Padding(0),UseMnemonic=false,AccessibleName="Close Bloody Clipboard",TabIndex=2};close.Click+=(s,e)=>Close();actions.Controls.Add(close,1,0);top.Controls.Add(actions,2,0);grid.Controls.Add(top,0,0);
      var filters=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=1,Margin=new Padding(0)};
      for(int i=0;i<3;i++)filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/3));
      category.DropDownStyle=ComboBoxStyle.DropDownList;category.Items.AddRange(new object[]{"All","Text","Images","Files","Steam","Medal"});category.SelectedIndex=0;category.AccessibleName="History category";category.Dock=DockStyle.Fill;filters.Controls.Add(FilterButton(category,"History category"),0,0);
      gameFilter.DropDownStyle=ComboBoxStyle.DropDownList;gameFilter.Items.Add("All games");gameFilter.SelectedIndex=0;gameFilter.AccessibleName="Capture game filter";gameFilter.Dock=DockStyle.Fill;filters.Controls.Add(FilterButton(gameFilter,"Capture game filter"),1,0);
      dateFilter.DropDownStyle=ComboBoxStyle.DropDownList;dateFilter.Items.AddRange(new object[]{"Any date","Today","Past 7 days"});dateFilter.SelectedIndex=0;dateFilter.AccessibleName="Date filter";dateFilter.Dock=DockStyle.Fill;filters.Controls.Add(FilterButton(dateFilter,"Date filter"),2,0);grid.Controls.Add(filters,0,1);
      list.Name="HistoryList";list.Dock=DockStyle.Fill;list.BackColor=panel;list.ForeColor=fg;list.AccessibleName="Clipboard history";list.IntegralHeight=false;grid.Controls.Add(list,0,2);
      var inspector=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=2,ColumnCount=1,Visible=false};inspector.RowStyles.Add(new RowStyle(SizeType.Percent,55));inspector.RowStyles.Add(new RowStyle(SizeType.Percent,45));
      detail.Multiline=true;detail.ReadOnly=true;detail.Dock=DockStyle.Fill;detail.BackColor=panel;detail.ForeColor=fg;detail.ScrollBars=ScrollBars.Vertical;detail.AccessibleName="Selected item details";inspector.Controls.Add(detail,0,0);picture.Dock=DockStyle.Fill;picture.SizeMode=PictureBoxSizeMode.Zoom;picture.BackColor=bg;inspector.Controls.Add(picture,0,1);grid.Controls.Add(inspector,0,3);
      var footer=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=1,Margin=new Padding(0)};footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,82));footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,104));
      itemCount.Text="0 items";itemCount.AutoEllipsis=true;itemCount.Dock=DockStyle.Fill;itemCount.TextAlign=ContentAlignment.MiddleLeft;itemCount.AccessibleName="Visible item count and action result";footer.Controls.Add(itemCount,0,0);
      var detailsButton=new CompactButton{Text="Details",Dock=DockStyle.Fill,AccessibleName="Show selected item details"};bool detailsOpen=false;detailsButton.Click+=(s,e)=>{detailsOpen=!detailsOpen;grid.RowStyles[3].Height=detailsOpen?Math.Max(100,grid.ClientSize.Height/3):0;inspector.Visible=detailsOpen;detailsButton.Text=detailsOpen?"Hide":"Details";detailsButton.AccessibleName=detailsOpen?"Hide selected item details":"Show selected item details";if(detailsOpen)ShowItem();};grid.SizeChanged+=(s,e)=>{if(detailsOpen){int height=Math.Max(100,grid.ClientSize.Height/3);if(grid.RowStyles[3].Height!=height)grid.RowStyles[3].Height=height;}};footer.Controls.Add(detailsButton,1,0);
      var copy=new CompactButton{Text="Copy selected",Dock=DockStyle.Fill,Enabled=false};copy.Click+=(a,b)=>CopySelected();footer.Controls.Add(copy,2,0);grid.Controls.Add(footer,0,4);
      // Existing state controls stay owned by this form and are not reparented into the popup. Only explicit menu actions invoke existing behavior.
      var stateControls=new Panel{Visible=false,TabStop=false};stateControls.Controls.Add(category);stateControls.Controls.Add(gameFilter);stateControls.Controls.Add(dateFilter);capture.Text="Enable capture (trusted Windows apps only)";capture.AutoSize=true;stateControls.Controls.Add(capture);
      shortcut.DropDownStyle=ComboBoxStyle.DropDownList;shortcut.Items.AddRange(new object[]{"Shortcut off","Ctrl+Shift+V","Win+V (Windows registration)","Win+V replacement (opt in)"});shortcut.SelectedIndex=0;shortcut.AccessibleName="Clipboard shortcut mode";stateControls.Controls.Add(shortcut);shortcutStatus.Text="Shortcut off.";stateControls.Controls.Add(shortcutStatus);status.Text="Capture off. Session only. No recording folders selected.";stateControls.Controls.Add(status);Controls.Add(stateControls);
      var menu=new ContextMenuStrip();TrackMenu(menu);more.ContextMenuStrip=menu;
      var captureChoice=new ToolStripMenuItem("Capture: Off");captureChoice.ToolTipText="Trusted Windows apps only. Session history.";captureChoice.AccessibleDescription="Toggle session capture from trusted Windows apps only.";captureChoice.Click+=(s,e)=>{if(!fixture&&capture.Enabled&&!VisualTheme.IsApplying)capture.Checked=!capture.Checked;};menu.Items.Add(captureChoice);
      var modes=new ToolStripMenuItem("Shortcut: Off");var modeItems=new List<ToolStripMenuItem>();
      for(int i=0;i<shortcut.Items.Count;i++){int index=i;var item=new ToolStripMenuItem(shortcut.Items[i].ToString());item.Click+=(s,e)=>{if(!fixture&&shortcut.Enabled&&!VisualTheme.IsApplying&&shortcut.SelectedIndex!=index){shortcut.SelectedIndex=index;Hotkey();}};modeItems.Add(item);modes.DropDownItems.Add(item);}menu.Items.Add(modes);
      var rememberItem=new ToolStripMenuItem("Keep Win+V in tray");rememberItem.Enabled=!fixture;rememberItem.Click+=(s,e)=>{if(AskOwned("Remember Win+V replacement and keep it running when this window closes? Capture remains separate. Choose Stop and forget in the tray to disable.","Remember shortcut")==DialogResult.Yes)EnableRemembered(false);};menu.Items.Add(rememberItem);
      menu.Items.Add("Recording sources",null,(a,b)=>{using(var dialog=new CaptureSourceDialog(captureSources,UpdateCaptureGames,fixture)){VisualTheme.Apply(dialog);ShowOwnedDialog(dialog);}UpdateCaptureGames();});menu.Items.Add("Settings",null,(a,b)=>Settings());menu.Items.Add("Clear clipboard",null,(s,e)=>{history.Clear();RefreshRows();});menu.Items.Add(new ToolStripSeparator());
      menu.Items.Add("Exit Bloody Clipboard",null,(s,e)=>{explicitExit=true;Close();});menu.Items.Add("Current status",null,(s,e)=>{using(var f=new Form{Text="Current status",Size=new Size(390,235),StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,MaximizeBox=false}){var text=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Text=shortcutStatus.Text+"\r\n\r\n"+status.Text,AccessibleName="Current shortcut and capture status"};f.Controls.Add(text);VisualTheme.Apply(f);ShowOwnedDialog(f);}});
      menu.Opening+=(s,e)=>{captureChoice.Text=capture.Checked?"Capture: On":"Capture: Off";captureChoice.Checked=capture.Checked;captureChoice.Enabled=!fixture&&capture.Enabled;
      var mode=shortcutControl==null?ShortcutMode.Off:shortcutControl.Mode;modes.Text=mode==ShortcutMode.WindowsReplacement?"Win+V: On":mode==ShortcutMode.WindowsNative?"Win+V: Registered":mode==ShortcutMode.Alternate?"Shortcut: Ctrl+Shift+V":mode==ShortcutMode.Held?"Shortcut: Check status":"Shortcut: Off";modes.Enabled=!fixture&&shortcut.Enabled;for(int i=0;i<modeItems.Count;i++)modeItems[i].Checked=(int)mode==i;};
      VisualTheme.ApplyMenu(menu);more.Click+=(s,e)=>menu.Show(more,new Point(more.Width,more.Height),ToolStripDropDownDirection.BelowLeft);more.Disposed+=(s,e)=>menu.Dispose();
      status.TextChanged+=(s,e)=>{compactNotice=CompactNotice(status.Text);UpdateCount();};
      list.SelectedIndexChanged+=(s,e)=>{if(!VisualTheme.IsApplying)copy.Enabled=!fixture&&(list.SelectedItem is DisplayRow||list.SelectedItem is CaptureDisplayRow);};
      capture.Enabled=!fixture;shortcut.Enabled=!fixture;shortcutTimer.Interval=50;shortcutTimer.Tick+=(s,e)=>{if(shortcutControl!=null){shortcutControl.Refresh();if(shortcutControl.Mode!=ShortcutMode.WindowsReplacement){shortcutTimer.Stop();if(rememberShortcut){rememberShortcut=false;bool cleared=ShortcutPreference.Write(false);ShowShortcutStatus();if(!cleared)shortcutStatus.Text+=" Preference could not be cleared.";}else ShowShortcutStatus();}}};capture.CheckedChanged+=(s,e)=>{if(!VisualTheme.IsApplying)Toggle();};shortcut.SelectionChangeCommitted+=(s,e)=>{if(!VisualTheme.IsApplying)Hotkey();};search.TextChanged+=(s,e)=>{if(!VisualTheme.IsApplying)RefreshRows();};category.SelectedIndexChanged+=(s,e)=>{if(!VisualTheme.IsApplying)RefreshRows();};gameFilter.SelectedIndexChanged+=(s,e)=>{if(!VisualTheme.IsApplying)RefreshRows();};dateFilter.SelectedIndexChanged+=(s,e)=>{if(!VisualTheme.IsApplying)RefreshRows();};list.SelectedIndexChanged+=(s,e)=>{if(!VisualTheme.IsApplying)ShowItem();};
      prune.Interval=60000;prune.Tick+=(s,e)=>RefreshRows();prune.Start();captureTimer.Interval=250;captureTimer.Tick+=(s,e)=>{try{int before=captureSources.Sources().Length;captureSources.Pump(DateTime.UtcNow);if(captureSources.Sources().Length!=before)UpdateCaptureGames();else RefreshRows();}catch{status.Text="Recording source status unavailable.";}};if(!fixture)captureTimer.Start();
      hideTimer.Interval=180;hideTimer.Tick+=(s,e)=>{hideTimer.Stop();if(PopupPolicy.ShouldHide(Visible,tray!=null&&tray.Visible,Form.ActiveForm==this,ContainsFocus,ownedMenus.Any(m=>!m.IsDisposed&&m.Visible),modalDepth,closingNow))HideToTray();};
      Resize+=(s,e)=>{if(!closingNow&&WindowState==FormWindowState.Minimized&&tray!=null&&tray.Visible)HideToTray();};Deactivate+=(s,e)=>ScheduleHide();Activated+=(s,e)=>{if(!closingNow)hideTimer.Stop();};
      VisualTheme.Apply(this);
      if(!fixture)Shown+=(s,e)=>{EnsureTray();if(setupTray||ShortcutPreference.Read())EnableRemembered(setupTray||startTray);};
       if(fixture){history.Add(new Item("Text","Fictional meeting notes",null,DateTime.UtcNow),DateTime.UtcNow);history.Add(new Item("Files","fixture://example/document.txt",null,DateTime.UtcNow),DateTime.UtcNow);status.Text="Synthetic test mode. No clipboard access.";RefreshRows();}
    }
    private void WireHeaderDrag(Control header){
      bool dragging=false;Point anchor=Point.Empty,origin=Point.Empty;
      header.MouseDown+=(s,e)=>{if(e.Button!=MouseButtons.Left)return;anchor=header.PointToScreen(e.Location);origin=Location;dragging=true;header.Capture=true;};
      header.MouseMove+=(s,e)=>{if(!dragging||!header.Capture)return;Point p=header.PointToScreen(e.Location);Location=new Point(origin.X+p.X-anchor.X,origin.Y+p.Y-anchor.Y);};
      header.MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Left){dragging=false;header.Capture=false;}};
      header.MouseCaptureChanged+=(s,e)=>{if(!header.Capture)dragging=false;};
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
      if(modalDepth==0&&!ownedMenus.Any(m=>!m.IsDisposed&&m.Visible)){if(keyData==(Keys.Control|Keys.F)){search.Focus();search.SelectAll();return true;}if(keyData==Keys.Escape){Close();return true;}}
      return base.ProcessCmdKey(ref msg,keyData);
    }
    private DialogResult AskOwned(string text,string title){modalDepth++;hideTimer.Stop();try{return MessageBox.Show(this,text,title,MessageBoxButtons.YesNo,MessageBoxIcon.Question);}finally{modalDepth--;if(!closingNow){hideTimer.Stop();if(modalDepth==0&&!ContainsFocus)ScheduleHide();}}}
    private DialogResult ShowOwnedDialog(Form dialog){modalDepth++;hideTimer.Stop();try{return dialog.ShowDialog(this);}finally{modalDepth--;if(!closingNow){hideTimer.Stop();if(modalDepth==0&&!ContainsFocus)ScheduleHide();}}}
    private void ScheduleHide(){if(closingNow)return;hideTimer.Stop();if(!fixture&&Visible&&tray!=null&&tray.Visible&&modalDepth==0)hideTimer.Start();}
    private void TrackMenu(ContextMenuStrip menu){ownedMenus.Add(menu);menu.Opened+=(s,e)=>hideTimer.Stop();menu.Closed+=(s,e)=>ScheduleHide();menu.Disposed+=(s,e)=>ownedMenus.Remove(menu);}
    private Button FilterButton(ComboBox source,string name){
      var button=new CompactButton{Dock=DockStyle.Fill,Margin=new Padding(2),Text=source.SelectedItem==null?name:source.SelectedItem.ToString(),AccessibleName=name};
      var menu=new ContextMenuStrip();TrackMenu(menu);button.ContextMenuStrip=menu;
      source.SelectedIndexChanged+=(s,e)=>{button.Text=source.SelectedItem==null?name:source.SelectedItem.ToString();};
      menu.Opening+=(s,e)=>{while(menu.Items.Count>0){var old=menu.Items[0];menu.Items.RemoveAt(0);old.Dispose();}foreach(object value in source.Items){string selected=value as string;if(selected==null)continue;var item=new ToolStripMenuItem(selected){Checked=String.Equals(source.SelectedItem as string,selected,StringComparison.Ordinal)};item.Click+=(a,b)=>{if(VisualTheme.IsApplying)return;int current=source.Items.IndexOf(selected);if(current>=0)source.SelectedIndex=current;};menu.Items.Add(item);}};
      VisualTheme.ApplyMenu(menu);button.Click+=(s,e)=>menu.Show(button,new Point(0,button.Height));button.Disposed+=(s,e)=>menu.Dispose();return button;
    }
    private void Toggle(){if(fixture)return;if(capture.Checked){seq=Native.GetClipboardSequenceNumber();listening=Native.AddClipboardFormatListener(Handle);if(!listening){capture.Checked=false;status.Text="Capture registration unavailable.";return;}status.Text="Capture active for trusted Windows sources. Session only.";}else{if(listening)Native.RemoveClipboardFormatListener(Handle);listening=false;status.Text="Capture off. Session only.";} }
    private void ShowWindow(){hideTimer.Stop();WindowState=FormWindowState.Normal;Show();Activate();}
    private void HideToTray(){if(tray==null||!tray.Visible)return;hideTimer.Stop();Hide();}
    private void EnsureTray(){
      if(fixture||tray!=null)return;ContextMenuStrip menu=null;Icon glyph=null;NotifyIcon candidate=null;
      try{glyph=ClipboardTrayIcon.Create();menu=new ContextMenuStrip();TrackMenu(menu);menu.Items.Add("Show Bloody Clipboard",null,(s,e)=>ShowWindow());menu.Items.Add("Stop and forget Win+V",null,(s,e)=>ForgetReplacement());menu.Items.Add("Exit Bloody Clipboard",null,(s,e)=>{explicitExit=true;Close();});VisualTheme.ApplyMenu(menu);
        candidate=new NotifyIcon{Icon=glyph,Text="Bloody Clipboard",ContextMenuStrip=menu};candidate.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)ShowWindow();};candidate.Visible=true;trayGlyph=glyph;tray=candidate;
      }catch{if(candidate!=null)candidate.Dispose();if(menu!=null)menu.Dispose();if(glyph!=null)glyph.Dispose();MinimizeBox=false;status.Text="Tray unavailable. Keep this window open or use Exit from More options.";}
    }
    private void RemoveTray(){hideTimer.Stop();if(tray!=null){tray.Visible=false;var menu=tray.ContextMenuStrip;tray.Dispose();tray=null;if(menu!=null)menu.Dispose();}if(trayGlyph!=null){trayGlyph.Dispose();trayGlyph=null;}}
    private void ForgetReplacement(){bool saved=ShortcutPreference.Write(false);rememberShortcut=false;shortcutTimer.Stop();bool stopped=shortcutControl==null||shortcutControl.Select(ShortcutMode.Off,true);ShowShortcutStatus();if(!saved)shortcutStatus.Text="Shortcut preference could not be cleared. Inspect settings before restarting.";if(!stopped)shortcutStatus.Text="Shortcut cleanup unconfirmed. Exit normally; no restart.";}
    private void EnableRemembered(bool hide){if(fixture)return;if(shortcutControl==null)shortcutControl=new ProductShortcut(new NativeShortcutPort(Handle));shortcutTimer.Stop();bool accepted=shortcutControl.Select(ShortcutMode.WindowsReplacement,true);ShowShortcutStatus();
      if(!accepted){rememberShortcut=false;bool cleared=ShortcutPreference.Write(false);shortcutStatus.Text=shortcutControl.Mode==ShortcutMode.Held?"Shortcut startup cleanup unconfirmed; exit normally.": "Win+V replacement unavailable; no fallback.";if(!cleared)shortcutStatus.Text+=" Preference could not be cleared.";return;}
      shortcutTimer.Start();rememberShortcut=ShortcutPreference.Write(true);if(!rememberShortcut){shortcutStatus.Text="Win+V enabled for this session only. Preference could not be saved.";return;}EnsureTray();shortcutStatus.Text=tray==null?"Win+V remembered; tray unavailable.":"Win+V remembered. Physical delivery unverified.";if(hide)HideToTray();
    }
    private void ShowShortcutStatus(){
      var mode=shortcutControl==null?ShortcutMode.Off:shortcutControl.Mode;
      if(mode==ShortcutMode.Held){shortcutStatus.Text="Shortcut cleanup or registration unconfirmed. No new shortcut admitted; exit normally.";shortcut.Enabled=false;return;}
      shortcutChanging=true;try{shortcut.SelectedIndex=(int)mode;}finally{shortcutChanging=false;}
      shortcutStatus.Text=mode==ShortcutMode.WindowsReplacement?"Win+V replacement enabled for this session in supported foreground apps only; physical delivery unverified.":mode==ShortcutMode.WindowsNative?"Windows Win+V registration accepted.":mode==ShortcutMode.Alternate?"Ctrl+Shift+V registered.":"Shortcut off.";
    }
    private void Hotkey(){if(fixture||shortcutChanging||shortcut.SelectedIndex<0)return;
      var requested=(ShortcutMode)shortcut.SelectedIndex;
      if(requested==ShortcutMode.WindowsReplacement&&AskOwned("Enable the narrow Win+V replacement for this session? Only supported normal desktop foreground apps qualify. Other input is not recorded or remapped; secure or elevated desktops remain excluded. Windows may reserve or remove hooks. Select Shortcut off to disable.","Win+V replacement")!=DialogResult.Yes){ShowShortcutStatus();return;}
      if(shortcutControl==null)shortcutControl=new ProductShortcut(new NativeShortcutPort(Handle));
      shortcutTimer.Stop();bool accepted=shortcutControl.Select(requested,true);ShowShortcutStatus();
      if(requested!=ShortcutMode.WindowsReplacement){rememberShortcut=false;bool cleared=ShortcutPreference.Write(false);if(!cleared)shortcutStatus.Text="Shortcut preference could not be cleared. Inspect before restarting.";}
      if(shortcutControl.Mode==ShortcutMode.WindowsReplacement)shortcutTimer.Start();
      if(!accepted&&shortcutControl.Mode==ShortcutMode.Off)shortcutStatus.Text=requested==ShortcutMode.WindowsNative?"Windows Win+V registration unavailable. No fallback selected.":requested==ShortcutMode.WindowsReplacement?"Win+V replacement unavailable. No fallback selected.":"Shortcut unavailable. No fallback selected.";
    }
    private void CopySelected(){if(fixture)return;var row=list.SelectedItem as DisplayRow;var recording=list.SelectedItem as CaptureDisplayRow;Item selected=row==null?null:row.Value;if(recording!=null){string path=captureSources.ResolveCurrentPath(recording);if(path==null){status.Text="Recording reference held; no copy.";return;}selected=new Item("Files",path,null,DateTime.UtcNow);}if(selected==null)return;try{var result=Native.CopyPrivate(Handle,selected);status.Text=result==Native.CopyOutcome.Copied?"Selected item copied with Windows history/cloud exclusion markers. No automatic paste.":result==Native.CopyOutcome.Uncertain?"Clipboard outcome uncertain; clipboard may have changed. Inspect before retrying.":"Clipboard copy unavailable; no data submitted.";}catch{status.Text="Clipboard outcome uncertain. Inspect before retrying.";}}
    private void Settings(){using(var f=new Form{Text="Session settings",Size=new Size(350,275),StartPosition=FormStartPosition.CenterParent,BackColor=bg,ForeColor=fg,Font=Font,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){var table=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=6,Padding=new Padding(12)};table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,70));table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,30));f.Controls.Add(table);string[] labels={"Retention days","Maximum items","Maximum images","Maximum memory MiB"};int[] vals={history.Days,history.MaxEntries,history.MaxImages,history.MaxBytes/(1024*1024)},mins={1,1,0,1},maxs={30,1000,500,64};var nums=new NumericUpDown[4];for(int i=0;i<4;i++){table.Controls.Add(new Label{Text=labels[i],AutoSize=true},0,i);nums[i]=new NumericUpDown{Minimum=mins[i],Maximum=maxs[i],Value=vals[i],Dock=DockStyle.Fill};table.Controls.Add(nums[i],1,i);}var note=new Label{Text="Session only. History clears on exit.",AutoSize=true};table.Controls.Add(note,0,4);table.SetColumnSpan(note,2);var ok=new Button{Text="Apply",DialogResult=DialogResult.OK};table.Controls.Add(ok,1,5);f.AcceptButton=ok;VisualTheme.Apply(f);if(ShowOwnedDialog(f)==DialogResult.OK){if(nums[2].Value>nums[1].Value){status.Text="Image limit cannot exceed item limit.";return;}history.Days=(int)nums[0].Value;history.MaxEntries=(int)nums[1].Value;history.MaxImages=(int)nums[2].Value;history.MaxBytes=(int)nums[3].Value*1024*1024;RefreshRows();status.Text="Session settings applied.";}}}
    private sealed class DisplayRow {internal readonly Item Value;internal DisplayRow(Item i){Value=i;}public override string ToString(){return Value.Kind+"  |  "+Value.Summary.Replace("\r"," ").Replace("\n"," ");}}
    private static string RowKey(object value){var heading=value as HistoryHeading;if(heading!=null)return "heading:"+heading.Title;var clipboard=value as DisplayRow;if(clipboard!=null)return "clip:"+clipboard.Value.Kind+":"+clipboard.Value.Key;var capture=value as CaptureDisplayRow;return capture==null?"":capture.Key;}
    private void UpdateCaptureGames(){string old=gameFilter.SelectedItem as string;gameFilter.BeginUpdate();gameFilter.Items.Clear();gameFilter.Items.Add("All games");foreach(string name in captureSources.Sources().Select(x=>x.Grant.Game).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>x,StringComparer.OrdinalIgnoreCase))gameFilter.Items.Add(name);gameFilter.SelectedIndex=Math.Max(0,gameFilter.Items.IndexOf(old));gameFilter.EndUpdate();RefreshRows();}
    internal static string CompactNotice(string text){
      if(text.StartsWith("Selected item copied",StringComparison.Ordinal))return "Copied";
      if(text.StartsWith("Clipboard outcome uncertain",StringComparison.Ordinal))return "Check clipboard";
      if(text.StartsWith("Clipboard copy unavailable",StringComparison.Ordinal)||text.StartsWith("Recording reference held",StringComparison.Ordinal))return "Copy unavailable";
      if(text.StartsWith("Capture registration unavailable",StringComparison.Ordinal)||text.StartsWith("Capture unavailable",StringComparison.Ordinal))return "Capture unavailable";
      if(text.StartsWith("Recording source status unavailable",StringComparison.Ordinal))return "Check sources";
      if(text.StartsWith("Tray unavailable",StringComparison.Ordinal))return "Tray unavailable";
      if(text.StartsWith("Image limit cannot",StringComparison.Ordinal))return "Check image limit";
      if(text.StartsWith("Session settings applied",StringComparison.Ordinal))return "Settings saved";
      return "";
    }
    private void UpdateCount(){itemCount.Text=visibleCount.ToString()+" item"+(visibleCount==1?"":"s")+(compactNotice.Length==0?"":" · "+compactNotice);itemCount.AccessibleDescription=itemCount.Text;}
    internal static string MediaGroup(CaptureProvider provider,string kind){
      if(provider==CaptureProvider.Steam)return kind=="Screenshot"?"Steam screenshots":kind=="Video reference"?"Steam recordings":null;
      if(provider==CaptureProvider.Medal)return kind=="Screenshot"?"Medal screenshots":kind=="Video reference"?"Medal recordings":null;
      return null;
    }
    internal static List<object> MediaRows(IEnumerable<CaptureDisplayRow> rows,string category,bool overview=true){
      var result=new List<object>();var seen=new HashSet<string>(StringComparer.Ordinal);var ordered=rows.Where(x=>x!=null&&x.Reference!=null&&!x.Reference.Held&&!x.Reference.Missing)
        .OrderByDescending(x=>x.Reference.FileModified).ThenBy(x=>x.Key,StringComparer.Ordinal).Where(x=>seen.Add(x.Key)).ToArray();
      string[] groups=category=="All"?(overview?new[]{"Steam screenshots","Steam recordings","Medal recordings"}:new[]{"Steam screenshots","Steam recordings","Medal recordings","Medal screenshots"}):category=="Steam"?new[]{"Steam screenshots","Steam recordings"}:category=="Medal"?new[]{"Medal recordings","Medal screenshots"}:new string[0];
      foreach(string group in groups){
        var found=ordered.Where(x=>MediaGroup(x.Reference.Provider,x.Reference.Kind)==group).ToArray();
        if(found.Length==0)continue;
        result.Add(new HistoryHeading(category=="All"&&overview?"Recent "+group:group));
        result.AddRange(found.Take(category=="All"&&overview?1:1000).Cast<object>());
      }
      return result;
    }
    private void RefreshRows(){
      if(category.SelectedItem==null||gameFilter.SelectedItem==null||dateFilter.SelectedItem==null)return;
      DateTime now=DateTime.UtcNow,since=dateFilter.SelectedIndex==1?DateTime.Now.Date.ToUniversalTime():dateFilter.SelectedIndex==2?now.AddDays(-7):DateTime.SpecifyKind(DateTime.MinValue,DateTimeKind.Utc);
      string kind=category.SelectedItem.ToString(),game=gameFilter.SelectedIndex==0?"":gameFilter.SelectedItem.ToString(),query=search.Text;
      // All shows a bounded recent overview; explicit Steam/Medal filters retain the full existing provider projection.
      var rows=MediaRows(captureSources.Find(kind,game,query,since),kind,query.Length==0&&game==""&&dateFilter.SelectedIndex==0);
      if(game==""&&(kind=="All"||kind=="Text"||kind=="Images"||kind=="Files")){
        var ordinary=history.Find(kind,query,now).Where(x=>x.Created>=since).Select(x=>new DisplayRow(x)).ToArray();
        if(ordinary.Length>0){rows.Add(new HistoryHeading("Clipboard history"));rows.AddRange(ordinary.Cast<object>());}
      }
      visibleCount=rows.Count(x=>!(x is HistoryHeading));UpdateCount();
      string signature=String.Join("\n",rows.Select(x=>{var c=x as CaptureDisplayRow;return RowKey(x)+(c==null?"":":"+c.Reference.Name+":"+c.Reference.FileModified.Ticks+":"+c.Reference.OriginalBytes);}).ToArray());
      if(signature==lastRows)return;lastRows=signature;string selected=RowKey(list.SelectedItem);list.BeginUpdate();try{list.Items.Clear();foreach(var i in rows)list.Items.Add(i);}finally{list.EndUpdate();}
      int target=-1;for(int i=0;i<list.Items.Count;i++)if(!(list.Items[i] is HistoryHeading)&&RowKey(list.Items[i])==selected){target=i;break;}
      if(target<0)for(int i=0;i<list.Items.Count;i++)if(!(list.Items[i] is HistoryHeading)){target=i;break;}
      if(target>=0)list.SelectedIndex=target;else ShowItem();
    }
    private void ShowItem(){if(picture.Image!=null){picture.Image.Dispose();picture.Image=null;}var captureRow=list.SelectedItem as CaptureDisplayRow;if(captureRow!=null){var c=captureRow.Reference;string path=captureSources.ResolveCurrentPath(captureRow);detail.Text=path==null?"Reference held; metadata unavailable.":c.Provider+" · "+c.Game+"\r\n"+c.Kind+" · "+c.OriginalBytes+" bytes\r\nFile modified (UTC): "+c.FileModified.ToString("u")+"\r\n"+path+"\r\nMetadata reference only; provider completion unverified.";return;}var row=list.SelectedItem as DisplayRow;detail.Text=row==null?"":row.Value.Kind=="Images"?"Bitmap image · "+row.Value.Size+" bytes":row.Value.Text;if(row!=null&&row.Value.Bytes!=null){try{using(var m=new MemoryStream(row.Value.Bytes))using(var im=Image.FromStream(m))picture.Image=new Bitmap(im);}catch{detail.Text="Image preview unavailable.";}}}
    protected override void WndProc(ref Message m){if(!fixture&&m.Msg==Native.WM_CLIPBOARDUPDATE&&listening){uint current=Native.GetClipboardSequenceNumber();if(current!=seq){seq=current;try{var i=Native.Capture(Handle,current,Native.GetClipboardOwner(),DateTime.UtcNow);if(i!=null){history.Add(i,DateTime.UtcNow);RefreshRows();}}catch{status.Text="Capture unavailable for this item.";}}}else if(!fixture&&shortcutControl!=null&&((m.Msg==Native.WM_HOTKEY&&shortcutControl.NativeNotice(m.WParam.ToInt32()))||(m.Msg==NarrowWinV.NotifyMessage&&m.LParam==IntPtr.Zero&&shortcutControl.ReplacementNotice(m.WParam.ToInt64())))){ShowWindow();}base.WndProc(ref m);}
    protected override void OnHandleDestroyed(EventArgs e){
      if(!fixture&&!closingNow&&shortcutControl!=null){shortcutTimer.Stop();bool stopped=shortcutControl.InvalidateOwner();rememberShortcut=false;bool cleared=ShortcutPreference.Write(false);if(stopped)shortcutControl=null;shortcutStatus.Text=stopped?"Window identity changed. Shortcut off; select again.":"Window identity changed; shortcut cleanup unconfirmed. Exit normally.";if(!cleared)shortcutStatus.Text+=" Preference could not be cleared.";if(!stopped)shortcut.Enabled=false;}
      base.OnHandleDestroyed(e);
    }
    protected override void OnFormClosing(FormClosingEventArgs e){if(!fixture&&!explicitExit&&e.CloseReason==CloseReason.UserClosing&&tray!=null&&tray.Visible){e.Cancel=true;HideToTray();return;}closingNow=true;RemoveTray();hideTimer.Dispose();if(listening){Native.RemoveClipboardFormatListener(Handle);listening=false;}shortcutTimer.Stop();shortcutTimer.Dispose();if(shortcutControl!=null&&!shortcutControl.Select(ShortcutMode.Off,true)){ShortcutPreference.Write(false);shortcutStatus.Text="Shortcut cleanup unconfirmed; closing process normally.";}prune.Stop();captureTimer.Stop();captureTimer.Dispose();captureSources.Dispose();history.Clear();if(picture.Image!=null){picture.Image.Dispose();picture.Image=null;}base.OnFormClosing(e);}
  }
  internal static class Program {
    [STAThread] static int Main(string[] args){if(args.Length==1&&args[0]=="--self-test")return SelfTest();bool synthetic=args.Length==1&&args[0]=="--fixture",setup=args.Length==1&&args[0]=="--enable-winv-tray",startTray=args.Length==1&&args[0]=="--tray";if(args.Length!=0&&!synthetic&&!setup&&!startTray)return 2;
      Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
      if(synthetic){Application.Run(new MainForm(true));return 0;}
      bool newInstance;using(var mutex=new System.Threading.Mutex(true,@"Local\BloodyClipboard.UserSession",out newInstance)){if(!newInstance)return 3;try{Application.Run(new MainForm(false,setup,startTray));return 0;}finally{mutex.ReleaseMutex();}}
    }
    static int SelfTest(){int n=0;Action<bool> check=(ok)=>{if(!ok)throw new Exception("Fixture assertion "+n);n++;};var now=DateTime.UtcNow;var h=new History();check(h.Add(new Item("Text","fictional",null,now),now));check(h.Find("All","fiction",now).Count==1);check(h.Add(new Item("Text","fictional",null,now),now)&&h.Find("All","",now).Count==1);check(!h.Add(new Item("Text","old",null,now.AddDays(-2)),now));check(h.Find("Files","",now).Count==0);h.MaxEntries=1;h.Add(new Item("Files","fixture://doc",null,now),now);check(h.Find("All","",now).Count==1);check(Native.DecodeText(new byte[]{65,0,0,0})=="A");check(Native.DecodeText(new byte[]{65,0})==null);check(!Native.AllowedFormat(0xc001,"ExcludeClipboardContentFromMonitorProcessing"));check(!Native.AllowedFormat(0xc001,"unknown"));check(Native.AllowedFormat(0xc001,"CanIncludeInClipboardHistory"));check(Native.TrustedPath(@"C:\Windows\System32\notepad.exe",@"C:\Windows",@"C:\Program Files"));check(!Native.TrustedPath(@"C:\Users\example\notepad.exe",@"C:\Windows",@"C:\Program Files"));byte[] dib=new byte[44];Buffer.BlockCopy(BitConverter.GetBytes(40),0,dib,0,4);Buffer.BlockCopy(BitConverter.GetBytes(1),0,dib,4,4);Buffer.BlockCopy(BitConverter.GetBytes(1),0,dib,8,4);dib[12]=1;dib[14]=24;check(Native.DibToBmp(dib).Length==58);dib[14]=1;check(Native.DibToBmp(dib)==null);h.Clear();check(h.Find("All","",now).Count==0);check(Native.DecodeDrop(new byte[0])==null);check(Native.DecodeDrop(new byte[19])==null);byte[] names=Encoding.Unicode.GetBytes(@"C:\fictional\a.txt"+"\0\0");byte[] drop=new byte[20+names.Length];Buffer.BlockCopy(BitConverter.GetBytes(20),0,drop,0,4);drop[16]=1;Buffer.BlockCopy(names,0,drop,20,names.Length);check(Native.DecodeDrop(drop)==@"C:\fictional\a.txt");drop[0]=19;check(Native.DecodeDrop(drop)==null);drop[0]=20;drop[16]=0;check(Native.DecodeDrop(drop)==null);drop[16]=1;drop[drop.Length-2]=65;check(Native.DecodeDrop(drop)==null);var copy=Native.CopyPayload(new Item("Text","fictional",null,now));check(copy.Length==4&&copy.Take(3).All(x=>x.Length==4&&x.All(y=>y==0)));check(Native.DecodeText(copy[3])=="fictional");check(Native.CopyPayload(new Item("Text","bad\0text",null,now))==null);check(Native.CopyPayload(new Item("Steam","fictional",null,now))==null);check(VisualTheme.ColorRef(Color.FromArgb(1,2,3))==0x030201);check(VisualTheme.ColorRef(VisualTheme.Background)==0x202020);check(VisualTheme.Contrast(VisualTheme.Foreground,VisualTheme.Background)>=4.5);check(VisualTheme.Contrast(VisualTheme.Foreground,VisualTheme.Surface)>=4.5);check(VisualTheme.Contrast(VisualTheme.Foreground,VisualTheme.Selection)>=4.5);check(VisualTheme.Contrast(VisualTheme.Muted,VisualTheme.ControlSurface)>=4.5);check(VisualTheme.Contrast(VisualTheme.Accent,VisualTheme.Background)>=4.5);check(MainForm.CompactNotice("Win+V replacement remembered; tray resident.")=="");check(MainForm.CompactNotice("Capture active for trusted Windows sources. Session only.")=="");check(MainForm.CompactNotice("Selected item copied with Windows history/cloud exclusion markers.")=="Copied");check(MainForm.CompactNotice("Clipboard outcome uncertain.")=="Check clipboard");check(MainForm.MediaGroup(CaptureProvider.Steam,"Screenshot")=="Steam screenshots");check(MainForm.MediaGroup(CaptureProvider.Steam,"Video reference")=="Steam recordings");check(MainForm.MediaGroup(CaptureProvider.Medal,"Video reference")=="Medal recordings");check(MainForm.MediaGroup(CaptureProvider.Medal,"Screenshot")=="Medal screenshots");check(MainForm.MediaGroup((CaptureProvider)99,"Screenshot")==null);check(MainForm.MediaGroup(CaptureProvider.Steam,"unknown")==null);
      var sg=new CaptureGrant(CaptureProvider.Steam,@"X:\Fictional","Game",1,true);var mg=new CaptureGrant(CaptureProvider.Medal,@"Y:\Fictional","Game",1,true);
      Func<CaptureGrant,string,string,int,int,CaptureDisplayRow> fiction=(g,name,id,age,source)=>new CaptureDisplayRow(source,new CaptureReference(g,new FileMeta(name,id,12,now.AddSeconds(-age),now.AddDays(-1)),now,false));
      var si=fiction(sg,"first.png","s1",10,1);var sj=fiction(sg,"new.png","s2",1,1);var sv=fiction(sg,"video.mp4","s3",5,1);var mv=fiction(mg,"clip.mov","m1",5,2);var mi=fiction(mg,"shot.png","m2",5,2);
      var sample=new[]{si,sj,sj,sv,mv,mi};var top=MainForm.MediaRows(sample,"All");check(top.Count==6&&top[0] is HistoryHeading&&Object.ReferenceEquals(top[1],sj)&&Object.ReferenceEquals(top[3],sv)&&Object.ReferenceEquals(top[5],mv));check(MainForm.MediaRows(sample,"Steam").OfType<CaptureDisplayRow>().Count()==3);check(MainForm.MediaRows(sample,"Medal").OfType<CaptureDisplayRow>().Count()==2);check(MainForm.MediaRows(sample,"Text").Count==0);check(MainForm.MediaRows(sample,"All",false).OfType<CaptureDisplayRow>().Count()==5);check(MainForm.MediaRows(new CaptureDisplayRow[0],"All").Count==0);check(MainForm.MediaRows(new[]{new CaptureDisplayRow(1,new CaptureReference(si.Reference,false,true,now))},"All").Count==0);
      check(PopupPolicy.ShouldHide(true,true,false,false,false,0,false));check(!PopupPolicy.ShouldHide(false,true,false,false,false,0,false));check(!PopupPolicy.ShouldHide(true,false,false,false,false,0,false));check(!PopupPolicy.ShouldHide(true,true,true,false,false,0,false));check(!PopupPolicy.ShouldHide(true,true,false,true,false,0,false));check(!PopupPolicy.ShouldHide(true,true,false,false,true,0,false));check(!PopupPolicy.ShouldHide(true,true,false,false,false,1,false));check(!PopupPolicy.ShouldHide(true,true,false,false,false,0,true));check(MainForm.CompactNotice("Tray unavailable. Keep this window open.")=="Tray unavailable");
      Console.WriteLine("PASS "+n+" synthetic controls; no clipboard, hook or install");return 0;}
  }
}
