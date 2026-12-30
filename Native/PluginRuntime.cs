using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Diagnostics;

// API 1 executes local rules. API 2 runs reviewed managed code in a separate worker.
sealed class PluginRuntime:IDisposable {
 public sealed class Rule {
  public string on {get;set;} public string phase {get;set;} public string say {get;set;}
  public string plate {get;set;} public string music {get;set;}
  public int every {get;set;} public int seconds {get;set;}
  public Rule(){every=1;seconds=4;}
 }
 public sealed class Manifest {
  public string id {get;set;} public string name {get;set;} public string version {get;set;}
  public int api {get;set;} public Rule[] rules {get;set;}
  public string assembly {get;set;} public string entry {get;set;} public string description {get;set;}
  public string[] permissions {get;set;}
  public SpriteSpec[] sprites {get;set;}
  public string avatar {get;set;} public string pressed {get;set;}
  public bool Art {get{return api==3;}}
  public bool Allows(string name){return permissions!=null&&Array.IndexOf(permissions,name)>=0;}
 }
 public sealed class Item {
  public Manifest Spec;public string File,Key,Stamp,Error="",Last="尚未触发";public bool Enabled;
  public int[] Hits;public int Runs;
  public ExtensionClient Client;public byte[] Image;public bool TrustPending;
  public bool Code{get{return Spec!=null&&Spec.api==2;}}
  public bool Builtin;
  public Dictionary<string,byte[]> ArtFiles;
  public string Title{get{return Spec==null?File:(Builtin?"内置 · ":"")+Spec.name+"  v"+Spec.version;}}
  public string Details(){if(Spec==null)return File+"\r\n"+Error;
    if(Spec.Art)return "素材包 · 无代码 / "+Spec.id+"\r\n"+Spec.sprites.Length+" 组 PNG 动画。启用后临时替换伙伴外观，停用还原。";
    if(Code)return "API 2 · C# 功能插件 / "+Spec.id+"\r\n"+Spec.description+"\r\n入口："+Spec.assembly+" · "+Spec.entry+"\r\n权限："+string.Join("、",Array.ConvertAll(Spec.permissions,x=>x=="pet"?"伙伴台词与底色":x=="music"?"控制音乐":x=="storage"?"独立存档":x=="system.media"?"打开系统媒体控制台":x=="system.desktop"?"将播放信息和控制同步到桌宠":x=="music.web"?"打开官方音乐网页":x=="pet.dance"?"旧版律动":x=="pet.lyrics"?"由宿主读取本地 LRC 并显示在气泡":x=="pet.transform"?"图片形变":x=="pet.move"?"移动桌宠":x=="audio.bands"?"读取默认输出混音的频段和节拍值（无原始音频）":SceneArt.Label(x)))+"\r\n接收计时与点击事件。将启动独立进程执行插件代码，仅启用可信来源。\r\n"+Error;
   if(Error!="")return File+"\r\n"+Error;
   var lines=new List<string>();foreach(var r in Spec.rules){string action=(r.say!=null?" 对话":"")+(r.plate!=null?" 底色":"")+(r.music!=null?" 音乐:"+r.music:"");lines.Add(EventName(r.on)+(r.phase==null?"":" · "+r.phase)+(r.every>1?" / 每 "+r.every+" 次":"")+" →"+action);}
   return Spec.id+"   ·   "+File+"\r\n"+string.Join("\r\n",lines.ToArray());}
 }
 static readonly string[] events={"start","focus","rest","complete","touch","pause","resume","minute"};
 static readonly string[] labels={"开始计划","专注开始","休息开始","全部完成","点击伙伴","暂停计时","继续计时","每分钟"};
 public static string EventName(string s){if(s=="load")return "扩展已加载";if(s=="open")return "打开面板";if(s=="action")return "按钮操作";int i=Array.IndexOf(events,s);return i<0?s:labels[i];}
 readonly Config c;readonly string folder;readonly Action<string> controlMusic;
 readonly Stopwatch clock=Stopwatch.StartNew();
 public readonly List<Item> Items=new List<Item>();
 string speech,plate;long speechEnd,plateEnd;string phase="";bool paused;int minute,round;
 public string Speech{get{return clock.ElapsedMilliseconds<speechEnd?speech:null;}}
 public string Plate{get{return clock.ElapsedMilliseconds<plateEnd?plate:null;}}
 public PluginRuntime(Config config,string path,Action<string> control,bool load=true){c=config;folder=path;controlMusic=control;if(load)Reload();}
 static void Require(bool ok,string why){if(!ok)throw new InvalidDataException(why);}
 internal static Item Parse(ZipArchiveEntry entry,string file,bool keepImage){
  Require(entry.Length>0&&entry.Length<=65536,"清单必须为 1–65536 字节。");
  byte[] bytes=new byte[(int)entry.Length];using(var input=entry.Open()){
   int used=0;while(used<bytes.Length){int n=input.Read(bytes,used,bytes.Length-used);if(n==0)break;used+=n;}
   Require(used==bytes.Length&&input.ReadByte()==-1,"清单长度错误。");}
  string text=new UTF8Encoding(false,true).GetString(bytes).TrimStart('\uFEFF');
  var json=new JavaScriptSerializer{RecursionLimit=12,MaxJsonLength=65536};
    var m=json.Deserialize<Manifest>(text);Require(m!=null&&(m.api==1||m.api==2||m.api==3),"支持 API 1 规则、API 2 功能、API 3 素材。");
  Require(Regex.IsMatch(m.id??"",@"\A[a-z0-9][a-z0-9._-]{0,63}\z"),"id 仅允许小写字母、数字和 . _ - 。");
  Require(!string.IsNullOrWhiteSpace(m.name)&&m.name.Length<=36&&!Regex.IsMatch(m.name,@"\p{Cc}"),"请填写有效的插件名称。");
  Require(Regex.IsMatch(m.version??"",@"\A[0-9][a-zA-Z0-9._-]{0,23}\z"),"缺少有效版本号。");
    if(m.Art){
    Require(m.assembly==null&&m.entry==null&&m.rules==null&&(m.permissions==null||m.permissions.Length==0),"纯素材包不能请求代码、规则或权限");
    var art=new Item{Spec=m,File=file,Hits=new int[0]};
    using(var hash=SHA256.Create())art.Key=m.id+":art:"+Convert.ToBase64String(hash.ComputeHash(bytes));
    SceneArt.Read(art,entry,keepImage);return art;
   }
   if(m.api==2){
   Require(Regex.IsMatch(m.assembly??"",@"\A[A-Za-z0-9_][A-Za-z0-9_.-]{0,95}\.dll\z",RegexOptions.IgnoreCase),"assembly 必须为同目录的 DLL 文件名");
   Require((m.entry??"").Length<=160&&Regex.IsMatch(m.entry??"",@"\A[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*\z"),"entry 需为公开类型的完整名称");
   Require(!string.IsNullOrWhiteSpace(m.description)&&m.description.Length<=160&&!Regex.IsMatch(m.description,@"\p{Cc}"),"需要 1–160 字单行功能说明");
      Require(m.permissions!=null&&m.permissions.Length<=17,"必须声明 permissions 数组");var grants=new HashSet<string>();
      foreach(string g in m.permissions)Require((g=="window"||g=="storage"||g=="music"||g=="pet"||g=="pet.dance"||g=="pet.lyrics"||g=="pet.transform"||g=="pet.move"||g=="audio.bands"||SceneArt.Permission(g)||MusicTools.Permission(g))&&grants.Add(g),"不支持或重复的权限："+g);
   var path=entry.FullName.Replace('\\','/');path=path.Substring(0,path.LastIndexOf('/')+1)+m.assembly;
   ZipArchiveEntry dll=null;foreach(var e in entry.Archive.Entries)if(String.Equals(e.FullName.Replace('\\','/'),path,StringComparison.OrdinalIgnoreCase)){Require(dll==null,"同名 DLL 重复");dll=e;}
   Require(dll!=null&&dll.Length>=256&&dll.Length<=2097152,"缺少入口 DLL 或超过 2 MiB。");byte[] image=new byte[(int)dll.Length];
   using(var input=dll.Open()){int pos=0;while(pos<image.Length){int n=input.Read(image,pos,image.Length-pos);if(n==0)break;pos+=n;}Require(pos==image.Length&&input.ReadByte()==-1&&image[0]==77&&image[1]==90,"入口不是有效的 DLL");}
   string identity;using(var hash=SHA256.Create())identity=m.id+":v2:"+Convert.ToBase64String(hash.ComputeHash(bytes))+":"+Convert.ToBase64String(hash.ComputeHash(image));
    var code=new Item{Spec=m,File=file,Key=identity,Hits=new int[0],Image=keepImage?image:null};
    if(m.sprites!=null){Require(m.Allows("pet.assets"),"素材需声明 pet.assets");SceneArt.Read(code,entry,keepImage);}return code;
  }
  Require(m.rules!=null&&m.rules.Length>=1&&m.rules.Length<=64,"需要 1–64 条 rules 规则。");
  foreach(var r in m.rules){Require(r!=null&&Array.IndexOf(events,r.on)>=0,"未知事件，请查看插件开发说明。");
   Require(r.phase==null||r.phase=="学习"||r.phase=="工作"||r.phase=="休息"||r.phase=="完成","未知阶段。");
   Require(r.every>=1&&r.every<=999&&r.seconds>=1&&r.seconds<=60,"every 应为 1–999，seconds 应为 1–60。");
   Require(r.say!=null||r.plate!=null||r.music!=null,"规则至少需要 say、plate 或 music 动作。");
   Require(r.say==null||(!string.IsNullOrWhiteSpace(r.say)&&r.say.Length<=80&&!Regex.IsMatch(r.say,@"\p{Cc}")),"对话需为 1–80 字单行文本。");
   Require(r.plate==null||Regex.IsMatch(r.plate,@"\A#[0-9a-fA-F]{6}\z"),"底色必须是 #RRGGBB。");
   Require(r.music==null||r.music=="play"||r.music=="pause"||r.music=="next"||r.music=="previous","未知音乐操作。");}
  string key;using(var hash=SHA256.Create())key=m.id+":"+Convert.ToBase64String(hash.ComputeHash(bytes));
  return new Item{File=file,Spec=m,Key=key,Hits=new int[m.rules.Length]};
 }
 public Item Inspect(string path){return Storage.InspectPlugin(path);}
 public bool IncludeBuiltins;
 public Item ReadInstalled(Item item,bool image=false){
  if(!item.Builtin)return Storage.InspectPlugin(Path.Combine(folder,item.File),image);
  using(var s=typeof(PluginRuntime).Assembly.GetManifestResourceStream("Builtin."+item.File)){
   if(s==null)throw new InvalidDataException("内置资源不存在："+item.File);
   var p=Storage.ReadPlugin(s,item.File,image);p.Builtin=true;return p;
  }
 }
 public void Reload(){
  Directory.CreateDirectory(folder);var files=Directory.GetFiles(folder,"*.zip");Array.Sort(files,StringComparer.OrdinalIgnoreCase);
  var next=new List<Item>();
  var known=new HashSet<string>();var reserved=new HashSet<string>();
  if(IncludeBuiltins)foreach(string name in typeof(PluginRuntime).Assembly.GetManifestResourceNames()){
   if(!name.StartsWith("Builtin.",StringComparison.Ordinal)||!name.EndsWith(".zip",StringComparison.Ordinal))continue;
   var p=ReadInstalled(new Item{Builtin=true,File=name.Substring(8)});Require(known.Add(p.Spec.id),"内置 ID 重复");reserved.Add(p.Spec.id);
   p.Enabled=Array.IndexOf(c.enabledPlugins??new string[0],p.Key)>=0;
   if(!p.Enabled&&Array.Exists(c.enabledPlugins??new string[0],k=>k!=null&&k.StartsWith(p.Spec.id+":",StringComparison.Ordinal)))p.Last="内置版已更新，请重新确认权限";
   next.Add(p);
  }
  foreach(string f in files)try{
   Item p=Inspect(f);if(reserved.Contains(p.Spec.id))continue;
   Require(known.Add(p.Spec.id),"重复插件 ID："+p.Spec.id);p.Enabled=Array.IndexOf(c.enabledPlugins??new string[0],p.Key)>=0;
   if(!p.Enabled&&Array.Exists(c.enabledPlugins??new string[0],k=>k!=null&&k.StartsWith(p.Spec.id+":",StringComparison.Ordinal)))p.Last="清单已变化，需重新启用";
   next.Add(p);
   }catch(Exception e){next.Add(new Item{File=Path.GetFileName(f),Error=e.Message});}
  foreach(var p in next)if(!p.Builtin)try{p.Stamp=Storage.PackageStamp(Path.Combine(folder,p.File));}catch(IOException){}catch(UnauthorizedAccessException){}
  Dispose();Items.Clear();Items.AddRange(next);ClearEffects();
  foreach(var p in Items)if(p.Enabled&&p.Code){try{if(SafeMode){p.Enabled=false;p.Last="安全模式，已停用";}else if(ExtensionClient.Approved(p.Key))StartCode(p);else{p.Enabled=false;p.Last="需要在本机确认启用";}}
   catch(Exception e){p.Enabled=false;p.TrustPending=true;p.Error="无法读取授权，暂未启动："+e.Message;}}
   foreach(var p in Items)if(p.Enabled&&p.Spec.Art)StartArt(p);
   Persist();
 }
 void StartArt(Item p){try{Require(!SafeMode,"安全模式不加载素材");var copy=ReadInstalled(p,true);Require(copy.Key==p.Key,"素材已变化，请重新加载");SceneArt.Attach(p,copy);p.Last="外观已加载";}catch(Exception e){Fail(p,e);}}
 public Item Install(string path,Item preview,bool enable){
  Require(!Items.Exists(p=>p.Builtin&&p.Spec.id==preview.Spec.id),"这是游戏自带的插件，请直接在插件管理中启用。自制插件请使用独立 ID。");
  Require(!Items.Exists(p=>p.Spec!=null&&p.Spec.id==preview.Spec.id),"相同 ID 已存在，请先在「插件管理」删除旧版，再重新导入。");
  Item installed=Storage.Import(path,folder,preview.Key);
  installed.Stamp=Storage.PackageStamp(Path.Combine(folder,installed.File));
  Items.Add(installed);Items.Sort((a,b)=>StringComparer.OrdinalIgnoreCase.Compare(a.File,b.File));if(enable)SetEnabled(installed,true);else{installed.Last="仅安装，未授权";Persist();}return installed;
 }
 public void Uninstall(Item p){
  Require(p!=null&&Items.Contains(p),"插件列表已变化，请重新加载。");
  Require(!p.Builtin,"内置插件可停用，不可删除。");
  string path=Storage.InstalledPath(folder,p.File);string stamp=Storage.PackageStamp(path);
  Require(stamp=="missing"||(stamp!="link"&&stamp==p.Stamp),"插件文件已变化或为链接，请重新加载后核对。");
  bool active=p.Enabled;StopCode(p);p.Enabled=false;p.TrustPending=false;p.Last="已停用";if(active)ClearEffects();Persist();
  if(p.Code&&ExtensionClient.Approved(p.Key))ExtensionClient.Approve(p.Key,false);
  Storage.RemoveInstalled(folder,p);Items.Remove(p);Persist();
 }
 public void SetEnabled(Item p,bool enabled){if(!Items.Contains(p)||p.Spec==null)return;
   StopCode(p);p.TrustPending=false;p.Enabled=enabled;p.Error="";p.Last=enabled?"等待事件":"已停用";Array.Clear(p.Hits,0,p.Hits.Length);if(!enabled)ClearEffects();
   if(p.Code){try{Require(!enabled||!SafeMode,"安全模式禁止运行代码扩展，请正常重启");ExtensionClient.Approve(p.Key,enabled);if(enabled)StartCode(p);}catch(Exception e){Fail(p,e);}}else if(p.Spec.Art&&enabled)StartArt(p);Persist();}
 public bool Changed,SafeMode;int remaining;long nextTick;
 static void StopCode(Item p){SceneArt.Detach(p);if(p.Client==null)return;var old=p.Client;p.Client=null;old.Dispose();}
 public void Dispose(){foreach(var p in Items)StopCode(p);}
 void Fail(Item p,Exception e){StopCode(p);p.Enabled=false;p.Error="功能插件已停用："+e.Message;p.Last="异常";Changed=true;Persist();
  try{var path=Path.Combine(Directory.GetParent(folder).FullName,"Saves","extensions.log");string why=e.Message.Replace('\r',' ').Replace('\n',' ');if(why.Length>500)why=why.Substring(0,500);File.AppendAllText(path,DateTime.Now.ToString("s")+" "+p.Spec.id+" "+why+Environment.NewLine);}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void StartCode(Item p){try{
  Require(Items.FindAll(i=>i.Client!=null).Count<8,"最多同时启用 8 个功能插件");
  var loaded=ReadInstalled(p,true);Require(loaded.Key==p.Key,"清单或 DLL 已改变，请重新加载");
  p.Client=new ExtensionClient(p,loaded.Image,Path.Combine(Directory.GetParent(folder).FullName,"Saves","Extensions"));
  if(loaded.ArtFiles!=null)SceneArt.Attach(p.Client,loaded);
  p.Last="启动中";SendCode(p,"load",null,null);
 }catch(Exception e){Fail(p,e);}}
 void SendCode(Item p,string name,string action,string text){if(p.Client==null)return;
  p.Client.Send(new Shijian.SDK.Input{Event=name,Action=action,Text=text,Phase=phase,Round=round,Paused=paused,Remaining=remaining,UtcMilliseconds=(DateTime.UtcNow.Ticks-621355968000000000L)/10000});}
 public void OpenWindow(Item p){if(p.Client==null||!p.Spec.Allows("window"))return;
  p.Client.Show((action,text)=>SendCode(p,"action",action,text));SendCode(p,"open",null,null);}
 public void Embed(Item p,System.Windows.Forms.Panel panel){if(p.Client==null||!p.Spec.Allows("window"))return;
  p.Client.Embed(panel,(action,text)=>SendCode(p,"action",action,text));SendCode(p,"open",null,null);}
 public void Tick(){bool tick=clock.ElapsedMilliseconds>=nextTick;if(tick)nextTick=clock.ElapsedMilliseconds+1000;
  foreach(var p in Items){if(p.Client==null)continue;try{
   if(tick)SendCode(p,"tick",null,null);
   var r=p.Client.Poll();if(r==null)continue;
   if(r.Music!=null)controlMusic(r.Music);
   long until=clock.ElapsedMilliseconds+r.Seconds*1000L;
   if(r.Speech!=null){speech=r.Speech;speechEnd=until;}if(r.Plate!=null){plate=r.Plate;plateEnd=until;}
   if(p.Client.Last!="tick"&&p.Client.Last!="frame"){p.Runs++;p.Last=DateTime.Now.ToString("HH:mm:ss")+"  "+EventName(p.Client.Last);}
  }catch(Exception e){Fail(p,e);}}
 }
  void Persist(){c.enabledPlugins=Items.FindAll(p=>p.Enabled||p.TrustPending).ConvertAll(p=>p.Key).ToArray();}
 void ClearEffects(){speechEnd=plateEnd=0;}
 public void Restart(){phase="";paused=false;round=0;ClearEffects();foreach(var p in Items)if(p.Hits!=null)Array.Clear(p.Hits,0,p.Hits.Length);}
 public void Observe(Snapshot state){
  bool first=phase=="",changed=phase!=state.phase||round!=state.round;bool wasPaused=paused;
  phase=state.phase;round=state.round;paused=state.paused;remaining=state.remaining;int minutes=(state.remaining+59)/60;
  if(first)Fire("start");
  if(changed)Fire(phase=="休息"?"rest":phase=="完成"?"complete":"focus");
  else if(minutes<minute&&minutes>0)Fire("minute");
  if(!first&&paused!=wasPaused)Fire(paused?"pause":"resume");minute=minutes;
 }
 public void Fire(string ev){foreach(var p in Items){if(!p.Enabled)continue;
   try{if(p.Spec.Art)continue;if(p.Code){SendCode(p,ev,null,null);continue;}for(int i=0;i<p.Spec.rules.Length;i++){
   var r=p.Spec.rules[i];if(r.on!=ev||(r.phase!=null&&r.phase!=phase))continue;
   int n=++p.Hits[i];if(n%r.every!=0)continue;
   long until=clock.ElapsedMilliseconds+1000L*r.seconds;
   if(r.music!=null)controlMusic(r.music);
   if(r.say!=null){speech=r.say.Replace("{phase}",phase).Replace("{round}",round.ToString()).Replace("{count}",n.ToString()).Replace("{user}",c.user??"").Replace("{pet}",c.pet??"");speechEnd=until;}
   if(r.plate!=null){plate=r.plate;plateEnd=until;}
   p.Runs++;p.Last=DateTime.Now.ToString("HH:mm:ss")+"  "+EventName(ev);
  }}catch(Exception e){p.Enabled=false;p.Error="执行失败："+e.Message;Persist();}
 }}
}
