using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

// Images are addressed by pack-local identifiers. No archive path becomes a filesystem path.
public sealed class SpriteSpec {
 public string id {get;set;}
 public string[] frames {get;set;}
 public int fps {get;set;}
}
sealed class SceneArt:IDisposable {
 static readonly Dictionary<object,SceneArt> loaded=new Dictionary<object,SceneArt>();
 static readonly List<object> skins=new List<object>();
 static int totalPixels;
 public static int Revision;
 public static bool HasSkin{get{return skins.Count>0;}}
 public static bool Animated{get{return HasSkin&&loaded[skins[skins.Count-1]].animated;}}
 public static bool Permission(string s){return s=="pet.idle"||s=="pet.rotate"||s=="pet.particles"||s=="pet.companions"||s=="pet.assets";}
 public static string Label(string s){switch(s){case "pet.idle":return "无音乐时持续运行";case "pet.rotate":return "旋转伙伴图片";case "pet.particles":return "绘制粒子";case "pet.companions":return "绘制和交互小伙伴";case "pet.assets":return "使用包内图片";default:return "交互窗口";}}
 static void Check(bool ok,string why){if(!ok)throw new InvalidDataException(why);}
 static int Big(byte[] b,int i){return b[i]<<24|b[i+1]<<16|b[i+2]<<8|b[i+3];}
 static int Size(byte[] b){
  Check(b.Length>=33&&Big(b,0)==unchecked((int)0x89504e47)&&Big(b,4)==0x0d0a1a0a&&Big(b,8)==13&&Big(b,12)==0x49484452,"需要标准 PNG 图片");
  int w=Big(b,16),h=Big(b,20);Check(w>0&&h>0&&w<=1024&&h<=1024,"单帧尺寸上限 1024 × 1024");return w*h;
 }
 public static void Read(PluginRuntime.Item p,ZipArchiveEntry manifest,bool keep){
  var m=p.Spec;Check(m.sprites!=null&&m.sprites.Length>=1&&m.sprites.Length<=16,"需要 1–16 组素材");
  var ids=new HashSet<string>();var files=new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);
  string path=manifest.FullName.Replace('\\','/');string dir=path.Substring(0,path.LastIndexOf('/')+1);
  var entries=new Dictionary<string,ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
  foreach(var entry in manifest.Archive.Entries){if(entry.Name.Length==0)continue;var n=entry.FullName.Replace('\\','/');Check(!entries.ContainsKey(n),"素材条目重名");entries.Add(n,entry);}
  int size=0,pixels=0,frames=0;
  using(var sha=SHA256.Create())foreach(var spec in m.sprites){
   Check(spec!=null&&Regex.IsMatch(spec.id??"",@"\A[a-z][a-z0-9_]{0,31}\z")&&ids.Add(spec.id),"素材 ID 无效或重复");
   Check(spec.frames!=null&&spec.frames.Length>=1&&spec.frames.Length<=64&&spec.fps>=0&&spec.fps<=30,"每组 1–64 帧，帧率上限 30");
   foreach(var file in spec.frames){
    Check(++frames<=128&&Regex.IsMatch(file??"",@"\A(?:[A-Za-z0-9_-]+/)*[A-Za-z0-9_-]+\.png\z",RegexOptions.IgnoreCase),"帧数过多或 PNG 名称无效");
    if(files.ContainsKey(file))continue;
    ZipArchiveEntry entry;Check(entries.TryGetValue(dir+file,out entry),"缺少帧："+file);
    Check(entry.Length>=33&&entry.Length<=2097152&&size+entry.Length<=8388608,"单帧上限 2 MiB，整包图片上限 8 MiB");
    var b=new byte[(int)entry.Length];using(var input=entry.Open()){int i=0;while(i<b.Length){int n=input.Read(b,i,b.Length-i);Check(n>0,"图片不完整");i+=n;}Check(input.ReadByte()==-1,"图片长度异常");}
    pixels+=Size(b);Check(pixels<=4194304,"图片总像素超过 4M");size+=b.Length;files.Add(file,b);p.Key+=":"+Convert.ToBase64String(sha.ComputeHash(b));
   }
  }
  if(m.Art){Check(m.avatar!=null&&ids.Contains(m.avatar)&&(m.pressed==null||ids.Contains(m.pressed)),"主图或点击动画未声明");Check(entries.Count==files.Count+1,"纯素材包只能包含清单和已声明的 PNG");}
  if(keep)p.ArtFiles=files;
 }
 readonly Dictionary<string,Bitmap> pictures=new Dictionary<string,Bitmap>(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,SpriteSpec> groups=new Dictionary<string,SpriteSpec>();
 string normal,pressed;int pixels;bool animated;
 public static void Attach(object key,PluginRuntime.Item item){
  var art=new SceneArt();try{
   foreach(var pair in item.ArtFiles){int n=Size(pair.Value);Check(totalPixels+n<=16777216,"已启用素材像素总量超出限制");
    using(var stream=new MemoryStream(pair.Value,false))using(var image=Image.FromStream(stream,false,true)){
     Check(image.RawFormat.Guid==ImageFormat.Png.Guid&&image.Width*image.Height==n,"无效 PNG");
     art.pictures.Add(pair.Key,new Bitmap(image));art.pixels+=n;totalPixels+=n;
    }
   }
   foreach(var g in item.Spec.sprites){art.groups.Add(g.id,g);art.animated|=g.frames.Length>1;}
   art.normal=item.Spec.avatar;art.pressed=item.Spec.pressed;loaded.Add(key,art);if(item.Spec.Art)skins.Add(key);Revision++;
  }catch{art.Dispose();throw;}
 }
 public static void Detach(object key){SceneArt art;if(key!=null&&loaded.TryGetValue(key,out art)){skins.Remove(key);loaded.Remove(key);art.Dispose();Revision++;}}
 public static bool Has(object key,string id){SceneArt a;return key!=null&&id!=null&&loaded.TryGetValue(key,out a)&&a.groups.ContainsKey(id);}
 public static Bitmap Get(object key,string id,long ms){
  if(!Has(key,id))return null;var a=loaded[key];var g=a.groups[id];int index=(int)((Math.Max(0,ms)*(g.fps==0?8:g.fps)/1000)%g.frames.Length);return a.pictures[g.frames[index]];
 }
 public static Bitmap Skin(long now,long touched){if(!HasSkin)return null;object key=skins[skins.Count-1];var a=loaded[key];bool tap=a.pressed!=null&&now>=touched&&now-touched<550;return Get(key,tap?a.pressed:a.normal,tap?now-touched:now);}
 public void Dispose(){foreach(var image in pictures.Values)image.Dispose();pictures.Clear();totalPixels-=pixels;pixels=0;}
}
