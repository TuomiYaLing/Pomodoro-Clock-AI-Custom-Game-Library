using System;
using System.IO;
using System.IO.Compression;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Web.Script.Serialization;
class PluginCheck {
 static void Check(bool value,string msg){if(!value)throw new Exception(msg);}
 static void Zip(string path,string text){using(var a=new ZipArchive(File.Create(path),ZipArchiveMode.Create))using(var w=new StreamWriter(a.CreateEntry("nested/manifest.json").Open()))w.Write(text);}
 [STAThread]static int Main(){try{
  string dir=Directory.CreateDirectory("Tests/plugins-"+Guid.NewGuid().ToString("N")).FullName;
  string folder=Path.Combine(dir,"Plugins"),file=Path.GetFullPath("Release/示例插件/小叶子.zip");
  var c=new Config();var host=new PluginRuntime(c,folder,delegate{});var p=host.Install(file,host.Inspect(file),true);
  var s=new Snapshot{phase="学习",round=1,remaining=1500};host.Observe(s);host.Observe(s);Check(p.Runs==1&&host.Speech.Contains("第 1 轮"),"focus");
  host.Fire("touch");Check(host.Speech.Contains("第 1 次"),"click");host.Fire("touch");host.Fire("touch");Check(host.Speech.Contains("三次")&&host.Plate=="#CAEDD0"&&p.Runs==5,"rule priority");
  using(var pet=new Pet(c,delegate{},delegate{},delegate{},delegate{})){
   pet.PluginColor(host.Plate);pet.Status("学习",1498,1,false,host.Speech);const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
   typeof(Pet).GetField("clock",flags).SetValue(pet,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
   using(var b=new Bitmap(pet.Width,pet.Height))using(var g=Graphics.FromImage(b)){g.Clear(Color.FromArgb(220,229,217));typeof(Pet).GetMethod("Draw",flags).Invoke(pet,new object[]{g});b.Save("Tests/plugin-pet.png");}
  }
  using(var f=new Settings(c,delegate{},delegate{},delegate{})){
   f.Location=new Point(-10000,-10000);f.ShowInTaskbar=false;f.Opacity=0;f.Show();f.PluginStatus="已启用 1 / 1 个  ·  柿间 API 1";f.RefreshData();f.BindPlugins(host.Items);f.ShowPlugins();
   using(var b=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(b,f.ClientRectangle);b.Save("Tests/plugin-list.png");}
  }
  s.phase="休息";host.Observe(s);Check(host.Plate=="#CBE8FF","rest");s.phase="完成";host.Observe(s);Check(host.Speech.Contains("完成"),"complete");
  var json=new JavaScriptSerializer();var restored=json.Deserialize<Config>(json.Serialize(c));string action="";
  host=new PluginRuntime(restored,folder,k=>action=k);Check(host.Items[0].Enabled,"restart");host.SetEnabled(host.Items[0],false);host.Fire("touch");Check(host.Speech==null,"disable");
  File.WriteAllText(Path.Combine(folder,"bad.zip"),"not zip");string other=Path.Combine(dir,"time.zip");
  Zip(other,"{\"id\":\"timer\",\"api\":1,\"name\":\"Tick\",\"version\":\"1\",\"rules\":[{\"on\":\"minute\",\"say\":\"{phase}\",\"seconds\":1,\"music\":\"pause\"}]}");
  host.Install(other,host.Inspect(other),true);host.Reload();Check(host.Items.Count==3&&host.Items[0].Error!="","invalid isolation");
  s.phase="工作";s.remaining=120;host.Observe(s);s.remaining=60;host.Observe(s);Check(action=="pause"&&host.Speech=="工作","minute event");Thread.Sleep(1050);Check(host.Speech==null,"expiry");
  Zip(Path.Combine(folder,"time.zip"),"{\"id\":\"timer\",\"api\":1,\"name\":\"Tick\",\"version\":\"2\",\"rules\":[{\"on\":\"touch\",\"say\":\"ok\"}]}");host.Reload();Check(!host.Items.Exists(x=>x.Enabled),"changed plugin should be inactive");
   using(var f=new PluginManager(host,delegate{},folder)){f.Location=new Point(-10000,-10000);f.StartPosition=System.Windows.Forms.FormStartPosition.Manual;f.Opacity=0;f.ShowInTaskbar=false;f.Show();f.Close();}
   var bad=host.Items.Find(x=>x.File=="bad.zip");host.Uninstall(bad);Check(!File.Exists(Path.Combine(folder,"bad.zip")),"broken zip removal");
   var timer=host.Items.Find(x=>x.File=="time.zip");host.SetEnabled(timer,true);var saved=Path.Combine(dir,"Saves","Extensions","plugin-timer.txt");Directory.CreateDirectory(Path.GetDirectoryName(saved));File.WriteAllText(saved,"keep");
   host.Uninstall(timer);host.Reload();Check(host.Items.Count==1&&File.Exists(other)&&File.Exists(saved)&&restored.enabledPlugins.Length==0,"active removal or state preservation");
   timer=host.Install(other,host.Inspect(other),false);Check(!timer.Enabled,"reinstall");File.AppendAllText(Path.Combine(folder,"time.zip"),"changed");try{host.Uninstall(timer);throw new Exception("removed changed file");}catch(InvalidDataException){}
   Check(File.Exists(Path.Combine(folder,"time.zip")),"changed file lost");try{Storage.InstalledPath(folder,"../time.zip");throw new Exception("accepted external path");}catch(IOException){}
   Console.WriteLine("PASS: broken + active removal, source/save retention, reinstall, changed and out-of-folder protection");
  Console.WriteLine("PASS: install, clock phases, clicks, reload, disable, invalid ZIP isolation, command, expiry, changed manifest, management window");return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
}
