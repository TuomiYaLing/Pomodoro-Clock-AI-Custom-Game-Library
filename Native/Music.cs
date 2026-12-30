using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

// Local files only. One MCI device, independent of the timer and click sounds.
sealed class Music:IDisposable {
 [DllImport("winmm.dll",CharSet=CharSet.Unicode)]static extern int mciSendString(string command,StringBuilder result,int size,IntPtr callback);
 static bool Run(string cmd){return mciSendString(cmd,null,0,IntPtr.Zero)==0;}
 static string Status(string key){var b=new StringBuilder(80);return mciSendString("status sjmusic "+key,b,b.Capacity,IntPtr.Zero)==0?b.ToString():"";}
 static int Number(string key){int v;return int.TryParse(Status(key),out v)?v:0;}
 readonly Config c;readonly string folder;bool opened;int stopped;
 public int Duration,Position;public bool Playing;public string Error="";
 public int Count{get{return c.songs.Length;}}
 public string Title{get{return Count==0?"未导入音乐":Path.GetFileNameWithoutExtension(c.songs[c.songIndex]);}}
 public static string TimeLabel(int ms){return (ms/60000).ToString("00")+":"+(ms/1000%60).ToString("00");}
  public readonly DesktopPlayback Desktop;
  public Music(Config config,string path){c=config;Desktop=new DesktopPlayback(this);folder=path;Directory.CreateDirectory(path);
  var list=new List<string>();foreach(string name in c.songs??new string[0])if(!string.IsNullOrEmpty(name)&&Path.GetFileName(name)==name&&Supported(name)&&File.Exists(Path.Combine(path,name)))list.Add(name);
  c.songs=list.ToArray();if(c.songIndex<0||c.songIndex>=Count)c.songIndex=0;
  if(Count>0)Open();
 }
 static bool Supported(string name){string ext=Path.GetExtension(name).ToLowerInvariant();return ext==".mp3"||ext==".wav";}
 public string Import(string[] files){
  var list=new List<string>(c.songs);var problems=new List<string>();
  foreach(string file in files)try{
   string name=Path.GetFileName(file);if(!Supported(name))throw new InvalidDataException("仅支持 MP3、WAV");
   string dest=Path.Combine(folder,name);
   if(!String.Equals(Path.GetFullPath(file),dest,StringComparison.OrdinalIgnoreCase)){
    if(File.Exists(dest)){
     if(Same(file,dest)){if(!list.Exists(x=>String.Equals(x,name,StringComparison.OrdinalIgnoreCase)))list.Add(name);continue;}
     string stem=Path.GetFileNameWithoutExtension(name),ext=Path.GetExtension(name);int i=2;
     do{name=stem+" ("+(i++)+")"+ext;dest=Path.Combine(folder,name);}while(File.Exists(dest));
    }
    File.Copy(file,dest,false);
   }
   if(!list.Exists(x=>String.Equals(x,name,StringComparison.OrdinalIgnoreCase)))list.Add(name);
  }catch(Exception e){problems.Add(Path.GetFileName(file)+"："+e.Message);}
  int before=Count;c.songs=list.ToArray();if(Count>before&&before==0)Open();
  return string.Join("\n",problems.ToArray());
 }
 static bool Same(string a,string b){using(var x=File.OpenRead(a))using(var y=File.OpenRead(b)){
  if(x.Length!=y.Length)return false;var l=new byte[65536];var r=new byte[l.Length];int n;
  while((n=x.Read(l,0,l.Length))>0){if(y.Read(r,0,n)!=n)return false;for(int i=0;i<n;i++)if(l[i]!=r[i])return false;}return true;}}
 public void Close(){if(opened)Run("close sjmusic");opened=Playing=false;Duration=Position=stopped=0;Error="";}
 // Some Windows decoders extrapolate from the first bitrate. Prefer the Xing frame count.
 static int FrameDuration(string path,int fallback){
  if(!path.EndsWith(".mp3",StringComparison.OrdinalIgnoreCase))return fallback;
  try{using(var r=new BinaryReader(File.OpenRead(path))){
   byte[] tag=r.ReadBytes(10);if(tag.Length<10)return fallback;
   long offset=0;if(Encoding.ASCII.GetString(tag,0,3)=="ID3"){
    for(int i=6;i<10;i++)offset=offset*128+(tag[i]&127);offset+=10;
   }
   r.BaseStream.Position=offset;var b=r.ReadBytes(4096);
   for(int i=0;i+52<b.Length;i++){
    if(b[i]!=255||(b[i+1]&0xe6)!=0xe2)continue;
    int v=(b[i+1]>>3)&3,rate=(b[i+2]>>2)&3;if(v==1||rate==3)continue;
    bool mono=(b[i+3]&192)==192;int j=i+4+(v==3?(mono?17:32):(mono?9:17));
    string marker=Encoding.ASCII.GetString(b,j,4);if((marker!="Xing"&&marker!="Info")||(b[j+7]&1)==0)continue;
    long frames=0;for(int k=j+8;k<j+12;k++)frames=frames*256+b[k];
    int hz=new[]{44100,48000,32000}[rate]/(v==3?1:v==2?2:4);
    long ms=frames*(v==3?1152000L:576000L)/hz;
    if(ms>0&&ms<int.MaxValue)return (int)ms;
   }
  }}catch(IOException){}catch(UnauthorizedAccessException){}return fallback;
 }
 bool Open(){Close();if(Count==0)return false;
  opened=Run("open \""+Path.Combine(folder,c.songs[c.songIndex])+"\" type mpegvideo alias sjmusic");
  if(!opened||!Run("set sjmusic time format milliseconds")||(Duration=Number("length"))<1){Close();Error="无法解码，请切歌";return false;}
  Duration=FrameDuration(Path.Combine(folder,c.songs[c.songIndex]),Duration);
  Volume(c.musicVolume);return true;
 }
 public void Volume(int value){c.musicVolume=Math.Max(0,Math.Min(100,value));if(opened)Run("setaudio sjmusic volume to "+c.musicVolume*10);}
 void Play(){if(!opened&&!Open())return;if(Position>=Duration)Position=0;stopped=0;
  Playing=Run("play sjmusic from "+Position);Error=Playing?"":"播放失败，请检查音频设备";}
 public void Toggle(){if(Playing){Position=Number("position");Run("stop sjmusic");Playing=false;}else Play();}
  public void Select(int index,bool start){if(index<0||index>=Count)return;Desktop.UseLocal();c.songIndex=index;if(Open()&&start)Play();}
 public void Step(int direction){if(Count>0)Select((c.songIndex+direction+Count)%Count,true);}
 public void Seek(double ratio){if(!opened)return;var resume=Playing;if(resume)Run("stop sjmusic");Position=(int)(Math.Max(0,Math.Min(1,ratio))*(Duration-1));if(resume)Play();}
 public void Tick(){if(!Playing)return;Position=Number("position");string mode=Status("mode");
  if(mode=="playing"){stopped=0;return;}
  if(++stopped<2)return;
  if(mode=="stopped")Step(1);else{Playing=false;Error="播放中断，请重试";}
 }
 public void Dispose(){Close();}
}
