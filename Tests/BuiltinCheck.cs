using System;using System.IO;using System.Collections;using System.Reflection;
class BuiltinCheck {
 static object Get(object o,string name){return o.GetType().GetField(name).GetValue(o);}
 static object Call(object o,string name,params object[] args){return o.GetType().GetMethod(name).Invoke(o,args);}
 static void Must(bool ok,string msg){if(!ok)throw new Exception(msg);}
 static int Main(){try{
  var a=Assembly.Load(File.ReadAllBytes("Release/柿间.exe"));string folder=Path.GetFullPath("Tests/SDK13-QA-"+Guid.NewGuid().ToString("N")+"/Plugins");Directory.CreateDirectory(folder);
  var type=a.GetType("PluginRuntime");var cfg=Activator.CreateInstance(a.GetType("Config"));var runtime=Activator.CreateInstance(type,new object[]{cfg,folder,new Action<string>(x=>{}),false});type.GetField("IncludeBuiltins").SetValue(runtime,true);
  using((IDisposable)runtime){Call(runtime,"Reload");var items=(IList)Get(runtime,"Items");Must(items.Count==6,"six builtins");
   foreach(object item in items){Must((bool)Get(item,"Builtin")&&!(bool)Get(item,"Enabled"),"new install");var original=Call(runtime,"ReadInstalled",item,true);Must((string)Get(original,"Key")== (string)Get(item,"Key"),"resource mismatch");Console.WriteLine((string)item.GetType().GetProperty("Title").GetValue(item,null));bool refused=false;try{Call(runtime,"Uninstall",item);}catch(TargetInvocationException ex){refused=ex.InnerException is InvalidDataException;}Must(refused,"removal guard");}
   File.Copy("Release/音乐插件/SystemMusic.zip",Path.Combine(folder,"legacy.zip"));Call(runtime,"Reload");Must(items.Count==6&&File.Exists(Path.Combine(folder,"legacy.zip")),"preserve old zip");
   const string file="CreatorKit/Breathing.zip";var preview=Call(runtime,"Inspect",file);var third=Call(runtime,"Install",file,preview,false);Must(items.Count==7&&!(bool)Get(third,"Builtin"),"third party");Call(runtime,"Uninstall",third);Call(runtime,"Reload");Must(items.Count==6,"restore");
  }Console.WriteLine("PASS embedded ZIPs, disabled by default, immutable, duplicate isolation, independent import and removal");return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
}
