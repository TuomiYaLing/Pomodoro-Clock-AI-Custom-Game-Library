using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Session=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

// All WinRT calls run on a worker. Buttons target the displayed session, never a newly selected default.
sealed class MediaConsole : Form {
 readonly ComboBox sources=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
 readonly Label title=new Label(),artist=new Label(),time=new Label(),notice=new Label(),vol=new Label();
 readonly PictureBox art=new PictureBox{SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(225,235,221)};
 readonly TrackBar seek=new TrackBar{Minimum=0,Maximum=1000,TickStyle=TickStyle.None,AutoSize=false};
 readonly CheckBox link=new CheckBox{Text="休息 / 暂停时暂停，返回专注只恢复由我暂停的会话"};
 readonly Timer timer=new Timer{Interval=500};
 readonly DesktopPlayback desktop;
 readonly CheckBox sync=new CheckBox{Text="同步到桌面音乐条（关闭窗口后继续）"};
 public void Synchronize(bool enabled){sync.Checked=enabled;}
 Button prev,next,toggle,minus,plus;
 bool updating,busy,drag,playing,closed; long length; string lastArt=""; Session displayed,pausedByClock; string wanted;
 readonly Queue<Action> backlog=new Queue<Action>();
 class Option { public string Name;public Session Target; public override string ToString(){return Name;} }
  class Info {
   public double Rate;
  public Session Target;public List<Option> List=new List<Option>();public string Song="",Artist="",Key="",Message="";public long Len,Pos;public bool Playing,CanToggle,Next,Prev,Seek;public int Volume=-1;public byte[] Cover;
 }
 static T Wait<T>(IAsyncOperation<T> op){
  for(int i=0;i<180&&(int)op.Status==0;i++)System.Threading.Thread.Sleep(10);
  if((int)op.Status==0){op.Cancel();throw new TimeoutException("客户端暂未响应");}return op.GetResults();
 }
 static string Friendly(string id){string n=id.ToLowerInvariant();foreach(string pair in new[]{"cloudmusic|网易云音乐","qqmusic|QQ 音乐","kugou|酷狗音乐","sodamusic|汽水音乐","spotify|Spotify","msedge|Edge","chrome|Chrome"}){var parts=pair.Split('|');if(n.Contains(parts[0]))return parts[1];}return Path.GetFileName(id);}
 static byte[] Cover(GlobalSystemMediaTransportControlsSessionMediaProperties p){
  try{if(p.Thumbnail!=null)using(var stream=Wait(p.Thumbnail.OpenReadAsync())){
   if(stream.Size==0||stream.Size>2097152)return null;
   using(var reader=new DataReader(stream.GetInputStreamAt(0))){uint size=Wait(reader.LoadAsync((uint)stream.Size));byte[] data=new byte[size];reader.ReadBytes(data);return data;}
  }}catch{}return null;
 }
 Manager manager;
 Info Fetch(Session selected,bool manual,string cached){
  if(manager==null)manager=Wait(Manager.RequestAsync());var result=new Info();var current=manager.GetCurrentSession();int i=0;
  foreach(var s in manager.GetSessions())result.List.Add(new Option{Target=s,Name=(++i)+"   "+Friendly(s.SourceAppUserModelId)});
  var active=manual?selected:current;
  if(manual&&!result.List.Any(x=>x.Target==active)){result.Message="所选会话已关闭，请重新选择";return result;}
  if(!manual&&active==null&&result.List.Count>0)active=result.List[0].Target;
  if(active==null){result.Message="未发现媒体会话，请先在客户端播放音乐";return result;}
  result.Target=active;var playback=active.GetPlaybackInfo();var caps=playback.Controls;
  result.Playing=playback.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
  result.CanToggle=(result.Playing?caps.IsPauseEnabled:caps.IsPlayEnabled)||caps.IsPlayPauseToggleEnabled;
  result.Next=caps.IsNextEnabled;result.Prev=caps.IsPreviousEnabled;
  try{var timeline=active.GetTimelineProperties();result.Len=(long)timeline.EndTime.TotalMilliseconds;result.Pos=(long)timeline.Position.TotalMilliseconds;
   result.Rate=playback.PlaybackRate??1;
   if(result.Playing&&timeline.LastUpdatedTime.Year>=2000){var elapsed=(DateTimeOffset.UtcNow-timeline.LastUpdatedTime).TotalMilliseconds;if(elapsed>0&&elapsed<86400000)result.Pos+=(long)(elapsed*result.Rate);}
   result.Pos=Math.Max(0,result.Len>0?Math.Min(result.Len,result.Pos):result.Pos);result.Seek=caps.IsPlaybackPositionEnabled&&result.Len>0;
  }catch{}
  if(cached!=null)result.Volume=AppVolume.Change(active.SourceAppUserModelId,0);
  try{var p=Wait(active.TryGetMediaPropertiesAsync());result.Song=p.Title;result.Artist=p.Artist;result.Key=active.SourceAppUserModelId+"\n"+p.Title+"\n"+p.Artist;if(cached!=null&&result.Key!=cached)result.Cover=Cover(p);}catch{result.Message="客户端未提供曲目信息";}
  return result;
 }
 static string Stamp(long ms){return (ms/60000)+":"+(ms/1000%60).ToString("00");}
 public MediaConsole(DesktopPlayback bar=null){
  desktop=bar;
  Text="柿间  /  系统音乐";ClientSize=new Size(504,391);AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
  BackColor=Color.FromArgb(255,250,242);ForeColor=Color.FromArgb(26,68,56);Font=new Font("Microsoft YaHei UI",14,GraphicsUnit.Pixel);
  Put(sources,24,20,456,30);sources.Items.Add("自动跟随 Windows 当前播放器");sources.SelectedIndex=0;
  Put(art,24,65,104,104);Put(title,146,71,334,36);title.Font=new Font(Font.FontFamily,19,FontStyle.Bold,GraphicsUnit.Pixel);Put(artist,146,110,330,26);Put(time,146,141,330,24);
  Put(seek,17,181,470,29);prev=Btn("上一首",24,218,99,()=>Command("prev",0));toggle=Btn("播放",132,218,99,()=>Command("toggle",0));next=Btn("下一首",240,218,99,()=>Command("next",0));
  minus=Btn("−",352,218,36,()=>Command("vol",-5));plus=Btn("+",444,218,36,()=>Command("vol",5));Put(vol,389,226,55,26);vol.TextAlign=ContentAlignment.MiddleCenter;
  Put(link,24,268,460,28);Put(sync,24,296,460,28);Put(notice,24,334,456,48);notice.ForeColor=Color.FromArgb(122,81,56);
  sync.Enabled=desktop!=null;
  sync.CheckedChanged+=delegate{
   if(desktop==null)return;
   if(sync.Checked){desktop.Follow(this,delegate{sync.Checked=false;});timer.Start();RefreshLater();}
   else{desktop.Release(this);if(!Visible)timer.Stop();}
  };
  FormClosing+=delegate(object sender,FormClosingEventArgs e){if(sync.Checked&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;link.Checked=false;Hide();}};
  sources.SelectedIndexChanged+=delegate{if(!updating){if(desktop!=null)desktop.Clear(this);displayed=pausedByClock=null;wanted=null;lastArt="";ReplaceCover(null);DisableActions();RefreshLater();}};
  link.CheckedChanged+=delegate{pausedByClock=null;wanted=null;};seek.MouseDown+=delegate{drag=true;};seek.MouseUp+=delegate{drag=false;Command("seek",length*seek.Value/1000);};seek.KeyUp+=delegate{Command("seek",length*seek.Value/1000);};
  DisableActions();VisibleChanged+=delegate{if(Visible&&!closed){timer.Start();RefreshLater();}};timer.Tick+=delegate{RefreshLater();};
 }
 void Put(Control c,int x,int y,int w,int h){c.SetBounds(x,y,w,h);var l=c as Label;if(l!=null){l.AutoEllipsis=true;l.UseMnemonic=false;}Controls.Add(c);}
 Button Btn(string text,int x,int y,int width,Action action){var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(219,235,222)};b.FlatAppearance.BorderSize=0;Put(b,x,y,width,41);b.Click+=delegate{action();};return b;}
 void DisableActions(){prev.Enabled=toggle.Enabled=next.Enabled=minus.Enabled=plus.Enabled=seek.Enabled=false;}
 void ShowInfo(Info r){
  if(!sources.DroppedDown){updating=true;var choice=sources.SelectedItem as Option;sources.BeginUpdate();sources.Items.Clear();sources.Items.Add("自动跟随 Windows 当前播放器");int index=0;
   foreach(var o in r.List){int i=sources.Items.Add(o);if(choice!=null&&choice.Target==o.Target)index=i;}sources.SelectedIndex=index;sources.EndUpdate();updating=false;}
  displayed=r.Target;playing=r.Playing;length=r.Len;
  if(sync.Checked&&desktop!=null){
   if(displayed==null)desktop.Clear(this);
   else{
    string text=string.IsNullOrWhiteSpace(r.Song)?"系统音乐":r.Song;
    if(!string.IsNullOrWhiteSpace(r.Artist))text+=" · "+r.Artist;
    desktop.Publish(this,text.Replace('\n',' ').Replace('\r',' '),r.Len,r.Pos,r.Playing,r.CanToggle,r.Prev,r.Next,r.Seek,Command,r.Rate);
   }
  }
  if(!Visible){lastArt="";return;}
  title.Text=string.IsNullOrEmpty(r.Song)?(r.Target==null?"等待播放":"未提供歌名"):r.Song;artist.Text=r.Artist;
  time.Text=r.Target==null?"":(playing?"播放中   ":"已停止或暂停   ")+(length>0?Stamp(r.Pos)+" / "+Stamp(length):"无时间信息");
  if(!drag)seek.Value=length>0?(int)Math.Min(1000,1000.0*r.Pos/length):0;
  toggle.Text=playing?"暂停":"播放";toggle.Enabled=r.CanToggle;prev.Enabled=r.Prev;next.Enabled=r.Next;seek.Enabled=r.Seek;
  vol.Text=r.Volume<0?"—":r.Volume+"%";minus.Enabled=plus.Enabled=r.Volume>=0;
  if(r.Key!=lastArt||r.Target==null){ReplaceCover(r.Cover);lastArt=r.Key;}
  notice.Text=r.Message!=""?r.Message:r.Target==null?"等待媒体会话":(r.List.FirstOrDefault(x=>x.Target==r.Target)??new Option{Name="系统会话"}).Name+(r.Volume<0?"  ·  无法唯一匹配应用音量":"  ·  仅调节此应用音量");
 }
 void ReplaceCover(byte[] data){var old=art.Image;art.Image=null;if(old!=null)old.Dispose();if(data!=null)try{using(var stream=new MemoryStream(data))using(var img=Image.FromStream(stream))if(img.Width<=4096&&img.Height<=4096)art.Image=new Bitmap(img,104,104);}catch{}}
 async void RefreshLater(){if(busy||closed||sources.DroppedDown||drag)return;busy=true;var option=sources.SelectedItem as Option;var cache=Visible?lastArt:null;
  try{var info=await Task.Run(()=>Fetch(option==null?null:option.Target,option!=null,cache));if(!closed&&option==(sources.SelectedItem as Option))ShowInfo(info);}
  catch(Exception e){if(!closed){if(desktop!=null)desktop.Clear(this);manager=null;displayed=null;DisableActions();notice.Text="等待系统媒体服务："+e.Message;}}
  finally{Finish();}
 }
 void Finish(){busy=false;if(closed)return;if(backlog.Count>0){backlog.Dequeue()();return;}if(wanted!=null){string ev=wanted;wanted=null;ClockEvent(ev);}}
 public void ClockEvent(string ev){if(!link.Checked||closed)return;
  if(ev!="pause"&&ev!="rest"&&ev!="complete"&&ev!="resume"&&ev!="focus")return;
  if(busy){wanted=ev;return;}
  if(ev=="resume"||ev=="focus"){if(pausedByClock!=null&&pausedByClock==displayed)Command("resume",0);pausedByClock=null;}
  else if(ev=="complete"){pausedByClock=null;if(displayed!=null&&playing)Command("stopPlan",0);}
  else if(displayed!=null&&playing)Command("pause",0);
 }
 async void Command(string cmd,long arg){var s=displayed;if(closed||s==null)return;
  if(busy){if(backlog.Count<3)backlog.Enqueue(()=>{if(displayed==s)Command(cmd,arg);else Finish();});return;}
  busy=true;DisableActions();if(cmd!="vol")pausedByClock=null;
  try{bool ok=await Task.Run(delegate{
   var p=s.GetPlaybackInfo();bool on=p.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
   switch(cmd){case "vol":return AppVolume.Change(s.SourceAppUserModelId,(int)arg)>=0;
    case "seek":return Wait(s.TryChangePlaybackPositionAsync(arg*10000));case "prev":return Wait(s.TrySkipPreviousAsync());case "next":return Wait(s.TrySkipNextAsync());
    case "stopPlan":case "pause":return on&&Wait(s.TryPauseAsync());case "resume":return !on&&Wait(s.TryPlayAsync());
    default:if(on&&p.Controls.IsPauseEnabled)return Wait(s.TryPauseAsync());if(!on&&p.Controls.IsPlayEnabled)return Wait(s.TryPlayAsync());return Wait(s.TryTogglePlayPauseAsync());}
  });if(!closed){if(ok&&cmd=="pause"&&link.Checked&&displayed==s)pausedByClock=s;notice.Text=ok?"已发送操作":"播放器未接受该操作";}}
  catch(Exception e){if(!closed)notice.Text=e.Message;}finally{Finish();if(!closed)RefreshLater();}
 }
 protected override void Dispose(bool disposing){if(disposing&&!closed){closed=true;if(desktop!=null)desktop.Release(this);timer.Dispose();ReplaceCover(null);}base.Dispose(disposing);}
}
