using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
class TrayCheck {
 [StructLayout(LayoutKind.Sequential)] struct Id {public int size;public IntPtr hwnd;public uint id;public Guid guid;}
 [StructLayout(LayoutKind.Sequential)] struct Rect { public int x,y,right,bottom; }
 [DllImport("shell32.dll")]static extern int Shell_NotifyIconGetRect(ref Id id,out Rect rect);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int RegisterWindowMessage(string name);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
 [STAThread]static int Main(string[] args){
  if(args.Length>0)return DesktopTray.Reveal()?0:2;
  int restored=0;
  using(var icon=Icon.ExtractAssociatedIcon("Release/柿间.exe"))using(var b=icon.ToBitmap()){
   int pixels=0;for(int i=0;i<b.Width;i++)for(int j=0;j<b.Height;j++)if(b.GetPixel(i,j).A>50)pixels++;
   Console.WriteLine("Icon pixels: "+pixels);if(pixels<30)return 3;
   using(var tray=new DesktopTray(icon,new ContextMenuStrip(),delegate{restored++;})){
    bool ok=tray.Ensure();Console.WriteLine("Shell registration: "+ok);
    Id id=new Id{size=Marshal.SizeOf(typeof(Id)),hwnd=tray.Handle,id=1};Rect rect;
    int hr=Shell_NotifyIconGetRect(ref id,out rect);Console.WriteLine("Shell rect HRESULT: "+hr+" size "+(rect.right-rect.x)+"x"+(rect.bottom-rect.y));
    PostMessage(tray.Handle,RegisterWindowMessage("TaskbarCreated"),IntPtr.Zero,IntPtr.Zero);Application.DoEvents();
    using(var p=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"reopen"){UseShellExecute=false,CreateNoWindow=true})){
     var sw=Stopwatch.StartNew();while((restored==0||!p.HasExited)&&sw.ElapsedMilliseconds<4000){Application.DoEvents();System.Threading.Thread.Sleep(10);}
     Console.WriteLine("Second process restore count: "+restored);if(restored!=1)return 4;
    }
    PostMessage(tray.Handle,0x8001,(IntPtr)1,(IntPtr)0x202);Application.DoEvents();
    Console.WriteLine("After click callback: "+restored);if(restored!=2)return 5;
    if(!ok||!tray.Ensure())return 6;
   }
  }return 0;
 }
}
