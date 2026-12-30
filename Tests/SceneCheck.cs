using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Shijian.SDK;
class SceneCheck {
 static void Ok(bool x,string s){if(!x)throw new Exception(s);}
 static Result Ask(ExtensionClient c,Input e){c.Send(e);for(int i=0;i<750;i++){var r=c.Poll();if(r!=null&&c.Last==e.Event)return r;Thread.Sleep(4);}throw new Exception("timeout");}
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Get(Pet p,string s){return typeof(Pet).GetField(s,Flags).GetValue(p);}
 static void Set(Pet p,string s,object v){typeof(Pet).GetField(s,Flags).SetValue(p,v);}
 static void Draw(Pet p,string save){using(var bmp=new Bitmap(p.Width,p.Height))using(var g=Graphics.FromImage(bmp)){g.Clear(Color.FromArgb(244,240,229));typeof(Pet).GetMethod("Draw",Flags).Invoke(p,new object[]{g});if(save!=null)bmp.Save(save);}}
 static void Reject(Action act){try{act();}catch(InvalidDataException){return;}throw new Exception("validation failed");}
 [STAThread] static int Main(){try{
  var dir=Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"scene-"+Guid.NewGuid().ToString("N"))).FullName;
  var cfg=new Config{pin=false,scale=100,volume=0,showTime=false,showTalk=true};var scene=Storage.InspectPlugin("CreatorKit/Orchard.zip",true);
  using(var rt=new PluginRuntime(cfg,Path.Combine(dir,"Plugins"),delegate{}))using(var music=new Music(cfg,Path.Combine(dir,"Music")))using(var p=new Pet(cfg,delegate{},delegate{},delegate{},delegate{})){
   p.Player=music;const string skin="CreatorKit/Lime.zip";var item=rt.Install(skin,rt.Inspect(skin),true);Ok(item.Enabled&&SceneArt.HasSkin&&item.Client==null,"asset activation: "+item.Error);
   Ok(SceneArt.Skin(0,-1000)!=SceneArt.Skin(1850,-1000)&&SceneArt.Skin(0,-1000)!=SceneArt.Skin(10,0),"idle + tap");
   rt.Fire("touch");rt.Reload();Ok(SceneArt.HasSkin,"reload");item=rt.Items[0];
   using(var c=new ExtensionClient(scene,scene.Image,dir)){
    SceneArt.Attach(c,scene);var r=Ask(c,new Input{Event="load"});Ok(r.Animation=="ambient"&&!music.Playing,"idle");
    var a=Ask(c,new Input{Event="frame",Frame=new FrameInput{ElapsedMs=450,Playing=false}}).Motion;Ok(a.VelocityX>0&&a.Angle>0&&a.Particles.Length==20&&a.Companions.Length==2,"scene");
    var b=Ask(c,new Input{Event="frame",Frame=new FrameInput{ElapsedMs=500,HitX=true,Touched="a",Actors=PetScene.States(a)}}).Motion;Ok(b.VelocityX<0,"collision");
    var after=Ask(c,new Input{Event="frame",Frame=new FrameInput{ElapsedMs=820,Actors=PetScene.States(b)}}).Motion;Ok(after.Companions[0].Y<0&&after.Companions[1].Y>after.Companions[0].Y,"companion click");
    var hit=after.Companions[0];Ok(PetScene.Hit(after,new PointF(hit.X,hit.Y))=="a","pick");
    var meet=Ask(c,new Input{Event="frame",Frame=new FrameInput{ElapsedMs=3350}}).Motion;Ok(PetScene.States(meet)[0].TouchingPeer&&PetScene.States(meet)[1].NearMain,"peer collision");
    p.Apply();p.Opacity=0;p.Location=new Point(-16000,-16000);p.ShowInTaskbar=false;
    Ask(c,new Input{Event="action",Action="0",Text="0"});p.Show();p.MusicChanged();
    for(int i=0;i<55;i++){Application.DoEvents();Thread.Sleep(10);}
    Ok(!music.Playing&&(string)Get(p,"activeDance")=="ambient"&&Math.Abs((float)Get(p,"rotation"))>0&&c.FrameFailure==null,"no-music live frame");p.Hide();
    Ask(c,new Input{Event="action",Action="0",Text="135"});
    p.Apply();Set(p,"activeDance","ambient");Set(p,"rotation",a.Angle);var dance=(DanceMotion)Get(p,"dance");dance.Driven=true;PetExtras.Pose=a;
    typeof(Pet).GetMethod("ScenePadding",Flags).Invoke(p,new object[]{140});typeof(Pet).GetMethod("DancePadding",Flags).Invoke(p,new object[]{88});
    p.Status("学习",1500,1,false,"星果巡游");Draw(p,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Orchard.png"));
    var center=(PointF)Get(p,"center");var ch=a.Companions[0];var pt=new Point((int)(center.X+ch.X)+(int)Get(p,"sidePad"),(int)(center.Y+ch.Y)+88);
    Ok((int)typeof(Pet).GetMethod("Hit",Flags).Invoke(p,new object[]{pt})==9,"actual pet hit");
    Ask(c,new Input{Event="action",Action="1",Text="135"});Ok(PetScene.Active&&PetExtras.Animator==null,"independent layer");
    for(int i=0;i<20;i++){PetScene.Pump(false,false);Thread.Sleep(5);}Ok(c.FrameFailure==null,"layer error");Draw(p,null);
    Ask(c,new Input{Event="action",Action="2"});Ok(!PetScene.Active,"stop");
    Reject(()=>PetScene.Validate(new PluginRuntime.Manifest(),new MotionOutput{Angle=20},c));Reject(()=>PetScene.Validate(scene.Spec,new MotionOutput{Particles=new Particle[65]},c));
    Reject(()=>PetScene.Validate(scene.Spec,new MotionOutput{Companions=new[]{new Companion{Id="a",Sprite="missing"}}},c));
   }
   rt.SetEnabled(item,false);Ok(!SceneArt.HasSkin&&!PetScene.Active,"restore");rt.Uninstall(item);
   string bad=Path.Combine(dir,"bad.zip");File.Copy(skin,bad);using(var fs=File.Open(bad,FileMode.Open,FileAccess.ReadWrite))using(var z=new ZipArchive(fs,ZipArchiveMode.Update))z.CreateEntry("extra.dll");Reject(()=>Storage.InspectPlugin(bad));
  }
  Console.WriteLine("PASS artwork/idle/tap/reload, ambient motion, rotation, 20 particles, hit test, peer interaction, overlay, removal and limits");return 0;
 }catch(Exception ex){Console.WriteLine(ex);return 1;}}
}
