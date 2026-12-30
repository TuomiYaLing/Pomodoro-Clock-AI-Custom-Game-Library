using System;
using Shijian.SDK;
namespace Garden {
 public sealed class Flower:IExtension {
  string name="薄荷";int drops=3,growth,flowers,clicks;
  public Result Handle(Input e){
   var result=new Result();string note="轻触伙伴可攒水滴，每次休息奖励 3 滴。";
   if(e.Event=="load"&&!string.IsNullOrEmpty(e.State)){
    string[] a=e.State.Split('|');if(a.Length==5){name=a[0];int.TryParse(a[1],out drops);int.TryParse(a[2],out growth);int.TryParse(a[3],out flowers);int.TryParse(a[4],out clicks);}
   }
   if(e.Event=="touch"){
    clicks++;if(clicks%3==0){drops++;result.Speech=name+"收到了 1 滴水！";result.Plate="#D6EEE3";}
   }
   if(e.Event=="rest"){drops+=3;result.Speech="专注奖励：水滴 +3";}
   if(e.Event=="action")switch(e.Action){
    case "0":if(growth>=100)note="已经开花了，可以收获！";else if(drops==0)note="没有水滴了，摸摸伙伴吧。";else{drops--;growth=Math.Min(100,growth+20+flowers%4*5);note=growth==100?"花开啦！":"浇水成功。";}break;
    case "1":if(growth<100)note="还没有开花。";else{flowers++;growth=0;drops+=2;note="收获一朵花，返还 2 滴水。";}break;
    case "2":string n=(e.Text??"").Trim().Replace("|","");if(n.Length>0&&n.Length<=10){name=n;note="这是你的"+name+"。";}else note="请填写 1–10 个字。";break;
   }
   string stage=growth==0?"种子":growth<45?"发芽":growth<80?"展叶":growth<100?"含苞":"盛开";
   result.Page=new Page{Title=name+"  ·  "+stage,Body="水滴  "+drops+"     /     收获  "+flowers+" 朵     /     生长  "+growth+"%\r\n\r\n"+note,Progress=growth,InputHint="给植物取名（最多 10 个字）",Buttons=new[]{"浇水","收获","改名"}};
   result.State=string.Join("|",new[]{name,drops.ToString(),growth.ToString(),flowers.ToString(),clicks.ToString()});return result;
  }
 }
}
