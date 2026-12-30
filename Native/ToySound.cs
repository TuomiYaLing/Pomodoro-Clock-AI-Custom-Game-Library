using System;
using System.IO;
using System.Diagnostics;
using System.Media;
using System.Windows.Forms;

// Embedded mono, 16-bit PCM WAVs. No plugin path, codec or network needed.
sealed class ToySound : IDisposable {
 readonly Timer timer=new Timer();
 readonly Stopwatch elapsed=new Stopwatch();
 readonly byte[] down=Read("press.wav"),up=Read("release.wav");
 SoundPlayer press,release;
 int level=-1;
 public bool Ready { get { return down!=null && up!=null; } }
 public int Length { get {return Ready?(down.Length-44)*1000/88200:0;} }
 static byte[] Read(string name){
  using(var input=typeof(ToySound).Assembly.GetManifestResourceStream(name)){
   if(input==null)return null;
   using(var stream=new MemoryStream()){
    input.CopyTo(stream);var bytes=stream.ToArray();
    if(bytes.Length<46||BitConverter.ToInt32(bytes,24)!=44100||BitConverter.ToInt16(bytes,22)!=1||BitConverter.ToInt16(bytes,34)!=16||BitConverter.ToInt32(bytes,40)!=bytes.Length-44)return null;
    return bytes;
   }
  }
 }
 static SoundPlayer Prepare(byte[] source,double gain){
  var wave=(byte[])source.Clone();
  for(int i=44;i<wave.Length-1;i+=2){int sample=(int)(BitConverter.ToInt16(wave,i)*gain);wave[i]=unchecked((byte)sample);wave[i+1]=unchecked((byte)(sample>>8));}
  var player=new SoundPlayer(new MemoryStream(wave,false));player.Load();return player;
 }
 public ToySound(){timer.Tick+=delegate{timer.Stop();Play(release);};}
#if SOUND_CHECK
 internal static int TestCount;
 static void Play(SoundPlayer player){if(player==null)throw new Exception("音效未初始化");TestCount++;}
#else
 static void Play(SoundPlayer player){try{player.Play();}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}}
#endif
 void Free(){if(press!=null){press.Stop();press.Dispose();press=null;}if(release!=null){release.Dispose();release=null;}}
 public void Press(int volume){
  timer.Stop();elapsed.Reset();if(!Ready)return;
  volume=Math.Max(0,Math.Min(100,volume));
  if(volume!=level){Free();level=volume;if(volume>0){press=Prepare(down,level/100.0);release=Prepare(up,level/100.0);}}
  if(volume==0)return;
  Play(press);elapsed.Restart();
 }
 public void Release(){
  if(!elapsed.IsRunning)return;elapsed.Stop();int delay=Length-(int)elapsed.ElapsedMilliseconds;
  if(delay<=0)Play(release);else{timer.Interval=delay;timer.Start();}
 }
 public void Bounce(int volume){Press(volume);Release();}
 public void Dispose(){timer.Dispose();Free();}
}
