// Build with Native/*.cs and Assets/Config.cs; run next to a copy of Release/SDK in a new test directory.
using System;using System.IO;using System.Drawing;using System.Reflection;using System.Runtime.InteropServices;using System.Threading;using Shijian.SDK;
class ExtrasCheck {
 static void Ok(bool x,string msg){if(!x)throw new Exception(msg);}
 static Result Call(ExtensionClient client,string ev,string action=null,string text=null){client.Send(new Input{Event=ev,Action=action,Text=text});for(int i=0;i<500;i++){var result=client.Poll();if(result!=null)return result;Thread.Sleep(10);}throw new Exception("timeout");}
 static void Band(int hz){var f=Marshal.AllocHGlobal(18);var data=Marshal.AllocHGlobal(9600);try{
  Marshal.WriteInt16(f,0,1);Marshal.WriteInt16(f,2,1);Marshal.WriteInt32(f,4,48000);Marshal.WriteInt16(f,12,2);Marshal.WriteInt16(f,14,16);
  var bands=new PulseMeter.Bands(f);var samples=new short[4800];for(int i=0;i<samples.Length;i++)samples[i]=(short)(12000*Math.Sin(i*2*Math.PI*hz/48000));Marshal.Copy(samples,0,data,samples.Length);bands.Accept(data,4800,false);
  Ok(bands.Beat&&bands.Level>.1&&(hz==80?bands.Bass>bands.High:bands.High>bands.Bass),"frequency "+hz);
  for(int i=0;i<8;i++)bands.Accept(IntPtr.Zero,4800,true);Ok(bands.Level<.01,"silence");
 }finally{Marshal.FreeHGlobal(f);Marshal.FreeHGlobal(data);}}
 static void Pose(){
  var flags=BindingFlags.Instance|BindingFlags.NonPublic;var t=typeof(Pet);var c=new Config{showTime=true,showFocus=true,showGear=true,pin=false};
  using(var p=new Pet(c,delegate{},delegate{},delegate{},delegate{})){
   p.LoadPicture("Release/示例伙伴.png");p.Status("学习",60,1,false,"♪ ♫");
   Func<RectangleF> draw=delegate{using(var bmp=new Bitmap(p.Width,p.Height))using(var g=Graphics.FromImage(bmp)){t.GetMethod("Draw",flags).Invoke(p,new object[]{g});return (RectangleF)t.GetField("body",flags).GetValue(p);}};
   foreach(int size in new[]{50,100,150,200})foreach(bool talk in new[]{true,false})foreach(string mode in new[]{"normal","party"}){
    c.scale=size;c.showTalk=talk;p.Apply();var before=p.Bounds;var orig=draw();var pad=(int)Math.Ceiling(66*size/100.0);
    t.GetMethod("DancePadding",flags).Invoke(p,new object[]{pad});t.GetField("activeDance",flags).SetValue(p,mode);
    var motion=(DanceMotion)t.GetField("dance",flags).GetValue(p);motion.Shape=0;var rest=draw();Ok(Math.Abs(rest.Top-orig.Top)<.01&&orig.Size==rest.Size&&p.Top+pad==before.Top,"rest unchanged");
    motion.Shape=-.4f;var peak=draw();Ok(peak.Top*size/100+pad>=0&&Math.Abs(peak.Bottom-orig.Bottom)<.01,"no clipping");
    t.GetField("activeDance",flags).SetValue(p,null);t.GetMethod("DancePadding",flags).Invoke(p,new object[]{0});Ok(p.Bounds==before,"restore");
   }
  }Console.WriteLine("PASS 16 rest-size / anchor / maximum stretch / restore cases");
 }
 [STAThread]static int Main(){try{
  Pose();
  Band(80);Band(7000);Console.WriteLine("PASS frequency, beat and silence");
  string dir=AppDomain.CurrentDomain.BaseDirectory;string cache=Path.Combine(dir,"State-"+Guid.NewGuid().ToString("N"));string root=Path.Combine(dir,"Music");Directory.CreateDirectory(root);
  var dance=Storage.InspectPlugin("Release/音乐插件/Rhythm.zip",true);var lyric=Storage.InspectPlugin("Release/音乐插件/LyricBubble.zip",true);
  using(var d=new ExtensionClient(dance,dance.Image,cache))using(var l=new ExtensionClient(lyric,lyric.Image,cache)){
   var initial=Call(d,"load");Ok(initial.Animation=="audio"&&initial.Page.Fields[2].Value==720,"init");
   string clicked="";using(var panel=new ExtensionView("节拍弹弹",(id,text)=>clicked=id+":"+text)){
    panel.Opacity=0;panel.ShowInTaskbar=false;panel.Show();panel.Display(initial.Page);
    var controls=(System.Windows.Forms.NumericUpDown[])typeof(ExtensionView).GetField("values",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(panel);
    var rests=(System.Windows.Forms.CheckBox)typeof(ExtensionView).GetField("rests",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(panel);
    var buttons=(System.Windows.Forms.Button[])typeof(ExtensionView).GetField("buttons",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(panel);
    controls[2].Value=2400;rests.Checked=true;Ok(clicked=="field:random:1","switch");panel.Display(Call(d,"action","field:random","1").Page);
    Ok(buttons[3].Visible&&buttons[3].Text=="启用自定义","button");buttons[3].PerformClick();Ok(clicked=="3:22 18 2400","numeric fields");
    panel.Display(Call(d,"action","3","22 18 2400").Page);using(var bmp=new Bitmap(470,415)){panel.DrawToBitmap(bmp,panel.ClientRectangle);bmp.Save(Path.Combine(dir,"panel.png"));}
   }
   Func<int,bool,MotionOutput> frame=(ms,hit)=>{d.PumpFrame(new FrameInput{ElapsedMs=ms,HitX=hit,Playing=true,Bass=.6f,Beat=1});for(int i=0;i<1500&&!d.FrameReady;i++){Thread.Sleep(1);d.PumpFrame(null);}Ok(d.FrameReady,"frame timeout");return PetExtras.Pose;};
   bool stopped=false,resumed=false;Ok(frame(1,false).VelocityX==1920,"fast party");
   for(int t=50;t<12000;t+=100){var p=frame(t,false);if(p.VelocityX==0)stopped=true;else if(stopped)resumed=true;}
   Ok(stopped&&resumed,"random pause and resume");Call(d,"action","field:random","0");
   Ok(Call(d,"action","3","30 20 400").Animation=="motion","party");Ok(Call(d,"action","3","99 999 10000").Page.Fields[2].Value==400,"invalid changes");
   var hot=Call(d,"action","5");Ok(hot.Page.Body.Contains("1350")&&hot.Page.Fields[2].Value==400,"separate preset");Call(d,"action","3","30 20 400");
   for(int i=1;i<=600;i++){var p=frame(i*25,i==21);Ok(p.VelocityX==(i<21?320:-320)&&p.ScaleY>=.699&&p.ScaleY<=1.201,"bounce");}Call(d,"action","field:random","1");
   Call(l,"load");string title="Check-"+Guid.NewGuid().ToString("N");File.WriteAllText(Path.Combine(root,title+".lrc"),"[00:00.00]甲\n[00:01.00]乙\n[00:02.00]\n");
   var cfg=new Config();using(var music=new Music(cfg,root))using(var pet=new Pet(cfg,delegate{},delegate{},delegate{},delegate{})){
    var bar=music.Desktop;pet.Player=music;object owner=new object();bar.Follow(owner,delegate{});bar.Publish(owner,title+" · 测试",5000,800,true,true,true,true,true,delegate{});
    Ok(PetExtras.Line(bar)=="甲","lyrics");Call(l,"action","3");Ok(PetExtras.Line(bar)=="乙","offset");Call(l,"action","0");Ok(PetExtras.Line(bar)==null,"lyrics off");Call(l,"action","0");
    bar.Publish(owner,title,5000,3100,true,true,true,true,true,delegate{});Ok(PetExtras.Line(bar).IndexOfAny(new[]{'♪','♫'})>=0,"blank");bar.Publish(owner,title,5000,200,false,true,true,true,true,delegate{});Ok(PetExtras.Line(bar)==null,"pause");
    bar.Publish(owner,title+"2",5000,0,true,true,true,true,true,delegate{});Ok(PetExtras.Line(bar).IndexOfAny(new[]{'♪','♫'})>=0,"no lyrics");
    File.WriteAllText(Path.Combine(root,"歌手 - "+title+"3.lrc"),"[00:00]纯音乐，请欣赏\n[00:01]丙");
    bar.Publish(owner,title+"3 · 歌手",0,1100,true,true,true,true,false,delegate{},1);Ok(PetExtras.Line(bar)=="丙","artist matching, no duration");
    bar.Publish(owner,title+"3 · 歌手",5000,0,true,true,true,true,true,delegate{},1);Ok(PetExtras.Line(bar).IndexOfAny(new[]{'♪','♫'})>=0,"seek instrumental");
    bar.Publish(owner,title+"3 · 歌手",5000,700,true,true,true,true,true,delegate{},1);Thread.Sleep(120);Ok(PetExtras.Line(bar)=="丙","interpolation");
    Call(d,"action","2");Ok(PetExtras.Animator==null,"stop");Call(d,"action","0");Ok(frame(10,false).ScaleY<1,"audio");
   }
  }
   Ok(PetExtras.Mode==null,"dispose");using(var d=new ExtensionClient(dance,dance.Image,cache))using(var l=new ExtensionClient(lyric,lyric.Image,cache)){var page=Call(d,"load").Page;Ok(page.Fields[2].Value==400&&page.Fields[3].Value==1&&Call(l,"load").LyricOffset==250,"saved preferences");}Console.WriteLine("PASS isolated ZIPs, generic controls, 2400, random stops, 600 frames, offsets, pause, detach, reload");return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
}
