using System;
using Shijian.SDK;
public sealed class Breathing:IExtension {
 int amount=6;
 public Result Handle(Input e){
  if(e.Event=="frame"&&e.Frame!=null){
   float wave=(float)Math.Sin(e.Frame.ElapsedMs*Math.PI/1400)*amount/100;
   return new Result{Motion=new MotionOutput{ScaleX=1-wave*.35f,ScaleY=1+wave}};
  }
  if(e.Event!="open"&&e.Event!="load"&&e.Event!="action")return new Result();
  bool off=e.Action=="1";int n;
  if(e.Action=="0"&&int.TryParse(e.Text,out n))amount=Math.Max(1,Math.Min(20,n));
  return new Result{Animation=e.Event=="open"?null:off?"off":"motion",Page=new Page{
   Title="呼吸伙伴",Body="调整幅度，播放音乐后查看桌宠。",Buttons=new[]{"启用","停止"},
   Fields=new[]{new Field{Id="strength",Kind="number",Label="幅度 %",Min=1,Max=20,Step=1,Value=amount}}
  }};
 }
}
