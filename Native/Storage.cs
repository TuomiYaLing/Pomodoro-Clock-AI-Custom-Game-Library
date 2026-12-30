using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
static class Storage {
 internal static PluginRuntime.Item ReadPlugin(Stream input,string zip,bool keepImage=false){
  if(!String.Equals(Path.GetExtension(zip),".zip",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("请使用 ZIP 文件。");
   if(input.Length>128L*1024*1024)throw new InvalidDataException("压缩包不能超过 128 MB。");
   using(var archive=new ZipArchive(input,ZipArchiveMode.Read,true)){
    if(archive.Entries.Count>256)throw new InvalidDataException("最多允许 256 个条目。");
    ZipArchiveEntry entry=null;long total=0;
    foreach(var item in archive.Entries){
     var path=item.FullName.Replace('\\','/');
     if(path.StartsWith("/")||path.Contains(":")||("/"+path+"/").Contains("/../"))throw new InvalidDataException("插件包含不安全路径。");
     if(path.EndsWith("/"))continue;
     if(item.Length>536870912-total)throw new InvalidDataException("插件展开后不能超过 512 MB。");
     total+=item.Length;
     if(!String.Equals(Path.GetFileName(path),"manifest.json",StringComparison.OrdinalIgnoreCase))continue;
     if(entry!=null)throw new InvalidDataException("包含多个 manifest.json，无法确定插件入口。");
     entry=item;
    }
     if(entry==null)throw new InvalidDataException("未找到 manifest.json，请选择柿间规则、功能或素材包。");
    try{return PluginRuntime.Parse(entry,Path.GetFileName(zip),keepImage);}
    catch(ArgumentException){throw new InvalidDataException("manifest.json 不是有效的 UTF-8 JSON，或字段类型错误。");}
   }
 }
 public static PluginRuntime.Item InspectPlugin(string zip,bool keepImage=false){
  using(var input=File.Open(zip,FileMode.Open,FileAccess.Read,FileShare.Read))return ReadPlugin(input,zip,keepImage);
 }
 public static PluginRuntime.Item Import(string zip,string folder,string approvedKey=null){
  using(var input=File.Open(zip,FileMode.Open,FileAccess.Read,FileShare.Read)){
   var plugin=ReadPlugin(input,zip);
   if(approvedKey!=null&&plugin.Key!=approvedKey)throw new InvalidDataException("确认后清单或 DLL 发生变化，请重新导入。");
   Directory.CreateDirectory(folder);
   input.Position=0;
   string dest=Path.Combine(folder,Path.GetFileName(zip));
   if(File.Exists(dest))throw new IOException("该文件夹内已有同名插件。请先重命名，不会覆盖原包。");
   string tmp=Path.Combine(folder,Guid.NewGuid().ToString("N")+".part");
   try{using(var output=File.Open(tmp,FileMode.CreateNew,FileAccess.Write))input.CopyTo(output);File.Move(tmp,dest);}
   finally{if(File.Exists(tmp))File.Delete(tmp);}
   return plugin;
  }
 }
  public static string InstalledPath(string folder,string name){
   string root=Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar);
   if(string.IsNullOrWhiteSpace(name)||name!=Path.GetFileName(name)||name.Contains(":")||!string.Equals(Path.GetExtension(name),".zip",StringComparison.OrdinalIgnoreCase))throw new IOException("只允许删除插件目录中的 ZIP。");
   string path=Path.GetFullPath(Path.Combine(root,name));
   if(!string.Equals(Path.GetDirectoryName(path),root,StringComparison.OrdinalIgnoreCase)||(File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)throw new IOException("插件目录路径异常，已取消删除。");
   return path;
  }
  public static string PackageStamp(string path){
   var file=new FileInfo(path);if(!file.Exists)return "missing";
   if((file.Attributes&FileAttributes.ReparsePoint)!=0)return "link";
   return file.Length+":"+file.LastWriteTimeUtc.Ticks+":"+file.CreationTimeUtc.Ticks;
  }
  public static void RemoveInstalled(string folder,PluginRuntime.Item item){
   string path=InstalledPath(folder,item.File);string stamp=PackageStamp(path);
   if(stamp=="missing")return;
   if(stamp=="link"||item.Stamp!=stamp)throw new IOException("文件已变化或为链接，未删除。请重新加载后核对。");
   File.Delete(path);
  }
  public static void Reset(string saves,Config c){
  string backup=Path.Combine(saves,"Backups",DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
  Directory.CreateDirectory(backup);var moved=new List<string>();
  try{foreach(string name in new[]{"settings.json","settings.json.bak","settings.json.tmp","history.csv"}){
   string src=Path.Combine(saves,name);if(!File.Exists(src))continue;
   File.Move(src,Path.Combine(backup,name));moved.Add(name);
  }}catch{foreach(string name in moved)File.Move(Path.Combine(backup,name),Path.Combine(saves,name));throw;}
  var defaults=new Config();foreach(var field in typeof(Config).GetFields(System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public))if(!field.IsInitOnly)field.SetValue(c,field.GetValue(defaults));
 }
}
