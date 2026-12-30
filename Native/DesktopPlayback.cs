using System;

// UI-thread projection. Local MCI state and the saved playlist are never replaced by SMTC data.
sealed class DesktopPlayback {
 readonly Music local;
 object owner;
 Action stopFollowing;
 Action<string,long> send;
 string caption;
 int duration,position;
 readonly System.Diagnostics.Stopwatch sampleAge=new System.Diagnostics.Stopwatch();
 double rate;
 public int LyricPosition {get{
  if(!External||!playing||rate<=0)return Position;
  return (int)Math.Min(duration>0?duration:int.MaxValue,position+Math.Min(1200L,sampleAge.ElapsedMilliseconds)*rate);
 }}
 bool playing,canSeek,canNext,canPrev,canToggle;
 public DesktopPlayback(Music music){local=music;}
 public bool External {get{return owner!=null;}}
 public bool Connected {get{return send!=null;}}
 public bool Following {get{return owner!=null;}}
 public bool IsOwner(object source){return source!=null&&owner==source;}
 public string SourceName{get{return owner is OnlineBridge?"在线":"系统";}}
 public bool Available {get{return External||local.Count>0;}}
 public string Title {get{return External?caption:local.Title;}}
 public string Error {get{return External?"":local.Error;}}
 public bool Playing {get{return External?playing:local.Playing;}}
 public int Duration {get{return External?duration:local.Duration;}}
 public int Position {get{return External?position:local.Position;}}
 public bool CanSeek {get{return Duration>0&&(!External||canSeek);}}
 public bool CanToggle {get{return External?canToggle:local.Count>0;}}
 public bool CanStep(int d){return External?(d<0?canPrev:canNext):local.Count>0;}
 public void Follow(object source,Action detach){
  if(source==null)throw new ArgumentNullException("source");
  if(local.Playing)local.Toggle();
  if(owner==source)return;
  UseLocal();owner=source;stopFollowing=detach;Clear(source);
 }
 public void Clear(object source){
  if(owner!=source)return;
  send=null;caption="等待系统音乐";duration=position=0;
  playing=canSeek=canNext=canPrev=canToggle=false;
 }
 public void Release(object source){if(owner==source){owner=null;send=null;stopFollowing=null;}}
 public void UseLocal(){var stop=stopFollowing;Release(owner);if(stop!=null)stop();}
  public void Publish(object source,string name,long len,long pos,bool active,bool toggle,bool prev,bool next,bool seek,Action<string,long> command,double playbackRate=0){
  if(owner!=source||source==null)return;
  if(local.Playing)local.Toggle();
  caption=name;duration=(int)Math.Max(0,Math.Min(int.MaxValue,len));position=(int)Math.Max(0,Math.Min(duration>0?duration:int.MaxValue,pos));
  rate=playbackRate>0&&playbackRate<=8?playbackRate:0;sampleAge.Restart();
  playing=active;canToggle=toggle;canPrev=prev;canNext=next;canSeek=seek;send=command;
 }
 public void Toggle(){if(!CanToggle)return;if(External)send("toggle",0);else{UseLocal();local.Toggle();}}
 public void Step(int d){if(!CanStep(d))return;if(External)send(d<0?"prev":"next",0);else{UseLocal();local.Step(d);}}
 public void Seek(double ratio){if(!CanSeek)return;if(External)send("seek",(long)(Math.Max(0,Math.Min(1,ratio))*duration));else local.Seek(ratio);}
}
