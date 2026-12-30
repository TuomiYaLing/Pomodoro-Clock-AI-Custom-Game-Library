using System;using System.Drawing;using System.Drawing.Imaging;using System.Windows.Forms;using System.Reflection;using System.IO;
class Preview {
 [STAThread] static void Main(){
 Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);var c=new Config();
 using(var f=new Settings(c,delegate{},delegate{},delegate{})){
  f.Location=new Point(-10000,-10000); f.ShowInTaskbar=false; f.Opacity=0; f.Show(); f.PerformLayout();
  using(var sound=new ToySound()){Console.WriteLine("Embedded SFX loaded="+sound.Ready+" length="+sound.Length);f.SoundReady=sound.Ready;f.RefreshData();}
  using(var b=new Bitmap(f.Width,f.Height)){for(int i=0;i<5;i++){typeof(Settings).GetMethod("Choose",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(f,new object[]{i});if(i==3)ChooseTheme(f);f.DrawToBitmap(b,f.ClientRectangle);b.Save("Tests/settings"+i+".png");}}
 }
  c=new Config();using(var p=new Pet(c,delegate{},delegate{},delegate{},delegate{})){
 var drawFlags=BindingFlags.NonPublic|BindingFlags.Instance;
 c.showGear=false;c.showTime=false;c.showFocus=false;c.showCycles=false;
 using(var sample=new Bitmap(664,664))using(var canvas=Graphics.FromImage(sample)){
 canvas.ScaleTransform(4,4);canvas.TranslateTransform(-39,-134);typeof(Pet).GetMethod("Draw",drawFlags).Invoke(p,new object[]{canvas});sample.Save("Release/示例伙伴.png");}
 c.showGear=c.showTime=c.showFocus=c.showCycles=true;
 p.Status("学习",1460,1,false,"开搞！开搞！");
 var flags=BindingFlags.NonPublic|BindingFlags.Instance;
 typeof(Pet).GetField("clock",flags).SetValue(p,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
 using(var b=new Bitmap(p.Width,p.Height))using(var g=Graphics.FromImage(b)){
 g.Clear(Color.FromArgb(215,228,213));typeof(Pet).GetMethod("Draw",flags).Invoke(p,new object[]{g});b.Save("Tests/pet.png");}
 using(var b=new Bitmap(64,64))using(var g=Graphics.FromImage(b)){
 g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 using(var green=new SolidBrush(Color.FromArgb(25,68,57)))using(var red=new SolidBrush(Color.FromArgb(246,101,51))){g.FillEllipse(green,30,2,22,12);g.FillEllipse(red,3,11,58,51);g.FillEllipse(green,18,31,5,8);g.FillEllipse(green,41,31,5,8);using(var pen=new Pen(green,2))g.DrawArc(pen,27,35,10,8,5,170);}
 using(var ico=Icon.FromHandle(b.GetHicon()))using(var s=File.Create("Native/Clock.ico"))ico.Save(s);}
 }
 }
 static void ChooseTheme(Control root){foreach(Control child in root.Controls){if(child is Button&&child.Text=="暮山蓝")((Button)child).PerformClick();else ChooseTheme(child);}}
}
