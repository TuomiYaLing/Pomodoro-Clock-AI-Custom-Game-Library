using Shijian.SDK;
public sealed class Remote:IExtension {
 public Result Handle(Input e){
  if(e.Event=="action"&&e.Action=="0")return new Result{OpenTool="sessions"};
  if(e.Event=="action"&&e.Action=="1")return new Result{OpenTool="follow"};
  if(e.Event=="action"&&e.Action=="2")return new Result{OpenTool="local"};
  if(e.Event!="load"&&e.Event!="open")return new Result();
  return new Result{Page=new Page{Title="音乐遥控器 · 桌面接管",Body="启动后自动暂停本地音乐，原桌面音乐条改为控制系统音乐。未发现播放会话时显示等待。\r\n关闭控制台仍可同步。选「切回本地」恢复原歌单。",Buttons=new[]{"打开控制台","同步桌面","切回本地"}}};
 }
}
