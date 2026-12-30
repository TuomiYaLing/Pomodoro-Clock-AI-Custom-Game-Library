using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Windows.Forms;
using System.Web.Script.Serialization;

// A private pipe to the bundled browser. Never forwards metadata or credentials to plugin DLLs.
sealed class OnlineBridge:IDisposable {
 public sealed class Track {
  public string title{get;set;} public long duration{get;set;} public long position{get;set;}
  public bool playing{get;set;} public bool toggle{get;set;} public bool prev{get;set;} public bool next{get;set;} public bool seek{get;set;}
 }
 readonly DesktopPlayback bar; readonly Timer timer=new Timer{Interval=150};
 readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=4096,RecursionLimit=4};
 readonly Stopwatch age=new Stopwatch();readonly object gate=new object();
 Process process;string latest,site; bool disposed;
 public bool Alive{get{return !disposed&&process!=null&&!process.HasExited;}}
 public OnlineBridge(DesktopPlayback desktop){bar=desktop;timer.Tick+=delegate{Poll();};}
 public Process Start(string dir,string id){
  site=id=="netease"?"网易云":id=="qq"?"QQ 音乐":"酷狗";
  process=Process.Start(new ProcessStartInfo(Path.Combine(dir,"MusicWeb.exe"),id+" --desktop"){UseShellExecute=false,WorkingDirectory=dir,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true});
  process.OutputDataReceived+=delegate(object s,DataReceivedEventArgs e){if(e.Data!=null&&e.Data.Length<6000)lock(gate)latest=e.Data;};
  process.BeginOutputReadLine();timer.Start();Attach();return process;
 }
 public void Attach(){if(!Alive)return;bar.Follow(this,delegate{Send("pause");Send("off");});Waiting();age.Restart();Send("on");}
 public void Detach(){if(bar.IsOwner(this))bar.UseLocal();}
 void Waiting(){bar.Publish(this,site+" · 请在网页播放",0,0,false,false,false,false,false,null);}
 void Send(string cmd){try{if(Alive)process.StandardInput.WriteLine(cmd);}catch(IOException){}catch(InvalidOperationException){}}
 void Command(string cmd,long ms){if(!bar.IsOwner(this)||!Alive)return;Send(cmd=="seek"?"seek "+Math.Max(0,ms):cmd);}
 void Poll(){
  if(!Alive){timer.Stop();bar.Release(this);return;}
  string line;lock(gate){line=latest;latest=null;}
  if(!bar.IsOwner(this))return;
  if(line==null){if(age.ElapsedMilliseconds>4000)Waiting();return;}
  try{var t=json.Deserialize<Track>(Encoding.UTF8.GetString(Convert.FromBase64String(line)));age.Restart();
   if(t==null||(!t.toggle&&!t.next&&!t.prev&&!t.seek&&t.duration==0&&string.IsNullOrEmpty(t.title))){Waiting();return;}
   string name=(t.title??"").Replace('\r',' ').Replace('\n',' ').Trim();if(name.Length>120)name=name.Substring(0,120);
   bar.Publish(this,name.Length==0?site+" · 在线音乐":name,t.duration,t.position,t.playing,t.toggle,t.prev,t.next,t.seek,Command);
  }catch(Exception){Waiting();}
 }
 public void Dispose(){if(disposed)return;timer.Stop();timer.Dispose();bar.Release(this);
  try{if(Alive){Send("close");process.StandardInput.Close();process.CloseMainWindow();}}catch(InvalidOperationException){}catch(IOException){}finally{disposed=true;if(process!=null)process.Dispose();}}
}
