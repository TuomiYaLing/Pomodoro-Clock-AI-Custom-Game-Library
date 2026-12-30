using System;
using System.IO;
using System.Reflection;
using System.Security;
using System.Security.Permissions;
using System.Text;
using System.Web.Script.Serialization;
using Shijian.SDK;

// Only the worker sees the extension assembly. Never pass a desktop object to its AppDomain.
public sealed class Boundary:MarshalByRefObject {
 IExtension extension;

 public string Load(byte[] image,string name){
  try{
   if(AppDomain.CurrentDomain.IsFullyTrusted)return "插件权限隔离未生效";
   var assembly=Assembly.Load(image);if(assembly.IsFullyTrusted)return "拒绝在完全信任下加载插件";
   var type=assembly.GetType(name,true,false);
   if(!typeof(IExtension).IsAssignableFrom(type)||!type.IsPublic||type.IsAbstract)return "入口必须为公开的 IExtension 实现";
   extension=(IExtension)Activator.CreateInstance(type);return null;
  }catch(Exception e){return e.GetType().Name+": "+e.Message;}
 }
 public Result Dispatch(Input input,out string error){
  error=null;try{return extension.Handle(input)??new Result();}
  catch(Exception e){error=e.GetType().Name+": "+e.Message;return null;}
 }
}
static class Worker {
 static void Reply(string status,string value){Console.WriteLine(status+Convert.ToBase64String(Encoding.UTF8.GetBytes(value)));Console.Out.Flush();}
 static int Main(){
  try{
   var inputPipe=new StreamReader(Console.OpenStandardInput(),new UTF8Encoding(false,true),true);
   var entry=inputPipe.ReadLine();if(string.IsNullOrEmpty(entry))return 1;
   var data=Convert.FromBase64String(inputPipe.ReadLine());if(data.Length>2097152)throw new InvalidDataException();
   var set=new PermissionSet(PermissionState.None);set.AddPermission(new SecurityPermission(SecurityPermissionFlag.Execution));
   var setup=new AppDomainSetup{ApplicationBase=AppDomain.CurrentDomain.BaseDirectory,DisallowCodeDownload=true,DisallowBindingRedirects=true};
   var sandbox=AppDomain.CreateDomain("ShijianExtension",null,setup,set);
   var boundary=(Boundary)sandbox.CreateInstanceAndUnwrap(typeof(Boundary).Assembly.FullName,typeof(Boundary).FullName);
   string message=boundary.Load(data,entry);if(message!=null){Reply("!",message);return 2;}
   var json=new JavaScriptSerializer{MaxJsonLength=131072,RecursionLimit=10};string line;
   while((line=inputPipe.ReadLine())!=null){
    var input=json.Deserialize<Input>(Encoding.UTF8.GetString(Convert.FromBase64String(line)));
    var result=boundary.Dispatch(input,out message);
    if(message!=null){Reply("!",message);return 3;}
    Reply("+",json.Serialize(result));if(input.Event=="unload")break;
   }
   return 0;
  }catch(Exception e){Reply("!",e.GetType().Name+": "+e.Message);return 4;}
 }
}
