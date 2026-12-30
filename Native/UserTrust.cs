using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Security.Cryptography;

// Never use a portable game directory or a low-integrity grant for a normal process.
internal static class UserTrust {
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool GetTokenInformation(IntPtr token,int info,IntPtr data,int length,out int needed);
 [DllImport("shell32.dll")]static extern int SHGetKnownFolderPath(ref Guid id,uint flags,IntPtr token,out IntPtr path);
 static bool Low(){
  using(var identity=WindowsIdentity.GetCurrent()){
   int size;GetTokenInformation(identity.Token,25,IntPtr.Zero,0,out size);
   if(size<=0||size>65536)throw new IOException("无法获取 Windows 进程完整性级别。");
   IntPtr ptr=Marshal.AllocHGlobal(size);
   try{if(!GetTokenInformation(identity.Token,25,ptr,size,out size))throw new IOException("无法读取 Windows 完整性级别。");
    string sid=new SecurityIdentifier(Marshal.ReadIntPtr(ptr)).Value;
    int rid;if(!sid.StartsWith("S-1-16-",StringComparison.Ordinal)||!int.TryParse(sid.Substring(7),out rid))throw new IOException("无法识别完整性级别。");
    return rid<8192;
   }finally{Marshal.FreeHGlobal(ptr);}
  }
 }
 static string Root(){
  string root;
  if(Low()){
   var id=new Guid("A520A1A4-1780-4FF6-BD18-167343C5AF16");IntPtr p;
   int hr=SHGetKnownFolderPath(ref id,0,IntPtr.Zero,out p);
   try{if(hr!=0||p==IntPtr.Zero)throw new IOException("无法定位当前用户的 LocalLow 目录。");root=Marshal.PtrToStringUni(p);}finally{if(p!=IntPtr.Zero)Marshal.FreeCoTaskMem(p);}
  }else root=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
  if(string.IsNullOrEmpty(root)||!Path.IsPathRooted(root))throw new IOException("无法定位当前用户的本地应用目录。");
  return Path.Combine(root,"ShijianClock","Trust");
 }
 internal static string FileFor(string key){using(var hash=SHA256.Create())return Path.Combine(Root(),BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(AppDomain.CurrentDomain.BaseDirectory+"\n"+key))).Replace("-","")+".grant");}
 static string Record(string file){using(var user=WindowsIdentity.GetCurrent())return "Shijian-API2-v2\n"+user.User.Value+"\n"+Path.GetFileNameWithoutExtension(file);}
 static bool Check(string file){
  try{using(var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
    if(input.Length>1024||input.Length==0)return false;
    using(var reader=new StreamReader(input,Encoding.UTF8)){string value=reader.ReadToEnd();return value==Record(file)||(!Low()&&value=="API 2");}
  }}catch(FileNotFoundException){return false;}catch(DirectoryNotFoundException){return false;}
 }
 public static bool Approved(string key){return Check(FileFor(key));}
 public static void Set(string key,bool value){
  string file=FileFor(key);string dir=Path.GetDirectoryName(file);
  try{
   if(!value){try{File.Delete(file);}catch(DirectoryNotFoundException){}if(Check(file))throw new IOException("记录仍然存在。");return;}
   if(Check(file))return;
   Directory.CreateDirectory(dir);string tmp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp");
   try{
    byte[] bytes=Encoding.UTF8.GetBytes(Record(file));using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){output.Write(bytes,0,bytes.Length);output.Flush(true);}
    if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
    if(!Check(file))throw new IOException("授权记录回读校验失败。");
   }finally{try{if(File.Exists(tmp))File.Delete(tmp);}catch(IOException){}catch(UnauthorizedAccessException){}}
  }catch(Exception e){throw new IOException((value?"永久授权未保存，未启动插件。":"已停止插件，但未能撤销记录。")+"目录："+dir+"\n"+e.Message,e);}
 }
}
