using System;
using Shijian.SDK;
public class LyricBubble:IExtension {
 bool on=true;int offset;
 public Result Handle(Input e){
  if(e.Event!="load"&&e.Event!="open"&&e.Event!="action")return new Result();
  if(e.Event=="load"&&e.State!=null){var s=e.State.Split('|');int n;if(s.Length==2&&int.TryParse(s[1],out n)){on=s[0]=="on";offset=Math.Max(-10000,Math.Min(10000,n));}}
  string special=null;
  if(e.Event=="action")switch(e.Action){case "0":on=!on;break;case "1":on=true;special="import";break;case "2":on=true;special="refresh";break;case "3":offset=Math.Min(10000,offset+250);break;case "4":offset=Math.Max(-10000,offset-250);break;case "5":offset=0;break;}
  string state=on?"on":"off";
  var r=new Result{Page=new Page{Title="歌词气泡   /   "+(on?"已开启":"已关闭"),Body="请开启「显示对话」。跟随遥控器当前曲目与进度匹配本地 LRC。纯音乐或无歌词时显示 ♪ ♫，暂停恢复对话。\r\n歌词校准："+(offset>0?"提前 ":offset<0?"延后 ":"")+Math.Abs(offset)+" 毫秒",Buttons=new[]{on?"关闭歌词":"开启歌词","导入 LRC","重新匹配","提前 0.25 秒","延后 0.25 秒","重置时间"}}};
  if(e.Event!="open"){r.State=state+"|"+offset;r.LyricMode=special??state;r.LyricOffset=offset;}return r;
 }
}
