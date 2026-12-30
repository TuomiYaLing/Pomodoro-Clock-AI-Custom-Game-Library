using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

// The DLL never receives media metadata, web credentials, handles, or executable paths.
sealed class MusicTools : IDisposable {
 public static DesktopPlayback Desktop;
 readonly bool syncAllowed;
 public MusicTools(bool allowDesktop=false){syncAllowed=allowDesktop;}
 public static bool Permission(string s){
#if MUSIC_BUILD
  return s=="system.media"||s=="music.web"||s=="system.desktop";
#else
  return false;
#endif
 }
 public static bool Allowed(PluginRuntime.Manifest m,string ev,string id){
  if(ev!="action"||!m.Allows("window"))return false;
  if(id=="sessions")return m.Allows("system.media");
  if(id=="follow"||id=="local")return m.Allows("system.media")&&m.Allows("system.desktop");
  if(id=="webfollow"||id=="weblocal")return m.Allows("music.web")&&m.Allows("system.desktop");
  return m.Allows("music.web")&&(id=="netease"||id=="qq"||id=="kugou");
 }
#if MUSIC_BUILD
 MediaConsole console;
  Process browser;
  OnlineBridge web;
#endif
 public void Notify(string ev){
#if MUSIC_BUILD
  if(console!=null&&!console.IsDisposed)console.ClockEvent(ev);
#endif
 }
 public void Open(string id){
#if MUSIC_BUILD
  try{
    if(id=="webfollow"||id=="weblocal"){
     if(web==null||!web.Alive){MessageBox.Show("请先选择音乐平台，打开内置网页。","柿间");return;}
     if(id=="webfollow")web.Attach();else web.Detach();return;
    }
    if(id=="sessions"||id=="follow"||id=="local"){
     if(id=="local"){if(console!=null&&!console.IsDisposed)console.Synchronize(false);return;}
     if(console==null||console.IsDisposed)console=new MediaConsole(syncAllowed?Desktop:null);
     if(syncAllowed)console.Synchronize(true);
     if(id=="follow")return;
    console.Show();console.WindowState=FormWindowState.Normal;console.Activate();return;
   }
   if(browser!=null&&!browser.HasExited){MessageBox.Show("已有在线音乐窗口。请先关闭它再切换平台，避免双重播放。","柿间");return;}
    if(web!=null){web.Dispose();web=null;browser=null;}
    if(browser!=null){browser.Dispose();browser=null;}
    string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"SDK","Web");
    if(syncAllowed&&Desktop!=null){
     if(web!=null)web.Dispose();web=new OnlineBridge(Desktop);browser=web.Start(dir,id);return;
    }
   browser=Process.Start(new ProcessStartInfo(Path.Combine(dir,"MusicWeb.exe"),id){WorkingDirectory=dir,UseShellExecute=false});
  }catch(Exception e){MessageBox.Show("无法打开音乐工具："+e.Message,"柿间");}
#endif
 }
 public void Dispose(){
#if MUSIC_BUILD
  if(console!=null)console.Dispose();
  if(web!=null){web.Dispose();web=null;browser=null;}
  if(browser!=null){try{if(!browser.HasExited)browser.CloseMainWindow();}catch(InvalidOperationException){}finally{browser.Dispose();}}
#endif
 }
}
