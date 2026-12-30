using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
class MusicCheck {
 static void Assert(bool cond,string message){if(!cond)throw new Exception(message);}
 [STAThread]static int Main(){try{
 var dir=Directory.CreateDirectory(Path.Combine("Tests","音频测试-"+Guid.NewGuid().ToString("N"))).FullName;
 var c=new Config{musicVolume=0};
 File.Copy("Sounds/toy.mp3",Path.Combine(dir,"试听 · 橡皮鸭.mp3"));
 var paths=new[]{Path.Combine(dir,"试听 · 橡皮鸭.mp3"),Path.GetFullPath("Sounds/press.wav")};
 using(var m=new Music(c,Path.Combine(dir,"Music")))using(var pet=new Pet(c,delegate{},delegate{},delegate{},delegate{})){
  Assert(m.Import(paths)==""&&m.Count==2,"import");m.Import(paths);Assert(m.Count==2,"duplicates");
  Console.WriteLine("MP3 length: "+m.Duration+" "+m.Error);Assert(m.Duration>24800&&m.Duration<25100,"mp3");
  m.Seek(.4);pet.Player=m;pet.Apply();var flags=BindingFlags.NonPublic|BindingFlags.Instance;
  typeof(Pet).GetField("clock",flags).SetValue(pet,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
  foreach(int scale in new[]{50,100,150,200}){c.scale=scale;pet.Apply();
   using(var b=new Bitmap(pet.Width,pet.Height))using(var g=Graphics.FromImage(b)){g.Clear(Color.FromArgb(215,228,213));typeof(Pet).GetMethod("Draw",flags).Invoke(pet,new object[]{g});if(scale==150)b.Save("Tests/music.png");}
   int x=86;foreach(int expected in new[]{5,6,7,8}){var p=new Point((expected==8?100:x)*scale/100,(expected==8?339:363)*scale/100);Assert((int)typeof(Pet).GetMethod("Hit",flags).Invoke(pet,new object[]{p})==expected,"hit test");x+=36;}
  }
  c.showMusic=false;pet.Apply();Assert(pet.Height==612,"hide");c.showMusic=true;
  int initial=m.Position;m.Toggle();Assert(m.Playing,"start");Thread.Sleep(500);m.Tick();Console.WriteLine("position: "+initial+" -> "+m.Position);Assert(m.Position>initial,"progress");m.Toggle();int paused=m.Position;Thread.Sleep(100);m.Tick();Assert(!m.Playing&&m.Position==paused,"pause");m.Seek(.6);m.Toggle();Thread.Sleep(300);m.Tick();Assert(m.Position>=m.Duration*.59,"seek");
  m.Step(1);Console.WriteLine("WAV length: "+m.Duration+" "+m.Error);Assert(m.Duration>100&&m.Playing&&c.songIndex==1,"next");m.Step(-1);Assert(c.songIndex==0&&m.Playing,"previous");m.Step(1);Thread.Sleep(750);m.Tick();m.Tick();Assert(c.songIndex==0&&m.Playing,"auto next");
 }using(var m=new Music(c,Path.Combine(dir,"Music"))){Assert(m.Count==2&&!m.Playing,"restore");}Console.WriteLine("Music PASS");return 0;
 }catch(Exception e){Console.WriteLine(e.ToString());return 1;}}
}
