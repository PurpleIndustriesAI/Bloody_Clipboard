using System;
using System.Drawing;
using System.Windows.Forms;
namespace BloodyClipboard {
 internal sealed class HookQualificationForm:Form {
   private NarrowWinV helper;private bool cleanupHeld;private int accepted;private readonly Label status=new Label();private readonly Timer timer=new Timer();
   internal HookQualificationForm(){Text="Bloody Clipboard Win+V qualification";Width=510;Height=240;StartPosition=FormStartPosition.CenterScreen;var stack=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(12)};Controls.Add(stack);stack.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(460,0),Text="Synthetic qualification only. No clipboard access. The explicitly requested remap is limited to a trusted ordinary Windows foreground."});var enable=new Button{Text="Enable test remap",AutoSize=true};var disable=new Button{Text="Disable test remap",AutoSize=true};stack.Controls.Add(enable);stack.Controls.Add(disable);status.AutoSize=true;status.MaximumSize=new Size(460,0);status.Text="Off. No hook registered.";stack.Controls.Add(status);timer.Interval=100;timer.Tick+=(s,e)=>{if(helper!=null)helper.RefreshPermit();};enable.Click+=(s,e)=>{if(helper!=null)return;var h=new NarrowWinV(Handle);HookStartResult started=h.Start();if(started!=HookStartResult.Active){if(started==HookStartResult.UnavailableClean)status.Text="Remap unavailable; no test activation.";else{helper=h;cleanupHeld=true;status.Text="Remap cleanup unconfirmed. Do not enable or retry.";}return;}helper=h;timer.Start();status.Text="Test requested. Press Win+V in a trusted ordinary foreground. Receipt count: "+accepted;};disable.Click+=(s,e)=>Stop(); }
   private bool Stop(){timer.Stop();if(cleanupHeld)return false;if(helper!=null){if(!helper.Stop()){cleanupHeld=true;status.Text="Remap cleanup unconfirmed. Test forwarding disabled; native unregistration not verified.";return false;}helper=null;}status.Text="Remap off. Receipt count: "+accepted;return true;}
   protected override void WndProc(ref Message m){if(!cleanupHeld&&m.Msg==NarrowWinV.NotifyMessage&&helper!=null&&helper.AcceptNotice(m.WParam.ToInt64())){accepted++;status.Text="Verified local test notice. Count: "+accepted;Show();WindowState=FormWindowState.Normal;Activate();}base.WndProc(ref m);}
   protected override void OnFormClosing(FormClosingEventArgs e){if(!Stop()&&MessageBox.Show(this,"Native cleanup is unconfirmed. Close the isolated test process anyway?","Remap cleanup unconfirmed",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes){e.Cancel=true;return;}base.OnFormClosing(e);}
 }
 internal static class HookQualification {
   [STAThread] public static int Main(string[] args){if(args.Length!=0)return 2;Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new HookQualificationForm());return 0;}
 }
}
