using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Text;
[assembly:System.Reflection.AssemblyTitle("柿间 · 番茄时钟")]
[assembly:System.Reflection.AssemblyProduct("柿间")]
[assembly:System.Reflection.AssemblyVersion("1.4.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("1.4.0.0")]
sealed class Desk:ApplicationContext {
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static string plugins=Path.Combine(root,"Plugins");
 static string saves=Path.Combine(root,"Saves"), imports=Path.Combine(root,"Imports"),prefs=Path.Combine(saves,"settings.json");
 JavaScriptSerializer json=new JavaScriptSerializer();Config c=new Config();Settings settings;Pet pet;DesktopTray tray;Timer timer=new Timer();
 string dir,previous="";int seq; Process engine;bool started,closing,asking,hidden;Snapshot state=new Snapshot();
 void Live(){File.WriteAllText(Path.Combine(dir,"live"),"1");}
 int activeCycles;
 Music music;
 PluginRuntime runtime;
 [STAThread] static void Main(){
  SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  bool fresh;using(var mutex=new System.Threading.Mutex(true,"Local\\ShijianClockDesktop",out fresh)){
    if(!fresh){if(!DesktopTray.Reveal())Info("已有实例运行，但未能联系窗口。如果是旧版，请先退出旧版柿间再启动新版。");return;}
   try{Directory.CreateDirectory(imports);Directory.CreateDirectory(saves);using(var app=new Desk()){Application.Run(app);}}
   catch(Exception e){Info("启动失败。请先完整解压到可写文件夹。\n"+e.Message);}
  }
 }
 static void Info(string s){MessageBox.Show(s,"柿间 · 番茄时钟",MessageBoxButtons.OK,MessageBoxIcon.Information);}
 string Picture{get{return Path.Combine(imports,Path.GetFileName(c.file??""));}}
 Desk(){
  foreach(var f in new[]{prefs,prefs+".bak"})if(File.Exists(f))try{var a=json.Deserialize<Config>(File.ReadAllText(f));if(a!=null){c=a;break;}}catch{}
  dir=Path.Combine(saves,Process.GetCurrentProcess().Id.ToString());Directory.CreateDirectory(dir);
  foreach(string p in Directory.GetFiles(dir))if(System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(p),@"^(in\d+|out)(\.tmp)?$"))File.Delete(p);
  Live();pet=new Pet(c,Edit,delegate{Send("touch");runtime.Fire("touch");ShowState();},delegate{Send("pause");},Ask);
  music=new Music(c,Path.Combine(root,"Music"));MusicTools.Desktop=music.Desktop;pet.Player=music;pet.Apply();
  settings=new Settings(c,Pick,Apply,Ask);settings.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  settings.Player=music;settings.MusicRequested=PickMusic;
  PetExtras.ImportLyrics=delegate{if(!closing&&settings.IsHandleCreated)settings.BeginInvoke((Action)PickLyrics);};
  runtime=new PluginRuntime(c,plugins,MusicCommand,false){IncludeBuiltins=true};
  runtime.SafeMode=Array.Exists(Environment.GetCommandLineArgs(),a=>a.Equals("--safe-mode",StringComparison.OrdinalIgnoreCase))||(Control.ModifierKeys&Keys.Shift)!=0;
  settings.OpenExtension=runtime.OpenWindow;settings.EmbedExtension=runtime.Embed;
  settings.ResetRequested=Reset;settings.ImportRequested=Plugin;settings.ManageRequested=Manage;settings.SoundReady=pet.HasSound;
  settings.ReloadRequested=delegate{LoadPlugins(false);};settings.PluginToggled=TogglePlugin;settings.DeletePlugin=DeletePlugin;
  LoadPlugins(true);
  var m=new ContextMenuStrip();m.Items.Add("显示柿间",null,delegate{Restore();});m.Items.Add("设置",null,delegate{Edit();});m.Items.Add("暂停 / 继续",null,delegate{if(started)Send("pause");});m.Items.Add("专注记录",null,delegate{var h=Path.Combine(saves,"history.csv");if(File.Exists(h))Process.Start("notepad.exe","\""+h+"\"");else Info("完成第一轮专注后，记录会保存在 Saves 文件夹。");});m.Items.Add("退出",null,delegate{Finish();});
  m.Items.Insert(2,new ToolStripMenuItem("播放 / 暂停音乐",null,delegate{if(music.Desktop.Available)music.Desktop.Toggle();else Edit();}));
  m.Items.Insert(3,new ToolStripMenuItem("插件管理",null,delegate{Edit();settings.ShowPlugins();}));
  tray=new DesktopTray(settings.Icon,m,delegate{if(asking||closing)return;if(!settings.Enabled||Form.ActiveForm!=null&&Form.ActiveForm.Modal){if(Form.ActiveForm!=null)Form.ActiveForm.Activate();return;}Restore();});
  timer.Interval=50;timer.Tick+=Poll;timer.Start();Application.ApplicationExit+=delegate{Cleanup();};
  if((File.Exists(Picture)||SceneArt.HasSkin)&&c.pet!=""&&c.user!="")Apply(true);else Edit();
 }
 void Save(){try{string text=json.Serialize(c);if(previous==text)return;File.WriteAllText(prefs+".tmp",text,new UTF8Encoding(false));if(File.Exists(prefs))File.Replace(prefs+".tmp",prefs,prefs+".bak");else File.Move(prefs+".tmp",prefs);previous=text;}catch(Exception e){timer.Stop();Info("存档写入失败："+e.Message);timer.Start();}}
 void Pick(){using(var d=new OpenFileDialog{Multiselect=false,Title="选择一张图片或 GIF 动图",Filter="常用图片|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.tif;*.tiff;*.jfif;*.ico|所有文件（按内容识别）|*.*",RestoreDirectory=true}){
  if(d.ShowDialog(settings)!=DialogResult.OK)return;
  try{
   using(var im=Image.FromFile(d.FileName)){if((long)im.Width*im.Height>64000000)throw new Exception("图片超过 6400 万像素，请缩小后导入。");}
   if(string.IsNullOrWhiteSpace(c.file)||string.IsNullOrWhiteSpace(c.user)||string.IsNullOrWhiteSpace(c.pet))using(var dlg=new Dialogs())if(!dlg.Introduce(c))return;
   string name=Path.GetFileName(d.FileName);if(!string.Equals(Path.GetFullPath(d.FileName),Path.Combine(imports,name),StringComparison.OrdinalIgnoreCase)){
    if(File.Exists(Path.Combine(imports,name)))name=Guid.NewGuid().ToString("N").Substring(0,6)+"-"+name;
    File.Copy(d.FileName,Path.Combine(imports,name));
   }
   c.file=name;settings.RefreshData();Save();
  }catch(Exception e){Info("无法导入，请选用 PNG、JPEG、GIF、BMP 或 TIFF。\n"+e.Message);}
 }}
  void MusicCommand(string cmd){if(music.Desktop.Following||music.Count==0)return;
  if(cmd=="next"||cmd=="previous")music.Step(cmd=="next"?1:-1);
  else if((cmd=="play")!=music.Playing)music.Toggle();
 }
 string pluginLoadError="";
 void LoadPlugins(bool startup){
  try{runtime.Reload();pluginLoadError="";}
  catch(Exception e){pluginLoadError="插件目录读取失败："+e.Message;if(!startup)Info(pluginLoadError);}
  PluginCount();if(!startup){Save();ShowState();}
 }
 void TogglePlugin(PluginRuntime.Item p,bool enabled){
  if(enabled){try{
    var current=runtime.ReadInstalled(p);
    if(current.Key!=p.Key)throw new InvalidDataException("插件内容已变化，请重新加载后查看详情。");
    if(MessageBox.Show(settings,p.Details()+"\n\n"+(p.Code?"永久授权给当前 Windows 用户？下次启动自动加载，关闭开关可撤销。":"启用此插件并在下次启动时自动加载？"),p.Title,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  }catch(Exception e){Info("未启用："+e.Message);return;}}
  runtime.SetEnabled(p,enabled);Save();PluginCount(false);ShowState();if(p.Error!="")Info(p.Error);
 }
 void PluginCount(bool rebuild=true){int bad=runtime.Items.FindAll(p=>p.Error!="").Count;
  settings.PluginStatus=pluginLoadError!=""?pluginLoadError:"已启用 "+runtime.Items.FindAll(p=>p.Enabled).Count+" / "+runtime.Items.Count+" 个  ·  "+(runtime.SafeMode?"安全模式":bad>0?bad+" 个异常，点列表查看":"规则 / 功能扩展");
  if(rebuild)settings.BindPlugins(runtime.Items);else settings.UpdatePluginState();settings.RefreshData();}
 void DeletePlugin(PluginRuntime.Item item){
  if(item!=null&&item.Builtin){Info("内置插件可停用，不可删除。");return;}
  if(item==null||closing||asking)return;
  var owner=Form.ActiveForm??settings;
  string msg="确定删除「"+item.Title+"」？\n\n将停止该插件并删除安装副本：\nPlugins\\"+item.File+"\n\n保留独立存档和其他目录的原始安装包。重新使用需再次导入。";
  if(MessageBox.Show(owner,msg,"删除插件",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes||closing)return;
  try{runtime.Uninstall(item);}catch(Exception e){MessageBox.Show(owner,"插件未删除："+e.Message,"删除插件",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
  Save();PluginCount();ShowState();
 }
 void Manage(){if(!settings.Enabled||closing)return;using(var win=new PluginManager(runtime,Save,plugins,TogglePlugin,DeletePlugin))win.ShowDialog(settings);PluginCount();Save();}
 void Plugin(){using(var d=new OpenFileDialog{Multiselect=false,Title="导入插件到 Plugins 文件夹",Filter="ZIP 插件包|*.zip",RestoreDirectory=true}){
  if(d.ShowDialog(settings)!=DialogResult.OK)return;
    try{var p=runtime.Inspect(d.FileName);var answer=MessageBox.Show(settings,p.Title+"\n"+p.Details()+"\n\n是："+(p.Code?"永久授权给当前用户并启用":"导入并启用")+"（下次自动加载）\n否：仅安装　取消：不导入","导入柿间插件",MessageBoxButtons.YesNoCancel,p.Code?MessageBoxIcon.Warning:MessageBoxIcon.Question,MessageBoxDefaultButton.Button2);
      if(answer==DialogResult.Cancel)return;var installed=runtime.Install(d.FileName,p,answer==DialogResult.Yes);Save();PluginCount();settings.ShowPlugins();if(installed.Error!="")Info(installed.Error);
   }catch(Exception e){Info("插件未导入："+e.Message);}
 }}
 bool pickingLyrics;
 void PickLyrics(){
  if(pickingLyrics||closing)return;pickingLyrics=true;
  try{string title=music.Desktop.Available&&(!music.Desktop.External||music.Desktop.Connected)?music.Desktop.Title:null;
   using(var d=new OpenFileDialog{Title="导入本地带时间轴的歌词",Filter="同步歌词|*.lrc",RestoreDirectory=true}){
    if(d.ShowDialog()!=DialogResult.OK)return;
    var file=new FileInfo(d.FileName);if(!file.Extension.Equals(".lrc",StringComparison.OrdinalIgnoreCase)||file.Length>1048576)throw new IOException("请选择 1 MiB 以内的 LRC 文件。");
    string name=file.Name;
    if(LyricTimeline.SafeName(title??"")&&!string.Equals(title+".lrc",name,StringComparison.OrdinalIgnoreCase)){
     var answer=MessageBox.Show("关联到「"+title+"」吗？\n是：按当前曲名保存    否：沿用文件名","导入歌词",MessageBoxButtons.YesNoCancel);
     if(answer==DialogResult.Cancel)return;if(answer==DialogResult.Yes)name=title+".lrc";
    }
    string dir=Path.Combine(PetExtras.Folder,"Lyrics");Directory.CreateDirectory(dir);
    if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)throw new IOException("歌词目录不能为链接。");
    string target=Path.Combine(dir,name);
    if(!string.Equals(file.FullName,target,StringComparison.OrdinalIgnoreCase)){
     if(File.Exists(target)){Info("已存在同名歌词，未覆盖。请在 Music\\Lyrics 中手动替换，再点重新匹配。");return;}
     File.Copy(file.FullName,target,false);
    }
    PetExtras.RefreshLyrics();Info("已导入："+name+"\n播放时请开启「显示对话」。Music 根目录的同名歌词优先。");
   }
  }catch(Exception e){Info("导入歌词失败："+e.Message);}finally{pickingLyrics=false;}
 }
 void PickMusic(){using(var d=new OpenFileDialog{Multiselect=true,Title="导入本地音乐（可多选）",Filter="音乐文件|*.mp3;*.wav",RestoreDirectory=true}){
  if(d.ShowDialog(settings)!=DialogResult.OK)return;
  string problems=music.Import(d.FileNames);settings.RefreshData();Save();if(problems!="")Info(problems);
 }}
 void Reset(){
  if(asking||closing)return;asking=true;
  try{
   foreach(string text in new[]{"确定？\n将重置名字、图片选择、歌单、设置和专注记录。","确定！\n计时和播放将停止。图片、音乐和插件文件保留，旧存档移入 Saves\\Backups。","再见……\n这是最后一次确认。现在重置并回到初始设置吗？"}){
    if(MessageBox.Show(settings,text,"重置存档",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes||closing)return;
   }
   timer.Stop();if(engine!=null){Send("end");if(!engine.WaitForExit(5000))throw new IOException("计时引擎未停止，未重置存档。");engine.Dispose();engine=null;}
   started=false;seq=0;activeCycles=0;pet.ActiveCycles=0;state=new Snapshot();
   foreach(string p in Directory.GetFiles(dir))if(System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(p),@"^(in\d+|out)(\.tmp)?$"))File.Delete(p);
   Storage.Reset(saves,c);music.Close();previous="";pet.LoadPicture(null);pet.Status("学习",1500,1,false,"");tray.Text="柿间 · 番茄时钟";
    runtime.Restart();LoadPlugins(false);settings.FirstPage();Live();Save();
  }catch(Exception e){Info("重置未完成："+e.Message);}finally{asking=false;if(!closing)timer.Start();}
 }
 void Edit(){hidden=false;pet.Hide();if(!settings.Visible){settings.RefreshData();settings.Show();}if(settings.WindowState==FormWindowState.Minimized)settings.WindowState=FormWindowState.Normal;settings.Activate();}
 void Restore(){if(settings.Visible||!started){Edit();return;}if(hidden&&engine!=null)Send("="+json.Serialize(c));hidden=false;pet.Apply();pet.Show();pet.Activate();}
 int trayFailures;
 void KeepAccessible(){
  if(tray.Ensure()){trayFailures=0;return;}
  if(hidden&&++trayFailures>=3){Edit();trayFailures=0;}
 }
 void ToTray(){
  trayFailures=0;
  if(!tray.Ensure()){
   Edit();Info("Windows 未能添加托盘图标，已保留设置窗口。可用右上角的最小化按钮收至任务栏。");return;
  }
  hidden=true;settings.Hide();pet.Hide();tray.Hint();
 }
 void Apply(bool restart){
   if(!File.Exists(Picture)&&!SceneArt.HasSkin){Edit();Info("请先添加图片或启用外观素材包。");return;}
  try{
   pet.LoadPicture(Picture);pet.Apply();Save();
   if(engine==null){engine=Process.Start(new ProcessStartInfo(Path.Combine(root,"Engine","Clock.exe"),"-batchmode -nographics -desk "+Process.GetCurrentProcess().Id+" -logFile \""+Path.Combine(saves,"engine.log")+"\""){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=root});}
    if(!started||restart){activeCycles=c.cycles;runtime.Restart();state=new Snapshot();pet.PluginColor(null);}
   pet.ActiveCycles=activeCycles;
   Send((!started?"!":restart?"+":"=")+json.Serialize(c));started=true;hidden=false;settings.Hide();pet.Show();
  }catch(Exception e){Edit();Info("无法开始："+e.Message);}
 }
 void Send(string s){if(engine==null||engine.HasExited)return;string f=Path.Combine(dir,"in"+seq);File.WriteAllText(f+".tmp",s,new UTF8Encoding(false));File.Move(f+".tmp",f);seq++;}
 int ticks;
 void ShowState(){if(!started||String.IsNullOrEmpty(state.phase))return;
  pet.PluginColor(runtime.Plate);pet.Status(state.phase,state.remaining,state.round,state.paused,c.showTalk?((pet.Visible?PetExtras.Line(music.Desktop):null)??runtime.Speech??state.speech):"");}
 void Poll(object sender,EventArgs e){
  if(closing)return;
  runtime.Tick();if(runtime.Changed){runtime.Changed=false;PluginCount(false);Save();}
  if(++ticks%4==0){music.Tick();pet.MusicChanged();ShowState();if(settings.Visible)settings.RefreshPlayer();}
  if(ticks%20==0&&settings.Visible)settings.UpdatePluginState();
  if(ticks%40==0)Save();if(ticks%60==0)KeepAccessible();if(ticks%200==0)Live();if(engine==null)return;
  if(engine.HasExited){timer.Stop();Info("Unity 计时引擎意外停止，请查看 Saves 下的 engine.log。");Finish();return;}
  string f=Path.Combine(dir,"out");if(!File.Exists(f))return;
  try{state=json.Deserialize<Snapshot>(File.ReadAllText(f));File.Delete(f);}catch(IOException){return;}
  if(state.quit){Finish();return;}
  runtime.Observe(state);ShowState();
  tray.Text="柿间 · "+state.phase+"  "+(state.remaining/60).ToString("00")+":"+(state.remaining%60).ToString("00")+(state.paused?"  已暂停":"");
 }
 void Ask(){if(asking||closing)return;asking=true;int choice=c.closeMode;if(choice==0)using(var d=new Dialogs())choice=d.Choice(c);asking=false;if(closing)return;Save();if(choice==1)ToTray();else if(choice==2)Finish();}
 void Finish(){if(closing)return;Cleanup();ExitThread();}
 void Cleanup(){if(closing)return;closing=true;timer.Stop();Save();runtime.Dispose();music.Dispose();tray.Dispose();try{Send("end");if(engine!=null)engine.WaitForExit(1200);File.Delete(Path.Combine(dir,"live"));Directory.Delete(dir,false);}catch{}pet.Dispose();settings.Dispose();}
}
