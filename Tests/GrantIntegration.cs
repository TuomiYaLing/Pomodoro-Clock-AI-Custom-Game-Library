using System;using System.Collections;using System.Diagnostics;using System.IO;using System.Reflection;using System.Threading;using System.Web.Script.Serialization;
class GrantIntegration {
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
 static object Field(object o,string n){return o.GetType().GetField(n,F).GetValue(o);}
 static object Call(object o,string n,params object[] v){return o.GetType().GetMethod(n,F).Invoke(o,v);}
 static int Main(string[] args){try{return Run(args[0]);}catch(Exception e){Console.WriteLine(e.GetBaseException().Message);return 10;}}
 static int Run(string mode){
  string root=AppDomain.CurrentDomain.BaseDirectory;if(!Path.GetFileName(root.TrimEnd('\\')).StartsWith("GrantQA-"))return 7;
  var asm=Assembly.Load(File.ReadAllBytes(Path.Combine(root,"柿间.exe")));var json=new JavaScriptSerializer();var configType=asm.GetType("Config");string settings=Path.Combine(root,"test.json");
  var c=File.Exists(settings)?json.Deserialize(File.ReadAllText(settings),configType):Activator.CreateInstance(configType);
  using(var host=(IDisposable)Activator.CreateInstance(asm.GetType("PluginRuntime"),F,null,new object[]{c,Path.Combine(root,"Plugins"),new Action<string>(s=>{}),true},null)){
   var list=(IList)Field(host,"Items");if(list.Count!=2)return 2;
   foreach(object item in list){if(mode=="enable"||mode=="revoke")Call(host,"SetEnabled",item,mode=="enable");}
   var sw=Stopwatch.StartNew();while(sw.ElapsedMilliseconds<7500){Call(host,"Tick");bool done=true;foreach(object item in list)if((bool)Field(item,"Enabled")&&(int)Field(item,"Runs")==0)done=false;if(done)break;Thread.Sleep(25);}
   foreach(object item in list){string err=(string)Field(item,"Error");bool active=(bool)Field(item,"Enabled");Console.WriteLine(mode+" "+Field(item,"File")+" enabled="+active+" runs="+Field(item,"Runs")+" "+err);if(err!=""||active!=(mode=="enable"||mode=="restart")||(active&&(int)Field(item,"Runs")==0))return 3;}
   File.WriteAllText(settings,json.Serialize(c));
  }return 0;
 }
}
