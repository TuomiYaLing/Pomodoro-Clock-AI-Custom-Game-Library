using System;
using System.IO;
using System.Reflection;
using System.Collections;
class ReleaseImport {
 static BindingFlags F=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 static object Field(object o,string n){return o.GetType().GetField(n,F).GetValue(o);}
 static object Call(object o,string n,params object[] args){return o.GetType().GetMethod(n,F).Invoke(o,args);}
 static int Main(string[] args){try{return Run(args);}catch(Exception e){Console.WriteLine(e.GetType().Name+" "+e.Message);return 10;}}
 static int Run(string[] args){
  var root=Path.GetFullPath(args[0]);var a=Assembly.Load(File.ReadAllBytes(Path.Combine(root,"柿间.exe")));
  string dir=Directory.CreateDirectory(Path.Combine("Tests","ImportQA-"+Guid.NewGuid().ToString("N"),"Plugins")).FullName;
  var runtime=Activator.CreateInstance(a.GetType("PluginRuntime"),F,null,new object[]{Activator.CreateInstance(a.GetType("Config")),dir,new Action<string>(s=>{}),true},null);
  bool old=args.Length>1;int count=0;
  foreach(string name in new[]{"SystemMusic","OnlineMusic"}){
   var file=Path.Combine(root,"音乐插件",name+".zip");
   try{var p=Call(runtime,"Inspect",file);Call(runtime,"Install",file,p,false);Console.WriteLine(name+" installed without activation");count++;}
   catch(Exception e){Console.WriteLine(name+": "+e.GetBaseException().Message);if(!old)return 2;}
  }
  if(old)return count==0?0:3;
  Call(runtime,"Reload");IList all=(IList)Field(runtime,"Items");if(all.Count!=2)return 4;
  foreach(object item in all){if((bool)Field(item,"Enabled")||Field(item,"Spec")==null)return 5;
   object spec=Field(item,"Spec");var tool=a.GetType("MusicTools").GetMethod("Allowed");var id=(string)Field(item,"File")=="SystemMusic.zip"?"sessions":"netease";
   if(id=="sessions"&&(!(bool)tool.Invoke(null,new object[]{spec,"action","follow"})||!(bool)tool.Invoke(null,new object[]{spec,"action","local"})))return 11;
   if((bool)tool.Invoke(null,new object[]{spec,"tick","follow"})||(id=="netease"&&(bool)tool.Invoke(null,new object[]{spec,"action","follow"})))return 12;
   foreach(var op in new[]{"webfollow","weblocal"})if((bool)tool.Invoke(null,new object[]{spec,"action",op})!=(id=="netease")||(bool)tool.Invoke(null,new object[]{spec,"tick",op}))return 13;
   foreach(string ev in new[]{"action","tick"})if((bool)tool.Invoke(null,new object[]{spec,ev,id})!=(ev=="action"))return 6;
   if((bool)tool.Invoke(null,new object[]{spec,"action",id=="sessions"?"qq":"sessions"}))return 7;
  }
  var sdk=Assembly.Load(File.ReadAllBytes(Path.Combine(root,"SDK","Shijian.SDK.dll")));if(sdk.GetType("Shijian.SDK.Result").GetField("OpenTool")==null)return 8;
  foreach(string file in new[]{"MusicWeb.exe","Microsoft.Web.WebView2.Core.dll","Microsoft.Web.WebView2.WinForms.dll","WebView2Loader.dll"})if(!File.Exists(Path.Combine(root,"SDK","Web",file)))return 9;
  Console.WriteLine("PASS: release executable, reload, action gating, SDK, Web dependencies");return 0;
 }
}
