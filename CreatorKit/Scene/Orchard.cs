using System;
using Shijian.SDK;
public sealed class Orchard:IExtension {
 string mode="ambient";int speed=135;bool spin=true;float dx=.8f,dy=.6f;
 int ping=-2000,last=-1;bool meeting;string tapped;
 static float Sin(double x){return (float)Math.Sin(x);}
 public Result Handle(Input e){
  if(e.Event=="frame")return new Result{Motion=Draw(e.Frame)};
  if(e.Event!="load"&&e.Event!="open"&&e.Event!="action")return new Result();
  if(e.Event=="action"){
   int value;if(int.TryParse(e.Text,out value)&&e.Action!="field:spin")speed=Math.Max(0,Math.Min(500,value));
   if(e.Action=="0")mode="ambient";if(e.Action=="1")mode="layer";if(e.Action=="2")mode="off";if(e.Action=="field:spin")spin=e.Text=="1";
  }
  return new Result{Animation=e.Event=="open"?null:mode,Page=new Page{Title="星果巡游  /  "+(mode=="ambient"?"漫游":mode=="off"?"休息":"伴随"),Body="漫游无需播放音乐。点伙伴试试！伴随模式只显示星光和两只小伙伴，可与节拍弹弹同时使用。",Buttons=new[]{"开始漫游","仅伴随","停止"},Fields=new[]{new Field{Id="speed",Kind="number",Label="漫游速度",Min=0,Max=500,Step=10,Value=speed},new Field{Id="spin",Kind="switch",Label="主角左右摇摆",Value=spin?1:0}}}};
 }
 MotionOutput Draw(FrameInput f){
  int now=f.ElapsedMs;if(now<last){ping=-2000;meeting=false;}last=now;
  if(f.HitX)dx=-dx;if(f.HitY)dy=-dy;
  bool near=f.Actors!=null&&Array.Exists(f.Actors,a=>a.TouchingPeer);
  if(f.Touched!=null||near&&!meeting){ping=now;tapped=f.Touched;}meeting=near;
  float jump=Math.Max(0,Sin(Math.Min(1,(now-ping)/650.0)*Math.PI));double t=now*.001;
  var o=new MotionOutput();if(mode=="ambient"){
   if(!f.Blocked){o.VelocityX=speed*dx;o.VelocityY=speed*dy;}
   o.Angle=spin?Sin(t*2.5)*13:0;o.ScaleY=1+.028f*Sin(t*4)+jump*.05f;
  }
  float x=80+68*Sin(t*1.4);
  o.Companions=new[]{
   new Companion{Id="a",Sprite="lime",X=-x,Y=42+9*Sin(t*3)-jump*(tapped=="a"?72:38),Size=52,Angle=12*Sin(t*3)+jump*18},
   new Companion{Id="b",Sprite="peach",X=x,Y=43-9*Sin(t*3)-jump*(tapped=="b"?72:38),Size=48,Mirror=true,Angle=-12*Sin(t*3)-jump*18}};
  o.Particles=new Particle[20];for(int i=0;i<20;i++){
   double a=t*.65+i*2.39996;float glow=(1+Sin(i+t*3))*.5f;
   o.Particles[i]=new Particle{X=(114+34*Sin(i*3.2)+jump*22)*Sin(a),Y=-18+(72+11*Sin(i))*Sin(a+1.571),Angle=(float)((t*40+i*18)%360),Opacity=80+(int)(170*glow),Size=3+glow*8+jump*4,Shape=i%3==0?"dot":"star",Color=i%2==0?"#FFC750":"#69D9BB"};
  }return o;
 }
}
