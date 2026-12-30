using System;using System.IO;using System.Reflection;using System.Diagnostics;using System.Threading;using System.Windows.Forms;
class PluginIntegration {
 const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 static object Get(object obj,string field){return obj.GetType().GetField(field,flags).GetValue(obj);}
 static object Call(object obj,string name,params object[] args){return obj.GetType().GetMethod(name,flags).Invoke(obj,args);}
 static void Pump(int ms){var t=Stopwatch.StartNew();while(t.ElapsedMilliseconds<ms){Application.DoEvents();Thread.Sleep(15);}}
 [STAThread]static int Main(){string root=AppDomain.CurrentDomain.BaseDirectory;
  if(!Path.GetFileName(root.TrimEnd('\\')).StartsWith("PluginQA-")||File.Exists(Path.Combine(root,"Saves","settings.json")))return 8;
  Directory.CreateDirectory(Path.Combine(root,"Saves"));Directory.CreateDirectory(Path.Combine(root,"Imports"));
  File.Copy(Path.Combine(root,"示例伙伴.png"),Path.Combine(root,"Imports","test.png"));
  var asm=Assembly.LoadFrom(Path.Combine(root,"柿间.exe"));var app=Activator.CreateInstance(asm.GetType("Desk"),true);
  try{var runtime=Get(app,"runtime");var file=Path.Combine(root,"示例插件","小叶子.zip");var item=Call(runtime,"Install",file,Call(runtime,"Inspect",file),true);
   var c=Get(app,"c");c.GetType().GetField("file").SetValue(c,"test.png");Call(app,"Cleanup");
   app=Activator.CreateInstance(asm.GetType("Desk"),true);runtime=Get(app,"runtime");item=((System.Collections.IList)Get(runtime,"Items"))[0];
   if(!(bool)Get(item,"Enabled"))throw new Exception("startup did not restore plugin");Console.WriteLine("Startup restored enabled plugin");Call(app,"Apply",true);
   var pet=Get(app,"pet");var t=Stopwatch.StartNew();while((int)Get(item,"Runs")==0&&t.ElapsedMilliseconds<8000)Pump(50);
   if((int)Get(item,"Runs")==0)throw new Exception("No engine focus event");
   Console.WriteLine("Unity focus -> "+Get(pet,"speech"));var tap=(Action)Get(pet,"touch");tap();tap();tap();Pump(500);
   Console.WriteLine("Pet touch x3 -> "+Get(pet,"speech")+" / "+Get(pet,"pluginPlate"));if((string)Get(pet,"pluginPlate")!="#CAEDD0")throw new Exception("no plugin effect");
   var settings=Get(app,"settings");Call(settings,"ShowPlugins");var rows=(Control)Get(settings,"pluginRows");bool found=false;
   foreach(Control row in rows.Controls)if(row is CheckBox){var check=(CheckBox)row;if(!check.Checked)throw new Exception("switch not restored");check.Checked=false;found=true;}
   Pump(250);if(!found||(bool)Get(item,"Enabled")||Get(pet,"pluginPlate")!=null)throw new Exception("disable switch failed");
   Call(app,"Cleanup");app=Activator.CreateInstance(asm.GetType("Desk"),true);item=((System.Collections.IList)Get(Get(app,"runtime"),"Items"))[0];if((bool)Get(item,"Enabled"))throw new Exception("disable did not persist");Console.WriteLine("Release integration PASS: settings switch and restart");return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}finally{Call(app,"Cleanup");}
 }
}
