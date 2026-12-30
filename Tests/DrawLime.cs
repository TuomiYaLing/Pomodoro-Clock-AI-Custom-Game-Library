using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
class DrawLime {
 static void Main(){foreach(var face in new[]{"lime","blink","smile","peach"})using(var b=new Bitmap(384,384))using(var g=Graphics.FromImage(b)){
  g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(2,2);bool pink=face=="peach";
  using(var outline=new Pen(Color.FromArgb(38,80,64),5){StartCap=LineCap.Round,EndCap=LineCap.Round})
  using(var fruit=new LinearGradientBrush(new Rectangle(0,30,192,151),pink?Color.PeachPuff:Color.FromArgb(244,255,187),pink?Color.Salmon:Color.FromArgb(162,216,105),90f))
  using(var leaf=new SolidBrush(Color.FromArgb(52,163,103)))using(var blush=new SolidBrush(Color.FromArgb(255,144,124))){
   g.DrawBezier(outline,94,52,94,30,89,19,75,13);using(var path=new GraphicsPath()){path.AddBezier(93,37,94,11,118,6,143,12);path.AddBezier(143,12,136,36,117,44,93,37);g.FillPath(leaf,path);g.DrawPath(outline,path);}
   g.FillEllipse(fruit,14,39,164,138);g.DrawEllipse(outline,14,39,164,138);
   g.FillEllipse(Brushes.FloralWhite,43,61,19,10);g.FillEllipse(Brushes.FloralWhite,67,56,7,6);
   foreach(int x in new[]{62,130}){g.FillEllipse(blush,x-12,115,24,11);if(face=="blink")g.DrawLine(outline,x-6,104,x+6,104);else if(face=="smile")g.DrawArc(outline,x-7,99,14,12,200,140);else{g.FillEllipse(outline.Brush,x-5,96,10,16);g.FillEllipse(Brushes.White,x-3,98,4,4);}}
   if(face=="smile"){g.FillEllipse(outline.Brush,85,110,22,20);g.FillEllipse(blush,89,119,14,8);}else g.DrawArc(outline,87,105,18,15,18,144);
   if(face!="peach")b.Save("CreatorKit/Skin/"+face+".png",ImageFormat.Png);
   if(face!="smile")b.Save("CreatorKit/Scene/"+face+".png",ImageFormat.Png);
  }
 }}
}
