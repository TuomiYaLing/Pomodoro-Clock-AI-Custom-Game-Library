using System;
using System.IO;
using System.Reflection;
class TrustCheck {
 static int Main(string[] args){
  var a=Assembly.Load(File.ReadAllBytes(args[0]));var t=a.GetType("UserTrust");
  string key="test-only:"+args[1];var file=(string)t.GetMethod("FileFor",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{key});
  Func<bool> read=()=> (bool)t.GetMethod("Approved").Invoke(null,new object[]{key});
  Action<bool> write=x=>t.GetMethod("Set").Invoke(null,new object[]{key,x});
  Console.WriteLine(args[2]+" : "+Path.GetDirectoryName(file));
  try{
   if(args[2]=="grant"){if(read())return 1;write(true);return read()?0:2;}
   if(args[2]=="revoke"){if(!read())return 3;write(false);return read()?4:0;}
   if(args[2]=="denied"){if(read())return 5;Directory.CreateDirectory(file);try{try{write(true);return 6;}catch(TargetInvocationException e){Console.WriteLine(e.GetBaseException().GetType().Name+" rejected, no activation");return 0;}}finally{Directory.Delete(file,false);}}
   return read()?7:0;
  }catch(Exception e){Console.WriteLine(e.GetBaseException().Message);return 9;}
 }
}
