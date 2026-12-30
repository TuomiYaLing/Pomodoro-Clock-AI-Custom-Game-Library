using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Security.Cryptography;
using Shijian.SDK;

sealed class ExtensionClient:IDisposable {
 readonly PluginRuntime.Item item;readonly string saveFile;
 [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)]
 static extern bool MoveFileEx(string oldPath,string newPath,int flags);
 void SaveState(string text){
  Directory.CreateDirectory(Path.GetDirectoryName(saveFile));
  string temp=saveFile+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{File.WriteAllText(temp,text,new UTF8Encoding(false));
   // Atomic rename in the same private save directory; no ACL/metadata merge required.
   if(!MoveFileEx(temp,saveFile,1|8))throw new IOException("插件存档更新失败："+new System.ComponentModel.Win32Exception(System.Runtime.InteropServices.Marshal.GetLastWin32Error()).Message);
   stored=text;
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=131072,RecursionLimit=10};
 readonly Queue<Input> queue=new Queue<Input>();readonly Process process;
 readonly Stopwatch wait=new Stopwatch();Task<string> pending;string current,initial,stored;
 ExtensionView view,embedded;Page page;bool disposed;
 public string Last{get;private set;}
 public static bool Approved(string key){return UserTrust.Approved(key);}
 public static void Approve(string key,bool value){UserTrust.Set(key,value);}
 static void Check(bool ok,string msg){if(!ok)throw new InvalidDataException(msg);}
 public ExtensionClient(PluginRuntime.Item plugin,byte[] image,string saves){
  item=plugin;saveFile=Path.Combine(saves,"plugin-"+item.Spec.id+".txt");
  if(item.Spec.Allows("storage")&&File.Exists(saveFile)){Check(new FileInfo(saveFile).Length<=65536,"独立存档过大");stored=File.ReadAllText(saveFile);}
  string sdk=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"SDK");string host=Path.Combine(sdk,"Shijian.Host.exe");
  Check(File.Exists(host)&&File.Exists(Path.Combine(sdk,"Shijian.SDK.dll")),"缺少 SDK 或插件宿主，请完整解压");
  initial=item.Spec.entry+"\n"+Convert.ToBase64String(image)+"\n";
  process=Process.Start(new ProcessStartInfo(host){WorkingDirectory=sdk,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true});
 }
 public void Send(Input e){if(disposed)return;if(e.Event=="tick"&&(queue.Count!=0||(current=="frame"&&pending!=null)))return;
  if(queue.Count>=64){if(e.Event=="action"||e.Event=="open")return;throw new InvalidOperationException("事件队列过长");}
  if(tools!=null)tools.Notify(e.Event);
  if(e.Event=="load")e.State=stored;queue.Enqueue(e);
 }
 public Exception FrameFailure;
 public bool Wide{get{return item.Spec.Allows("pet.rotate")||item.Spec.Allows("pet.companions")||item.Spec.Allows("pet.particles");}}
 public bool FrameReady {get{return !disposed&&pending==null&&queue.Count==0&&FrameFailure==null;}}
 public void PumpFrame(FrameInput frame){
  if(disposed)return;
  if(pending!=null&&current=="frame"&&pending.IsCompleted)Poll();
  if(frame!=null&&FrameReady){Send(new Input{Event="frame",Frame=frame,UtcMilliseconds=(DateTime.UtcNow.Ticks-621355968000000000L)/10000});Poll();}
 }
 public Result Poll(){
  if(FrameFailure!=null)throw FrameFailure;
  if(disposed)return null;
  if(current!="frame"||memoryWatch.ElapsedMilliseconds>=1000){memoryWatch.Restart();process.Refresh();if(!process.HasExited)Check(process.PrivateMemorySize64<=256L*1024*1024,"宿主内存超过 256 MiB");}
  if(pending!=null){
   if(!pending.IsCompleted){Check(wait.ElapsedMilliseconds<(current=="load"?6000:2500),"响应超时");return null;}
   string line=pending.GetAwaiter().GetResult();pending=null;Last=current;
   Check(!string.IsNullOrEmpty(line)&&line.Length<180000,"宿主已退出或返回内容过大");
   string data=Encoding.UTF8.GetString(Convert.FromBase64String(line.Substring(1)));Check(line[0]=='+',data);
     Result r=json.Deserialize<Result>(data);Validate(r);
      PetScene.Accept(this,r);PetExtras.Accept(this,r);
    if(current=="load"&&item.Spec.Allows("system.desktop")&&item.Spec.Allows("system.media")){tools=new MusicTools(true);tools.Open("follow");}
    if(r.OpenTool!=null){if(tools==null)tools=new MusicTools(item.Spec.Allows("system.desktop"));tools.Open(r.OpenTool);}
   if(r.State!=null&&r.State!=stored)SaveState(r.State);
   if(r.Page!=null){page=r.Page;if(view!=null&&!view.IsDisposed)view.Display(page);if(embedded!=null&&!embedded.IsDisposed)embedded.Display(page);}
   return r;
  }
  Check(!process.HasExited,"宿主进程已停止");if(queue.Count==0)return null;
  Input e=queue.Dequeue();current=e.Event;string request=initial+Convert.ToBase64String(Encoding.UTF8.GetBytes(json.Serialize(e)));initial=null;
  wait.Restart();pending=Task.Run(delegate{process.StandardInput.WriteLine(request);return process.StandardOutput.ReadLine();});return null;
 }
 MusicTools tools;
 readonly Stopwatch memoryWatch=Stopwatch.StartNew();
  void Validate(Result r){var m=item.Spec;Check(r!=null,"返回内容为空");
    PetExtras.Validate(m,current,r);
    PetScene.Validate(m,r.Motion,this);
  if(r.OpenTool!=null)Check(MusicTools.Allowed(m,current,r.OpenTool),"仅允许授权的按钮操作打开音乐工具");
  if(r.State!=null)Check(m.Allows("storage")&&Encoding.UTF8.GetByteCount(r.State)<=65536,"未授权存档或内容超过 64 KiB");
  if(r.Speech!=null||r.Plate!=null)Check(m.Allows("pet")&&r.Seconds>=1&&r.Seconds<=60&&(r.Speech??"").Length<=80&&(r.Plate==null||Regex.IsMatch(r.Plate,@"\A#[a-fA-F0-9]{6}\z")),"未授权伙伴效果或参数错误");
  if(r.Music!=null)Check(m.Allows("music")&&Array.IndexOf(new[]{"play","pause","next","previous"},r.Music)>=0,"未授权音乐动作");
  if(r.Page!=null){var p=r.Page;Check(m.Allows("window")&&(p.Title??"").Length<=48&&(p.Body??"").Length<=2048&&(p.InputHint??"").Length<=60&&p.Progress>=-1&&p.Progress<=100,"未授权窗口或布局参数错误");
    if(p.DanceValues!=null){var v=p.DanceValues;Check(m.Allows("pet.dance")&&v.Length==3&&v[0]>=0&&v[0]<=40&&v[1]>=0&&v[1]<=40&&v[2]>=80&&v[2]<=2400,"律动参数越界");}
    if(p.Fields!=null){
     Check(p.Fields.Length<=4&&p.DanceValues==null&&p.InputHint==null&&p.Progress==-1,"表单布局冲突");
     int n=0,s=0;var keys=new HashSet<string>();
     foreach(var f in p.Fields){Check(f!=null&&Regex.IsMatch(f.Id??"",@"\A[a-z][a-z0-9_]{0,23}\z")&&keys.Add(f.Id)&&!string.IsNullOrWhiteSpace(f.Label)&&f.Label.Length<=24,"无效表单字段");
      if(f.Kind=="switch")Check(++s<=1&&(f.Value==0||f.Value==1),"开关参数错误");
      else Check(f.Kind=="number"&&++n<=3&&f.Min>=-100000&&f.Max<=100000&&f.Step>0&&f.Step<=100000&&f.Min<=f.Value&&f.Value<=f.Max,"数字参数错误");}
    }
    if(p.Buttons!=null)Check(p.Buttons.Length<=6&&Array.TrueForAll(p.Buttons,x=>!string.IsNullOrWhiteSpace(x)&&x.Length<=16),"按钮格式错误");}
 }
 public void Show(Action<string,string> callback){if(view==null||view.IsDisposed)view=new ExtensionView(item.Spec.name,callback);
  if(page!=null)view.Display(page);if(!view.Visible)view.Show();view.WindowState=FormWindowState.Normal;view.Activate();}
 public void Embed(Panel panel,Action<string,string> callback){
  if(embedded!=null&&!embedded.IsDisposed)embedded.Dispose();
  embedded=new ExtensionView(item.Spec.name,callback){TopLevel=false,FormBorderStyle=FormBorderStyle.None,Location=new Point(82,0)};
  panel.Controls.Add(embedded);if(page!=null)embedded.Display(page);embedded.Show();
 }
   public void Dispose(){if(disposed)return;disposed=true;PetScene.Remove(this);PetExtras.Remove(this);SceneArt.Detach(this);if(tools!=null)tools.Dispose();if(view!=null)view.Dispose();if(embedded!=null)embedded.Dispose();
  try{if(!process.HasExited){if(pending==null){process.StandardInput.WriteLine(Convert.ToBase64String(Encoding.UTF8.GetBytes("{\"Event\":\"unload\"}")));process.StandardInput.Close();}if(!process.WaitForExit(250))process.Kill();}}catch{}finally{process.Dispose();}}
}

sealed class ExtensionView:Form {
 readonly Label heading=new Label(),hint=new Label();readonly TextBox body=new TextBox(),input=new TextBox();readonly ProgressBar progress=new ProgressBar();
  readonly Button[] buttons=new Button[6];
  readonly Panel dance=new Panel();readonly NumericUpDown[] values=new NumericUpDown[3];
  readonly CheckBox rests=new CheckBox{Text="移动时随机停留",AutoSize=true};
  bool binding;int[] previousValues;
  string switchAction="random";int fieldCount;
  readonly Label[] captions=new Label[3];
  string Values(){var text=new string[fieldCount];for(int i=0;i<fieldCount;i++)text[i]=values[i].Value.ToString();return string.Join(" ",text);}
 public ExtensionView(string name,Action<string,string> callback){
  Text="柿间扩展  /  "+name;ClientSize=new Size(470,415);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.None;
  BackColor=Color.FromArgb(255,250,242);ForeColor=Color.FromArgb(26,68,56);Font=new Font("Microsoft YaHei UI",14,GraphicsUnit.Pixel);
  heading.SetBounds(24,17,422,40);heading.Font=new Font(Font.FontFamily,22,FontStyle.Bold,GraphicsUnit.Pixel);heading.AutoEllipsis=true;heading.UseMnemonic=false;heading.Text="正在启动…";
  body.SetBounds(25,65,420,110);body.Multiline=true;body.ReadOnly=true;body.BorderStyle=BorderStyle.None;body.BackColor=BackColor;body.ForeColor=ForeColor;body.ScrollBars=ScrollBars.Vertical;
  progress.SetBounds(25,180,420,12);hint.SetBounds(24,207,423,26);hint.AutoEllipsis=true;hint.UseMnemonic=false;input.SetBounds(25,236,420,28);input.MaxLength=128;
  Controls.AddRange(new Control[]{heading,body,progress,hint,input});input.Visible=progress.Visible=false;
   dance.SetBounds(24,145,424,120);dance.Visible=false;Controls.Add(dance);dance.BringToFront();
   string[] labels={"挤压 %  (0–40)","拉伸 %  (0–40)","速度  (80–2400)"};
   for(int i=0;i<3;i++){
    var l=captions[i]=new Label{Text=labels[i],AutoEllipsis=true,Size=new Size(134,24),Location=new Point(i*143,4)};dance.Controls.Add(l);
    var v=values[i]=new NumericUpDown{AccessibleName=labels[i],Minimum=i==2?80:0,Maximum=i==2?2400:40,Increment=i==2?40:1};v.SetBounds(i*143,30,132,30);dance.Controls.Add(v);
   }
   rests.Location=new Point(0,75);dance.Controls.Add(rests);rests.CheckedChanged+=delegate{if(!binding)callback(switchAction,rests.Checked?"1":"0");};
   for(int i=0;i<6;i++){int k=i;var b=buttons[i]=new Button{Visible=false,FlatStyle=FlatStyle.Flat,UseMnemonic=false,AutoEllipsis=true};b.FlatAppearance.BorderSize=0;Controls.Add(b);b.Click+=delegate{callback(k.ToString(),dance.Visible?Values():input.Visible?input.Text:"");};}
 }
 public void Display(Page p){heading.Text=p.Title??"";if(body.Text!=p.Body)body.Text=p.Body??"";progress.Visible=p.Progress>=0;if(p.Progress>=0)progress.Value=p.Progress;
   bool custom=p.DanceValues!=null||p.Fields!=null;dance.Visible=custom;body.Height=custom?78:110;hint.Visible=!custom;
   for(int i=0;i<6;i++){var b=buttons[i];b.SetBounds(25+(i%3)*143,284+(i/3)*53,134,43);b.BackColor=i==0?ForeColor:Color.FromArgb(223,239,227);b.ForeColor=i==0?Color.White:ForeColor;}
   if(custom){binding=true;fieldCount=0;rests.Visible=false;var next=new int[3];
    if(p.Fields!=null){foreach(var f in p.Fields){if(f.Kind=="switch"){switchAction="field:"+f.Id;rests.Text=f.Label;rests.Checked=f.Value!=0;rests.Visible=true;continue;}
      int i=fieldCount++;captions[i].Text=values[i].AccessibleName=f.Label;values[i].Minimum=f.Min;values[i].Maximum=f.Max;values[i].Increment=f.Step;next[i]=f.Value;}}
    else{fieldCount=3;switchAction="random";rests.Visible=true;rests.Checked=p.RandomStops;next=p.DanceValues;}
    for(int i=0;i<3;i++){captions[i].Visible=values[i].Visible=i<fieldCount;if(i<fieldCount&&(previousValues==null||previousValues[i]!=next[i]))values[i].Value=next[i];}
    binding=false;previousValues=next;dance.Height=98;rests.Top=65;
   }
   if(custom&&(p.Primary==3||p.DanceValues!=null)){buttons[3].BackColor=Color.FromArgb(206,81,40);buttons[3].ForeColor=Color.White;
    buttons[3].SetBounds(25,245,420,40);for(int i=0;i<3;i++)buttons[i].Top=294;
    buttons[4].SetBounds(25,346,205,40);buttons[5].SetBounds(240,346,205,40);
    dance.Height=98;rests.Top=65;
   }
   hint.Text=p.InputHint??"";input.Visible=!custom&&p.InputHint!=null;
  for(int i=0;i<6;i++){bool active=p.Buttons!=null&&i<p.Buttons.Length;buttons[i].Visible=active;if(active)buttons[i].Text=p.Buttons[i];}}
}
