using System;
using System.Drawing;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Diagnostics;
using Shijian.SDK;

// The host owns drawing and hit testing. Extensions only see their own logical actors.
static class PetScene {
 sealed class Layer {
  public MotionOutput Last=new MotionOutput();public string Touch;
  public readonly Stopwatch Time=Stopwatch.StartNew();public int Sent;
 }
 static readonly Dictionary<ExtensionClient,Layer> layers=new Dictionary<ExtensionClient,Layer>();
 static readonly List<ExtensionClient> order=new List<ExtensionClient>();
 public static int Revision;
 public static bool Active{get{return order.Count!=0;}}
 public static bool Wide{get{return Active||(PetExtras.Animator!=null&&PetExtras.Animator.Wide);}}
 static void Require(bool b){if(!b)throw new System.IO.InvalidDataException("场景输出越界、素材不存在或未获授权");}
 static bool Valid(float x,float n){return x>=-n&&x<=n;}
 public static void Validate(PluginRuntime.Manifest m,MotionOutput o,object client){
  if(o==null)return;
  Require(Valid(o.Angle,360)&&(o.Angle==0||m.Allows("pet.rotate")));
  Require(o.Sprite==null||(m.Allows("pet.assets")&&SceneArt.Has(client,o.Sprite)));
  if(o.Particles!=null){Require(m.Allows("pet.particles")&&o.Particles.Length<=64);
   foreach(var p in o.Particles)Require(p!=null&&Valid(p.X,240)&&Valid(p.Y,180)&&p.Size>=1&&p.Size<=36&&Valid(p.Angle,360)&&p.Opacity>=0&&p.Opacity<=255&&Regex.IsMatch(p.Color??"",@"\A#[0-9A-Fa-f]{6}\z")&&(p.Shape=="dot"||p.Shape=="star"||p.Shape=="square"||p.Shape=="ring")&&(p.Sprite==null||SceneArt.Has(client,p.Sprite)));
  }
  if(o.Companions!=null){Require(m.Allows("pet.companions")&&o.Companions.Length<=4);var ids=new HashSet<string>();
   foreach(var a in o.Companions)Require(a!=null&&a.Id!="main"&&Regex.IsMatch(a.Id??"",@"\A[a-z][a-z0-9_]{0,23}\z")&&ids.Add(a.Id)&&Valid(a.X,210)&&Valid(a.Y,140)&&a.Size>=12&&a.Size<=96&&Valid(a.Angle,360)&&(a.Sprite==null||SceneArt.Has(client,a.Sprite)));
  }
 }
 public static void Accept(ExtensionClient client,Result r){
  if(r.Animation!=null){Remove(client);if(r.Animation=="layer"){layers.Add(client,new Layer());order.Add(client);Revision++;}}
  Layer layer;if(r.Motion!=null&&layers.TryGetValue(client,out layer))layer.Last=r.Motion;
 }
 public static void Remove(ExtensionClient c){if(layers.Remove(c)){order.Remove(c);Revision++;}}
 public static void Pump(bool playing,bool blocked){
  foreach(var c in order){var l=layers[c];try{
   c.PumpFrame(null);if(!c.FrameReady)continue;int now=(int)Math.Min(int.MaxValue,l.Time.ElapsedMilliseconds);
   var f=new FrameInput{Playing=playing,Blocked=blocked,ElapsedMs=now,DeltaMs=Math.Min(100,now-l.Sent),Touched=l.Touch,Actors=States(l.Last)};
   c.PumpFrame(f);l.Touch=null;l.Sent=now;
  }catch(Exception e){c.FrameFailure=e;}}
 }
 static readonly Companion[] empty=new Companion[0];
 public static CompanionState[] States(MotionOutput o){
  var list=o.Companions??empty;var result=new CompanionState[list.Length];
  for(int i=0;i<list.Length;i++){var a=list[i];float radius=66+a.Size/2;
   var state=result[i]=new CompanionState{Id=a.Id,X=a.X,Y=a.Y,Size=a.Size,NearMain=a.X*a.X+a.Y*a.Y<=radius*radius};
   foreach(var b in list)if(a!=b){float x=a.X-b.X,y=a.Y-b.Y,r=(a.Size+b.Size)/2;if(x*x+y*y<=r*r)state.TouchingPeer=true;}
  }return result;
 }
 public static void MainTap(){foreach(var l in layers.Values)l.Touch="main";}
 public static string Hit(MotionOutput o,PointF p){var list=o.Companions??empty;for(int i=list.Length-1;i>=0;i--){var a=list[i];float x=p.X-a.X,y=p.Y-a.Y;if(x*x+y*y<=a.Size*a.Size*.25f)return a.Id;}return null;}
 public static bool HitLayer(PointF p,bool commit){for(int i=order.Count-1;i>=0;i--){var layer=layers[order[i]];string id=Hit(layer.Last,p);if(id!=null){if(commit)layer.Touch=id;return true;}}return false;}
 public static void DrawLayers(Graphics g,PointF center,long now){foreach(var c in order)Draw(g,center,c,layers[c].Last,now);}
 public static void Draw(Graphics g,PointF center,object client,MotionOutput o,long now){
  if(o.Particles!=null)foreach(var p in o.Particles){if(p.Opacity==0)continue;var saved=g.Save();try{
   g.TranslateTransform(center.X+p.X,center.Y+p.Y);g.RotateTransform(p.Angle);float r=p.Size/2;
   var image=SceneArt.Get(client,p.Sprite,now);if(image!=null){
    using(var attr=new System.Drawing.Imaging.ImageAttributes()){
     var matrix=new System.Drawing.Imaging.ColorMatrix();matrix.Matrix33=p.Opacity/255f;attr.SetColorMatrix(matrix);
     g.DrawImage(image,new[]{new PointF(-r,-r),new PointF(r,-r),new PointF(-r,r)},new RectangleF(0,0,image.Width,image.Height),GraphicsUnit.Pixel,attr);
    }continue;
   }
   int rgb=int.Parse(p.Color.Substring(1),NumberStyles.HexNumber,CultureInfo.InvariantCulture);
   using(var brush=new SolidBrush(Color.FromArgb(p.Opacity,Color.FromArgb(rgb)))){
    if(p.Shape=="star"){var pts=new PointF[8];for(int i=0;i<8;i++){double a=i*Math.PI/4;float k=i%2==0?r:r*.33f;pts[i]=new PointF((float)Math.Cos(a)*k,(float)Math.Sin(a)*k);}g.FillPolygon(brush,pts);}
    else if(p.Shape=="square")g.FillRectangle(brush,-r,-r,p.Size,p.Size);
    else if(p.Shape=="ring"){using(var pen=new Pen(brush,1.4f))g.DrawEllipse(pen,-r,-r,p.Size,p.Size);}
    else g.FillEllipse(brush,-r,-r,p.Size,p.Size);
   }
  }finally{g.Restore(saved);}}
  foreach(var c in o.Companions??empty){var saved=g.Save();try{
   g.TranslateTransform(center.X+c.X,center.Y+c.Y);g.RotateTransform(c.Angle);g.ScaleTransform((c.Mirror?-1:1)*c.Size/64,c.Size/64);
   var pic=SceneArt.Get(client,c.Sprite,now);if(pic!=null){float k=64f/Math.Max(pic.Width,pic.Height);g.DrawImage(pic,-pic.Width*k/2,-pic.Height*k/2,pic.Width*k,pic.Height*k);}
   else{using(var brush=new SolidBrush(Color.FromArgb(255,177,92)))g.FillEllipse(brush,-31,-28,62,56);g.FillEllipse(Brushes.DarkSlateGray,-14,-6,5,8);g.FillEllipse(Brushes.DarkSlateGray,9,-6,5,8);g.FillEllipse(Brushes.SeaGreen,-4,-32,16,8);}
  }finally{g.Restore(saved);}}
 }
}
