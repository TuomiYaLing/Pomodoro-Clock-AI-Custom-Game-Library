using Shijian.SDK;
public sealed class Online:IExtension {
 public Result Handle(Input e){
  if(e.Event=="action"){
   if(e.Action=="0")return new Result{OpenTool="netease"};
   if(e.Action=="1")return new Result{OpenTool="qq"};
    if(e.Action=="2")return new Result{OpenTool="kugou"};
    if(e.Action=="3")return new Result{OpenTool="webfollow"};
    if(e.Action=="4")return new Result{OpenTool="weblocal"};
  }
  if(e.Event!="load"&&e.Event!="open")return new Result();
  return new Result{Page=new Page{Title="在线音乐  /  桌宠联动",Body="选择平台，在内置网页开始播放，桌宠将显示曲名和进度。切歌、拖动取决于网页支持。\r\n\r\n可最小化网页，关闭后回到本地。外部浏览器请用系统音乐插件。",Buttons=new[]{"网易云音乐","QQ 音乐","酷狗音乐","同步到桌宠","切回本地"}}};
 }
}
