using System;using System.IO;using System.Diagnostics;using System.Threading;using System.Windows.Forms;
class OnlineBarCheck {
 static void Until(Func<bool> yes,string stage,int max=5500){var t=Stopwatch.StartNew();while(!yes()&&t.ElapsedMilliseconds<max){Application.DoEvents();Thread.Sleep(10);}if(!yes())throw new Exception(stage);Console.WriteLine("PASS "+stage);}
 [STAThread]static int Main(){try{
  var dir=AppDomain.CurrentDomain.BaseDirectory;
  using(var local=new Music(new Config(),Path.Combine(dir,"Local")))using(var web=new OnlineBridge(local.Desktop)){
   var bar=local.Desktop;web.Start(dir,"offline");
   Until(()=>bar.Title=="测试一"&&bar.CanSeek&&bar.CanStep(1)&&bar.CanToggle,"read track and capabilities",18000);
   bar.Step(1);Until(()=>bar.Title=="测试二","next");bar.Step(-1);Until(()=>bar.Title=="测试一","previous");
   bar.Seek(.5);Until(()=>bar.Position>11000&&bar.Position<14000,"seek");
   bar.Toggle();Until(()=>bar.Playing,"play");bar.Toggle();Until(()=>!bar.Playing,"pause");
   web.Detach();Until(()=>!bar.External,"detach");web.Attach();Until(()=>bar.Title=="测试一","reattach");
  }return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}
}
