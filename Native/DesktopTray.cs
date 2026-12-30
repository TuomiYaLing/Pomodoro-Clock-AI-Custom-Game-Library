using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// An independent top-level message window survives hiding or recreating either form.
sealed class DesktopTray : NativeWindow, IDisposable {
 const string Caption="Shijian.Clock.Tray.63EC0BE7-0A4A-49D4-9577-6D67D098D05F";
 const int Callback=0x8001, Reopen=0x8002;
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Data {
  public int size;public IntPtr window;public uint id,flags,msg;public IntPtr icon;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string tip;
  public uint state,mask;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string info;
  public uint timeout;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)]public string title;
  public uint infoFlags;public Guid guid;public IntPtr balloon;
 }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool Shell_NotifyIcon(uint action,ref Data data);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int RegisterWindowMessage(string name);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string type,string title);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr hwnd);
 readonly int taskbar=RegisterWindowMessage("TaskbarCreated");
 readonly ContextMenuStrip menu;readonly Action restore;readonly Icon icon;
 bool disposed,registered;string text="柿间 · 番茄时钟";
 public DesktopTray(Icon source,ContextMenuStrip items,Action show){
  menu=items;restore=show;icon=new Icon(source??SystemIcons.Application,SystemInformation.SmallIconSize);
  CreateHandle(new CreateParams{Caption=Caption,ExStyle=0x80,Style=unchecked((int)0x80000000)});
  Ensure();
 }
 public static bool Reveal(){
  for(int i=0;i<15;i++){
   var h=FindWindow(null,Caption);if(h!=IntPtr.Zero)return PostMessage(h,Reopen,IntPtr.Zero,IntPtr.Zero);
   System.Threading.Thread.Sleep(80);
  }return false;
 }
 Data Payload(){return new Data{size=Marshal.SizeOf(typeof(Data)),window=Handle,id=1,flags=7,msg=Callback,icon=icon.Handle,tip=text};}
 public bool Ensure(){
  if(disposed)return false;
  var d=Payload();
  // NIM_MODIFY verifies the shell still knows the icon even when Explorer restarted.
  if(registered&&Shell_NotifyIcon(1,ref d))return true;
  registered=Shell_NotifyIcon(0,ref d);
  if(!registered){DebugLog(d.size,Marshal.GetLastWin32Error());registered=Shell_NotifyIcon(1,ref d);}
  return registered;
 }
 [System.Diagnostics.Conditional("TRAY_TEST")]static void DebugLog(int size,int error){Console.WriteLine("Shell add size={0}, error={1}, taskbar={2}",size,error,FindWindow("Shell_TrayWnd",null));}
 public string Text{set{if(value!=text){text=value;Ensure();}}}
 public void Hint(){var d=Payload();d.flags=16;d.infoFlags=1;d.title="柿间";d.info="点击托盘图标或再次打开柿间即可恢复。图标也可能在 ^ 中。";Shell_NotifyIcon(1,ref d);}
 protected override void WndProc(ref Message m){
  if(!disposed){
   if(taskbar!=0&&m.Msg==taskbar){registered=false;Ensure();return;}
   if(m.Msg==Reopen){restore();return;}
   if(m.Msg==Callback&&m.WParam.ToInt64()==1){
    switch((int)m.LParam.ToInt64()){
     case 0x202:case 0x405:case 0x400:case 0x401:restore();break;
     case 0x205:case 0x7b:SetForegroundWindow(Handle);menu.Show(Cursor.Position);break;
    }return;
   }
  }
  base.WndProc(ref m);
 }
 public void Dispose(){if(disposed)return;disposed=true;var d=Payload();Shell_NotifyIcon(2,ref d);DestroyHandle();icon.Dispose();menu.Dispose();}
}
