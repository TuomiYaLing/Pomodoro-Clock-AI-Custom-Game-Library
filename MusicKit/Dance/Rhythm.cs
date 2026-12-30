using System;
using Shijian.SDK;
public class Rhythm:IExtension {
 string mode="normal",profile="自定义";
 int[] custom={22,18,720};bool stops;
 int[] Values(){return profile=="轻快"?new[]{12,10,520}:profile=="热烈"?new[]{32,26,1350}:custom;}
 bool Set(string text){int a,b,c;var values=(text??"").Trim().Split(new[]{' ',',','，','/'},StringSplitOptions.RemoveEmptyEntries);
  if(values.Length!=3||!int.TryParse(values[0],out a)||!int.TryParse(values[1],out b)||!int.TryParse(values[2],out c)||a<0||a>40||b<0||b>40||c<80||c>2400)return false;
  custom=new[]{a,b,c};return true;
 }
 void Restore(string state){
  var s=state.Split('|');if(s.Length<2||!Set(s[1]))return;
  if(s[0]=="off"||s[0]=="party"||s[0]=="normal")mode=s[0];
  if(s.Length==2){if(s[1]=="22 18 240")custom[2]=720;else if(s[1]=="12 10 150")profile="轻快";else if(s[1]=="32 26 390")profile="热烈";}
  if(s.Length>=4){stops=s[2]=="1";if(s[3]=="轻快"||s[3]=="热烈")profile=s[3];}
 }
 readonly Random random=new Random();
 int beat,last=-1;long impact=-1000,restAt,until;float shape,wide,dx=.8f,dy=.6f;
 Result Animate(FrameInput f){
  var m=new MotionOutput();long now=f.ElapsedMs;
  if(now<=last||last<0){restAt=until=0;impact=-1000;beat=0;shape=wide=0;dx=.8f;dy=.6f;}
  last=f.ElapsedMs;
  if(mode=="normal"){
   if(f.Beat!=beat){beat=f.Beat;impact=now;}
   double age=now-impact,pulse=age<440?Math.Cos(age*Math.PI/137)*Math.Exp(-age/193):0;
   double target=Math.Max(-.26,Math.Min(.34,.14*f.Bass-.14*f.High+.045*f.Level+.23*pulse));
   shape+=(float)((target-shape)*(Math.Abs(target)>Math.Abs(shape)?.58:.29));wide+=(float)((.055*f.High-wide)*.4);
  }else if(mode=="party"){
   int[] v=Values();if(f.HitX)dx=-dx;if(f.HitY)dy=-dy;if(f.HitX||f.HitY)impact=now;
   if(stops){if(restAt==0)restAt=now+random.Next(3000,8001);if(now>=restAt){until=now+random.Next(400,1501);restAt=until+random.Next(3000,8001);}}
   else restAt=until=0;
   if(!f.Blocked&&now>=until){m.VelocityX=dx*v[2];m.VelocityY=dy*v[2];}
   double age=now-impact,period=Math.Max(225,510-v[2]*.16);
   double wave=age<210?Math.Cos(age*Math.PI*2/210):Math.Cos((age-210)*Math.PI*2/period);
   shape=(float)(wave*(wave>0?v[0]:v[1])*.01);wide=0;
  }
  m.ScaleX=1+shape*.34f+wide;m.ScaleY=1-shape;return new Result{Motion=m};
 }
 public Result Handle(Input e){
  if(e.Event=="frame"&&e.Frame!=null)return Animate(e.Frame);
  if(e.Event!="load"&&e.Event!="open"&&e.Event!="action")return new Result();
  if(e.Event=="load"&&e.State!=null)Restore(e.State);
  string tip="修改下方参数后点「启用自定义」，直接进入狂欢。";
  if(e.Event=="action")switch(e.Action){
   case "0":mode="normal";break;
   case "1":mode="party";break;
   case "2":mode="off";break;
   case "3":if(Set(e.Text)){mode="party";profile="自定义";tip="自定义已启用并保存，播放音乐后生效。";}else tip="参数无效，请按范围重新输入。";break;
   case "4":profile="轻快";mode="party";break;
   case "5":profile="热烈";mode="party";break;
   case "field:random":case "random":stops=e.Text=="1";tip=stops?"狂欢每移动 3–8 秒，随机停留 0.4–1.5 秒，继续弹跳。":"已关闭随机停留，鼠标靠近时仍可短暂停驻。";break;
  }
  int[] v=Values();string title=mode=="party"?"狂欢 · "+profile:mode=="normal"?"普通":"已关闭";
  var fields=new[]{new Field{Id="press",Label="挤压 %  (0–40)",Kind="number",Max=40,Step=1,Value=custom[0]},new Field{Id="stretch",Label="拉伸 %  (0–40)",Kind="number",Max=40,Step=1,Value=custom[1]},new Field{Id="speed",Label="速度  (80–2400)",Kind="number",Min=80,Max=2400,Step=40,Value=custom[2]},new Field{Id="random",Label="移动时随机停留",Kind="switch",Value=stops?1:0}};
  var r=new Result{Page=new Page{Title="节拍弹弹   /   "+title,Body="狂欢：挤压 "+v[0]+"%   拉伸 "+v[1]+"%   速度 "+v[2]+" px/s\r\n"+tip,Fields=fields,Primary=3,Buttons=new[]{"普通模式","狂欢模式","关闭律动","启用自定义","轻快  ·  520","热烈  ·  1350"}}};
  if(e.Event!="open"){r.State=mode+"|"+custom[0]+" "+custom[1]+" "+custom[2]+"|"+(stops?"1":"0")+"|"+profile;r.Animation=mode=="party"?"motion":mode=="normal"?"audio":"off";last=-1;}return r;
 }
}
