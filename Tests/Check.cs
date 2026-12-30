using System;using System.IO;using System.Diagnostics;using System.Threading;using System.Web.Script.Serialization;using System.Windows.Forms;using System.Reflection;using System.Drawing;
class Check {
 static string dir; static int n; static JavaScriptSerializer j=new JavaScriptSerializer();
 static void Op(string text){string f=Path.Combine(dir,"in"+n++);File.WriteAllText(f+".tmp",text);File.Move(f+".tmp",f);}
 static void Expect(Func<Snapshot,bool> ok){var t=Stopwatch.StartNew();string f=Path.Combine(dir,"out");while(t.ElapsedMilliseconds<10000){if(File.Exists(f)){var s=File.ReadAllText(f);File.Delete(f);Console.WriteLine(s);if(ok(j.Deserialize<Snapshot>(s)))return;}Thread.Sleep(20);}throw new Exception("Timeout");}
 [STAThread] static int Main(){try{Run();return 0;}catch(Exception e){Console.WriteLine(e.GetType().Name+": "+e.Message+"\n"+e.StackTrace);return 1;}}
 static void Run(){
 var c=new Config();int id=Process.GetCurrentProcess().Id;dir=Directory.CreateDirectory("Release/Saves/"+id).FullName;
 var p=Process.Start(new ProcessStartInfo(Path.GetFullPath("Release/Engine/Clock.exe"),"-batchmode -nographics -desk "+id+" -logFile \""+Path.GetFullPath("Tests/engine-test.log")+"\""){UseShellExecute=false,CreateNoWindow=true});
 try{Op("+"+j.Serialize(c));Expect(s=>s.phase=="学习"&&s.remaining==1500);Op("touch");Expect(s=>s.speech.Contains("忙死了"));Op("pause");Expect(s=>s.paused);c.working=true;Op("+"+j.Serialize(c));Expect(s=>s.phase=="工作"&&s.remaining==2700);Expect(s=>s.remaining==2699);Op("end");if(!p.WaitForExit(8000))throw new Exception("hang");Console.WriteLine("Unity exit: "+p.ExitCode);if(p.ExitCode!=0)throw new Exception();Directory.Delete(dir,false);}finally{if(!p.HasExited)p.Kill();}
  string temp=Directory.CreateDirectory("Tests/test-"+Guid.NewGuid().ToString("N")).FullName;
  string zip=Path.Combine(temp,"example.zip"),plugins=Path.Combine(temp,"Plugins");
  using(var a=new System.IO.Compression.ZipArchive(File.Create(zip),System.IO.Compression.ZipArchiveMode.Create)){a.CreateEntry("manifest.json");}
  try{Storage.Import(zip,plugins);throw new Exception("empty manifest");}catch(InvalidDataException){}
  File.Copy("Release/示例插件/小叶子.zip",zip,true);
  Storage.Import(zip,plugins);if(!File.Exists(Path.Combine(plugins,"example.zip")))throw new Exception("import");
  try{Storage.Import(zip,plugins);throw new Exception("overwrite");}catch(IOException){}
  File.WriteAllText(zip,"bad");try{Storage.Import(zip,plugins);throw new Exception("invalid zip");}catch(InvalidDataException){}
  File.WriteAllText(Path.Combine(temp,"history.csv"),"a");File.WriteAllText(Path.Combine(temp,"settings.json"),"{}");
  var testConfig=new Config{lockMirror=true,pet="a",stretch=3,squeeze=34,fontName="Arial"};Storage.Reset(temp,testConfig);
  if(testConfig.stretch!=24||testConfig.squeeze!=17||testConfig.fontName!=PetFont.Default)throw new Exception("feel reset");
  if(testConfig.lockMirror||testConfig.pet!=""||File.Exists(Path.Combine(temp,"settings.json"))||Directory.GetFiles(Path.Combine(temp,"Backups"),"*",SearchOption.AllDirectories).Length!=2||!File.Exists(Path.Combine(plugins,"example.zip")))throw new Exception("reset");
  Console.WriteLine("ZIP and reset PASS");
  using(var pet=new Pet(c,delegate{},delegate{},delegate{},delegate{})){
  if(!pet.HasSound)throw new Exception("Missing embedded PCM");
  using(var sound=new ToySound()){
   if(sound.Length!=176)throw new Exception("Invalid C press duration");
   sound.Press(0);sound.Release();
   var method=typeof(ToySound).GetMethod("Prepare",BindingFlags.NonPublic|BindingFlags.Static);
    sound.Bounce(0);
    foreach(string name in new[]{"down","up"}){
    var raw=(byte[])typeof(ToySound).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(sound);
    using(var player=(System.Media.SoundPlayer)method.Invoke(null,new object[]{raw,0.48})){if(!player.IsLoadCompleted)throw new Exception("Invalid audio");}
   }
   Console.WriteLine("Embedded press and release WAV loaded: PASS");
  }
 const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
 var data=Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///yH5BAAKAAAALAAAAAABAAEAAAICRAEAIfkEAAoAAAAsAAAAAAEAAQAAAgJMAQA7");File.WriteAllBytes("Tests/sample.gif",data);pet.LoadPicture("Tests/sample.gif");var delay=(int[])typeof(Pet).GetField("delays",flags).GetValue(pet);if(delay==null||delay.Length!=2)throw new Exception("gif");Console.WriteLine("GIF frames: "+delay.Length);
 pet.LoadPicture("Tests/pet.png");foreach(bool mirror in new[]{false,true}){c.mirror=mirror;using(var bmp=new Bitmap(244,306))using(var g=Graphics.FromImage(bmp)){typeof(Pet).GetMethod("Draw",flags).Invoke(pet,new object[]{g});var r=(RectangleF)typeof(Pet).GetField("gearBox",flags).GetValue(pet);if((r.X>100)!=mirror||(int)typeof(Pet).GetMethod("Hit",flags).Invoke(pet,new object[]{new Point((int)r.X+10,(int)r.Y+10)})!=1)throw new Exception("gear");}}
  var m=(RectangleF)typeof(Pet).GetField("mirrorBox",flags).GetValue(pet);c.lockMirror=true;if((int)typeof(Pet).GetMethod("Hit",flags).Invoke(pet,new object[]{new Point((int)m.X+10,(int)m.Y+10)})==2)throw new Exception("mirror lock");
  }
 c.cycles=2;c.work=1;c.rest=1;var clock=new Clock(c,"Tests");var now=new DateTime(2026,1,1,1,0,0);clock.Start(now,true);clock.Tick(now.AddSeconds(14));if(!clock.quit)throw new Exception("night");clock.Start(now,false);clock.Tick(now.AddSeconds(61));clock.Touch(now.AddSeconds(61));if(clock.phase!="休息"||clock.speech!="嗯~")throw new Exception("rest");clock.Tick(now.AddSeconds(240));if(clock.phase!="完成"||clock.round!=2||clock.historyError!="")throw new Exception("history");Console.WriteLine("PASS");
 }
}
