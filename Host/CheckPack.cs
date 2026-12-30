using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
class CheckPack {
 // Validate only: never load an author DLL or unpack files.
 static int Main(string[] args){
  if(args.Length==0){Console.WriteLine("CheckPack.exe <file.zip> [...]");return 2;}
  var ids=new HashSet<string>();int result=0;
  foreach(string name in typeof(CheckPack).Assembly.GetManifestResourceNames())if(name.StartsWith("Builtin."))using(var s=typeof(CheckPack).Assembly.GetManifestResourceStream(name))ids.Add(Storage.ReadPlugin(s,name).Spec.id);
  foreach(var path in args)try{
   var item=Storage.InspectPlugin(path,true);var m=item.Spec;
   if(!ids.Add(m.id))throw new InvalidDataException("作品 ID 与内置插件或本次其他作品重复");
   using(var f=File.OpenRead(path))using(var zip=new ZipArchive(f,ZipArchiveMode.Read)){
    int expected=1+(item.Code?1:0)+(item.ArtFiles==null?0:item.ArtFiles.Count),actual=0;
    foreach(var e in zip.Entries)if(e.Name.Length>0)actual++;
    if(actual!=expected)throw new InvalidDataException("请移除未声明文件，发布包仅需清单、声明过的 PNG 和入口 DLL");
   }
   if(item.ArtFiles!=null){try{SceneArt.Attach(item,item);}finally{SceneArt.Detach(item);}}
   using(var h=SHA256.Create())using(var input=File.OpenRead(path))Console.WriteLine("OK  {0}  {1}  API {2}  {3}\nSHA256 {4}",m.id,m.version,m.api,item.Code?"DLL / requires review":"data",BitConverter.ToString(h.ComputeHash(input)).Replace("-",""));
  }catch(Exception e){Console.Error.WriteLine(Path.GetFileName(path)+": "+e.Message);result=1;}
  return result;
 }
}
