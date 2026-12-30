using System;using System.Reflection;using System.Windows.Forms;using System.Drawing;using System.IO;using System.Threading;using Shijian.SDK;
class ManualSoundCheck {
 static void Require(bool x,string s){if(!x)throw new Exception(s);}
 static void Wait(int time){var sw=System.Diagnostics.Stopwatch.StartNew();while(sw.ElapsedMilliseconds<time){Application.DoEvents();Thread.Sleep(5);}}
  static void Send(ExtensionClient client,Input e){client.Send(e);for(int i=0;i<800;i++){if(client.Poll()!=null&&client.Last==e.Event)return;Thread.Sleep(5);}throw new Exception("timeout");}
 [STAThread]static int Main(){try{
  var dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Guid.NewGuid().ToString("N"));var cfg=new Config{volume=50,stretch=24,pin=false,scale=100};
  var ext=Storage.InspectPlugin("Release/音乐插件/Rhythm.zip",true);
  using(var d=new ExtensionClient(ext,ext.Image,dir))using(var m=new Music(cfg,dir))using(var p=new Pet(cfg,delegate{},delegate{},delegate{},delegate{})){
   p.Player=m;object owner=new object();m.Desktop.Follow(owner,delegate{});m.Desktop.Publish(owner,"test",5000,200,true,true,true,true,true,delegate{});
   p.ShowInTaskbar=false;p.Opacity=0;p.Location=new Point(-15000,-15000);p.Show();Send(d,new Input{Event="load"});
   var flags=BindingFlags.NonPublic|BindingFlags.Instance;Action<string,int,int> mouse=(ev,x,y)=>typeof(Pet).GetMethod("OnMouse"+ev,flags).Invoke(p,new object[]{new MouseEventArgs(MouseButtons.Left,1,x,y,0)});
   foreach(string mode in new[]{"0","1"}){
    Send(d,new Input{Event="action",Action=mode});foreach(bool movable in new[]{true,false}){
     cfg.movable=movable;p.Apply();p.Location=new Point(-15000,-15000);p.MusicChanged();int before=ToySound.TestCount;Wait(250);Require(ToySound.TestCount==before,"automatic sound");
     int x=122+(int)typeof(Pet).GetField("sidePad",flags).GetValue(p);int y=180+(int)typeof(Pet).GetField("topPad",flags).GetValue(p);
     mouse("Down",x,y);mouse("Up",x,y);Wait(270);Require(ToySound.TestCount==before+2,"tap "+mode+movable);
     if(!movable){mouse("Down",x,y);mouse("Move",x+80,y);mouse("Up",x+80,y);Wait(270);Require(ToySound.TestCount==before+4,"stretch "+mode);}
    }
   }p.Hide();Require(d.FrameFailure==null,"animation frame failure");
  }Console.WriteLine("PASS both modes: automatic silent, movable and fixed taps, fixed pull-release, isolated frames");return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
}
