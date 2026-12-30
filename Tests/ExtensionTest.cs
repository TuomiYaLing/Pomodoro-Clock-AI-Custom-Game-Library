using System;using System.IO;using System.Reflection;using System.Windows.Forms;using System.Diagnostics;using System.Threading;using System.Drawing;using System.Collections;using System.IO.Compression;
class ExtensionTest {
 const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
 static object Get(object o,string n){return o.GetType().GetField(n,flags).GetValue(o);}
 static object Call(object o,string n,params object[] a){return o.GetType().GetMethod(n,flags).Invoke(o,a);}
 static void Pump(int ms){var t=Stopwatch.StartNew();while(t.ElapsedMilliseconds<ms){Application.DoEvents();Thread.Sleep(10);}}
 static void Assert(bool ok,string msg){if(!ok)throw new Exception(msg);}
 static void Wait(object p,Func<bool> ready){var t=Stopwatch.StartNew();while(!ready()&&t.ElapsedMilliseconds<8500){Pump(25);if((string)Get(p,"Error")!="")throw new Exception((string)Get(p,"Error"));}Assert(ready(),"timeout: "+Get(p,"Last"));}
 static object Item(object host){return ((IList)Get(host,"Items"))[0];}
 [STAThread]static int Main(){var root=AppDomain.CurrentDomain.BaseDirectory;
  if(!Path.GetFileName(root.TrimEnd('\\')).StartsWith("ExtQA-")||Directory.Exists(Path.Combine(root,"Saves")))return 8;
  Directory.CreateDirectory(Path.Combine(root,"Saves"));Directory.CreateDirectory(Path.Combine(root,"Imports"));
  Application.EnableVisualStyles();var asm=Assembly.LoadFrom(Path.Combine(root,"柿间.exe"));object app=null;object host=null;
  try{
   app=Activator.CreateInstance(asm.GetType("Desk"),true);host=Get(app,"runtime");string zip=Path.Combine(root,"示例插件","窗台花园.zip");
   var item=Call(host,"Install",zip,Call(host,"Inspect",zip),false);Assert(Get(item,"Client")==null,"unexpected startup");
   Call(host,"SetEnabled",item,true);Wait(item,()=> (int)Get(item,"Runs")>0);Console.WriteLine("DLL loaded");
   Call(app,"PluginCount",true);var settings=Get(app,"settings");Call(settings,"ShowPlugins");Call(settings,"TogglePage",item);Pump(350);
   var embedded=(Panel)Get(settings,"embeddedPage");Assert(embedded.Controls.Count==1&&embedded.Visible,"embedded page");Call(settings,"TogglePage",item);Console.WriteLine("Embedded page PASS");
   Call(host,"OpenWindow",item);var client=Get(item,"Client");var win=(Form)Get(client,"view");var buttons=(Button[])Get(win,"buttons");Wait(item,()=>buttons[0].Visible);
   buttons[0].PerformClick();Wait(item,()=>((ProgressBar)Get(win,"progress")).Value==20);
   ((TextBox)Get(win,"input")).Text="小青柚";buttons[2].PerformClick();Wait(item,()=>((Label)Get(win,"heading")).Text.Contains("小青柚"));
   Call(host,"Fire","touch");Call(host,"Fire","touch");Call(host,"Fire","touch");Wait(item,()=>((TextBox)Get(win,"body")).Text.Contains("水滴  3"));
   using(var b=new Bitmap(win.Width,win.Height)){win.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height));b.Save(Path.GetFullPath("Tests/garden.png"));}
   Console.WriteLine("Custom window action, rename, touch x3 PASS");
   Call(app,"Cleanup");app=Activator.CreateInstance(asm.GetType("Desk"),true);host=Get(app,"runtime");item=Item(host);Wait(item,()=> (int)Get(item,"Runs")>0);
   Call(host,"OpenWindow",item);client=Get(item,"Client");win=(Form)Get(client,"view");Assert(((ProgressBar)Get(win,"progress")).Value==20&&((Label)Get(win,"heading")).Text.Contains("小青柚"),"save");
   var proc=(Process)Get(client,"process");proc.Kill();Pump(500);Assert(!(bool)Get(item,"Enabled")&&((string)Get(item,"Error")).Length>0,"crash isolation");Console.WriteLine("Restart, independent state, child crash isolation PASS");
   Call(host,"SetEnabled",item,false);Call(host,"SetEnabled",item,true);Wait(item,()=>Get(item,"Client")!=null&&(string)Get(item,"Last")!="启动中");
   var installed=Path.Combine(root,"Plugins","窗台花园.zip");Call(host,"OpenWindow",item);var active=(Form)Get(Get(item,"Client"),"view");string key=(string)Get(item,"Key");
   Call(host,"Uninstall",item);Assert(!File.Exists(installed)&&File.Exists(zip)&&active.IsDisposed&&Get(item,"Client")==null,"active uninstall");
   Assert(!(bool)asm.GetType("ExtensionClient").GetMethod("Approved").Invoke(null,new object[]{key}),"authorization not revoked");
   Assert(File.Exists(Path.Combine(root,"Saves","Extensions","plugin-shijian.garden.txt")),"plugin save removed");
   item=Call(host,"Install",zip,Call(host,"Inspect",zip),false);Assert(!(bool)Get(item,"Enabled"),"reinstalled plugin unexpectedly enabled");Console.WriteLine("Active DLL uninstall, revoke, retained data and reinstall PASS");
   Call(host,"SetEnabled",item,true);Wait(item,()=> (int)Get(item,"Runs")>0);
   using(var a=ZipFile.Open(installed,ZipArchiveMode.Update)){var entry=a.GetEntry("Garden.dll");using(var stream=entry.Open()){stream.Position=stream.Length;stream.WriteByte(1);}}
   Call(host,"Reload");Assert(!(bool)Get(Item(host),"Enabled"),"modified image still authorized");Console.WriteLine("DLL modification requires new consent: PASS");
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}finally{if(app!=null)Call(app,"Cleanup");}
 }
}
