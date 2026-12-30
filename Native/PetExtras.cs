using System;
using System.Drawing;
using System.IO;
using Shijian.SDK;

// Owner-bound settings on the desktop UI thread. Neither PCM nor lyric text crosses the SDK.
static class PetExtras {
 static object dancer,reader;
 public static ExtensionClient Animator;
 public static MotionOutput Pose=new MotionOutput();
 public static int Revision;
 static bool Range(float v,float lo,float hi){return v>=lo&&v<=hi;}
 public static string Mode {get;private set;}
 public static int Squash,Stretch,Speed,Offset;
 public static bool RandomStops;
 public static string AudioError="";
 public static Action ImportLyrics;
 static LyricTimeline lyrics;
 public static readonly string Folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Music");
 public static void Validate(PluginRuntime.Manifest m,string ev,Result r){
  if(r.Animation!=null){
   bool layer=m.Allows("pet.idle")&&(m.Allows("pet.companions")||m.Allows("pet.particles"));
   bool legal=r.Animation=="layer"&&layer||r.Animation=="off"&&layer||m.Allows("pet.transform")&&
    (r.Animation=="off"||r.Animation=="motion"||r.Animation=="ambient"&&m.Allows("pet.idle")||r.Animation=="audio"&&m.Allows("audio.bands"));
   if((ev!="load"&&ev!="action")||r.DanceMode!=null||!legal)throw new InvalidDataException("未授权的动画或音频请求");
  }
  if(ev=="frame"&&(r.State!=null||r.Page!=null||r.Music!=null||r.Speech!=null||r.Plate!=null))throw new InvalidDataException("帧事件仅能返回运动参数");
  var a=r.Motion;if(a!=null&&(ev!="frame"||(!m.Allows("pet.transform")&&(a.ScaleX!=1||a.ScaleY!=1||a.Angle!=0||a.Sprite!=null||a.VelocityX!=0||a.VelocityY!=0))||!Range(a.ScaleX,.6f,1.4f)||!Range(a.ScaleY,.6f,1.4f)||!Range(a.VelocityX,-2400,2400)||!Range(a.VelocityY,-2400,2400)||((a.VelocityX!=0||a.VelocityY!=0)&&!m.Allows("pet.move"))))throw new InvalidDataException("运动越界或未授权");
  if(r.DanceMode==null&&r.LyricMode==null)return;
  if(ev!="load"&&ev!="action")throw new InvalidDataException("仅允许在加载或操作面板时切换效果");
  if(r.DanceMode!=null&&(!m.Allows("pet.dance")||Array.IndexOf(new[]{"normal","party","off"},r.DanceMode)<0||r.Stretch<0||r.Stretch>40||r.Squash<0||r.Squash>40||r.Speed<80||r.Speed>2400))throw new InvalidDataException("未授权的律动或参数越界");
  if(r.LyricMode!=null&&(!m.Allows("pet.lyrics")||Array.IndexOf(new[]{"on","off","refresh","import"},r.LyricMode)<0||r.LyricOffset < -10000||r.LyricOffset>10000||(r.LyricMode=="import"&&ev!="action")))throw new InvalidDataException("未授权的歌词或参数越界");
 }
 public static void Accept(object source,Result r){
  if(r.Animation=="layer"&&source==dancer){dancer=null;Animator=null;Mode=null;Revision++;}
  if(r.Animation!=null&&r.Animation!="layer"&&(r.Animation!="off"||source==dancer)){
   dancer=source;Animator=r.Animation=="off"?null:source as ExtensionClient;Mode=r.Animation;Pose=new MotionOutput();Revision++;
  }
  if(r.Motion!=null&&source==Animator)Pose=r.Motion;
  if(r.DanceMode!=null){Animator=null;Revision++;}
  if(r.DanceMode!=null){dancer=source;Mode=r.DanceMode;Squash=r.Squash;Stretch=r.Stretch;Speed=r.Speed;RandomStops=r.RandomStops;}
  if(r.LyricMode!=null){reader=source;Offset=r.LyricOffset;
   if(r.LyricMode=="off")lyrics=null;
   else {if(lyrics==null)lyrics=new LyricTimeline(Folder);if(r.LyricMode=="refresh")lyrics.Refresh();if(r.LyricMode=="import"&&ImportLyrics!=null)ImportLyrics();}
  }
  if(r.Page!=null){
    if(dancer==source&&(Mode=="normal"||Mode=="audio")&&AudioError!="")r.Page.Body+="\r\n音频设备暂不可用，请检查默认输出。";
   if(reader==source&&lyrics!=null)r.Page.Body+="\r\n"+lyrics.Status;
  }
 }
 public static void Remove(object source){if(dancer==source){Mode=null;dancer=null;Animator=null;Revision++;AudioError="";}if(reader==source){reader=null;lyrics=null;}}
  public static void RefreshLyrics(){if(lyrics!=null)lyrics.Refresh();}
  static readonly string[] notes={"♪","♪  ♫","♫  ♪  ♫","♫  ♪"};
  static readonly System.Diagnostics.Stopwatch noteClock=System.Diagnostics.Stopwatch.StartNew();
  static bool Instrumental(string line){
   if(string.IsNullOrWhiteSpace(line))return true;
   string tag=line.Trim(' ','[',']','【','】','(',')','（','）');
   return tag=="纯音乐"||tag=="纯音乐，请欣赏"||tag=="纯音乐，请欣赏。"||tag=="纯音乐,请欣赏"||tag=="无歌词"||tag.Equals("instrumental",StringComparison.OrdinalIgnoreCase);
  }
  public static string Line(DesktopPlayback bar){
   if(lyrics==null||!bar.Playing||bar.Error!="")return null;
   string line=null;
   try{line=lyrics.Line(bar.Title,bar.LyricPosition,Offset);}catch(IOException){}catch(UnauthorizedAccessException){}
   return Instrumental(line)?notes[(noteClock.ElapsedMilliseconds/600)%notes.Length]:line;
 }
}

// Positions are relative to the visible clock; transparent drag padding is not a wall.
sealed class DanceMotion {
 // Legacy pet.dance compatibility only. New plug-ins supply scale and speed per frame.
 public float ZoomX=1,ZoomY=1;
 public bool Driven;
 public double X,Y,Vx,Vy;
 public float Shape,WidthPulse;
 long last,beatAt=-1000;int serial;
 readonly Random random=new Random();long nextRest,restUntil;
 public void Begin(long now,Point p){X=p.X;Y=p.Y;Vx=.8;Vy=.6;last=now;Shape=WidthPulse=0;beatAt=now-1000;serial=0;nextRest=restUntil=0;}
 static bool Reflect(ref double p,ref double v,int lo,int hi){
  if(hi<=lo){p=lo;return false;}
  if(p<lo){p=Math.Min(hi,lo+(lo-p));v=Math.Abs(v);return true;}
  if(p>hi){p=Math.Max(lo,hi-(p-hi));v=-Math.Abs(v);return true;}return false;
 }
 public void Party(long now,Rectangle limits,bool freeze){
  double dt=Math.Min(.064,Math.Max(0,now-last)/1000.0);last=now;
  if(!PetExtras.RandomStops)nextRest=restUntil=0;
  else{
   if(nextRest==0)nextRest=now+random.Next(3000,8001);
   if(now>=nextRest){restUntil=now+random.Next(400,1501);nextRest=restUntil+random.Next(3000,8001);}
   freeze|=now<restUntil;
  }
  if(!freeze){X+=Vx*dt*PetExtras.Speed;Y+=Vy*dt*PetExtras.Speed;}
  bool hit=Reflect(ref X,ref Vx,limits.Left,limits.Right)|Reflect(ref Y,ref Vy,limits.Top,limits.Bottom);
  if(hit)beatAt=now;
  double period=Math.Max(225,510-PetExtras.Speed*.16);
  double wave=now-beatAt<210?Math.Cos((now-beatAt)*Math.PI*2/210):Math.Cos((now-beatAt-210)*Math.PI*2/period);
  Shape=(float)(wave*(wave>0?PetExtras.Squash:PetExtras.Stretch)*.01);WidthPulse=0;
 }
 public void Normal(long now,float level,float bass,float high,int beat){
  if(beat!=serial){serial=beat;beatAt=now;}
  double t=now-beatAt;
  double pulse=t>=0&&t<440?Math.Cos(t*Math.PI/137)*Math.Exp(-t/193):0;
  double target=Math.Min(.34,Math.Max(-.26,.14*bass-.14*high+.045*level+.23*pulse));
  Shape+=(float)((target-Shape)*(Math.Abs(target)>Math.Abs(Shape)?.58:.29));
  WidthPulse+=(float)((.055*high-WidthPulse)*.4);
 }
 public RectangleF Transform(RectangleF r){
  float w=Math.Min(240,r.Width*(Driven?ZoomX:1+Shape*.34f+WidthPulse));
  float h=r.Height*(Driven?ZoomY:1-Shape);
  return new RectangleF(r.X+(r.Width-w)/2,r.Bottom-h,w,h);
 }
}
