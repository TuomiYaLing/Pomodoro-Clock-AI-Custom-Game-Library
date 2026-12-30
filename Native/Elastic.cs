using System;
using System.Drawing;

// All distances are logical pixels, before desktop scaling and horizontal mirroring.
sealed class Elastic {
 public const int Duration=460;
 long start;float x,y;bool holding,squash,running;
 public bool Running{get{return running;}}
 public bool Holding{get{return holding;}}
 public void Clear(){holding=squash=running=false;x=y=0;}
 public void Press(long now){Clear();start=now;squash=running=true;}
 public void Pull(float dx,float dy){holding=running=true;squash=false;x=dx;y=dy;}
 public void Release(long now){if(holding){holding=false;start=now;}}
 public bool Advance(long now){if(!running||holding)return false;if(now-start>=Duration)Clear();return true;}
 public RectangleF Bounds(RectangleF r,Config c,long now){
  if(!running)return r;
  double t=Math.Max(0,now-start);if(!holding&&t>=Duration)return r;
  if(squash){
   // Peak at 80 ms, then a smaller overshoot and a damped return.
   float pulse=(float)(t<80?Math.Sin(t*Math.PI/160):Math.Cos((t-80)*Math.PI/125)*Math.Exp(-(t-80)/82));
   float k=Math.Min(40,Math.Max(0,c.squeeze))*.01f*pulse;
   float dw=r.Width*k*.36f;return new RectangleF(r.X-dw/2,r.Y+r.Height*k,r.Width+dw,r.Height*(1-k));
  }
  double d=Math.Sqrt(x*x+y*y);if(d<.001)return r;
  double gain=Math.Min(40,Math.Max(0,c.stretch))*.01*Math.Tanh(d/75);
  if(!holding)gain*=Math.Cos(t*Math.PI/137)*Math.Exp(-t/90);
  float fx=(float)(x/d),fy=(float)(y/d),k2=(float)gain;
  float w=r.Width*(1+k2*(fx*fx-.25f*fy*fy)),h=r.Height*(1+k2*(fy*fy-.25f*fx*fx));
  return new RectangleF(r.X+(r.Width-w)/2+r.Width*k2*fx*.40f,r.Y+(r.Height-h)/2+r.Height*k2*fy*.40f,w,h);
 }
}

static class PetFont {
 public const string Default="Microsoft YaHei UI";
 public static Font Make(string name,float size,bool bold){
  try{using(var family=new FontFamily(string.IsNullOrWhiteSpace(name)?Default:name)){
   var style=bold&&family.IsStyleAvailable(FontStyle.Bold)?FontStyle.Bold:FontStyle.Regular;
   if(family.IsStyleAvailable(style))return new Font(family,size,style,GraphicsUnit.Pixel);
  }}catch(ArgumentException){}
  return new Font(Default,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
 }
}
