using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;
class FullTrayCheck {
 [StructLayout(LayoutKind.Sequential)]struct Id {public int size;public IntPtr hwnd;public uint id;public Guid guid;}
 [StructLayout(LayoutKind.Sequential)]struct Rect {public int x,y,right,bottom;}
 [DllImport("shell32.dll")]static extern int Shell_NotifyIconGetRect(ref Id id,out Rect rect);
 const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
 static object Get(object o,string k){return o.GetType().GetField(k,Flags).GetValue(o);}
 static void Call(object o,string k){o.GetType().GetMethod(k,Flags).Invoke(o,null);}
 [STAThread]static int Main(){
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  string root=AppDomain.CurrentDomain.BaseDirectory;
  if(!Path.GetFileName(root.TrimEnd('\\')).StartsWith("ShijianQA-")||Directory.Exists(Path.Combine(root,"Saves")))return 10;
  string exe=Path.Combine(root,"柿间.exe");var assembly=Assembly.LoadFrom(exe);bool fresh;
  using(var mutex=new Mutex(true,"Local\\ShijianClockDesktop",out fresh)){
   if(!fresh)return 11;
   Directory.CreateDirectory(Path.Combine(root,"Imports"));
   var app=Activator.CreateInstance(assembly.GetType("Desk"),true);
   try{
    Application.DoEvents();var form=(Form)Get(app,"settings");var tray=(NativeWindow)Get(app,"tray");
    var id=new Id{size=Marshal.SizeOf(typeof(Id)),hwnd=tray.Handle,id=1};Rect r;
    if(Shell_NotifyIconGetRect(ref id,out r)!=0)return 12;
    Console.WriteLine("Application: "+assembly.GetName().Version+"; shell icon: "+(r.right-r.x)+"x"+(r.bottom-r.y));
    var config=Get(app,"c");config.GetType().GetField("closeMode").SetValue(config,1);
    Call(app,"Ask");Application.DoEvents();if(form.Visible||!(bool)Get(app,"hidden")||Shell_NotifyIconGetRect(ref id,out r)!=0)return 13;
    Console.WriteLine("Settings hidden, shell registration retained");
    using(var second=Process.Start(new ProcessStartInfo(exe){UseShellExecute=true})){
     var sw=Stopwatch.StartNew();while(sw.ElapsedMilliseconds<5000&&(!form.Visible||!second.HasExited)){Application.DoEvents();Thread.Sleep(10);}
     if(!form.Visible||(bool)Get(app,"hidden")||!second.HasExited)return 14;
    }
    Console.WriteLine("Second launch restored settings; PASS");return 0;
   }finally{Call(app,"Cleanup");}
  }
 }
}
