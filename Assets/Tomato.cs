using System;
using System.IO;
using UnityEngine;
public class Tomato:MonoBehaviour {
 Config config; Clock clock; string dir,last; int n; float check;
 bool stale;
 void Awake(){
  Application.runInBackground=true;Application.targetFrameRate=20; QualitySettings.vSyncCount=0;
  var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-desk");
  if(i<0){if(!Application.isEditor) Application.Quit();return;}
  dir=Path.Combine(Directory.GetParent(Application.dataPath).Parent.FullName,"Saves",int.Parse(args[i+1]).ToString());
 }
 void Update(){
  if(dir==null)return;
  if(Time.realtimeSinceStartup>=check){
   check=Time.realtimeSinceStartup+4;
   string live=Path.Combine(dir,"live");
   if(!Directory.Exists(dir)||(stale&&File.Exists(live)&&(DateTime.UtcNow-File.GetLastWriteTimeUtc(live)).TotalSeconds>90)){Application.Quit();return;}
   stale=File.Exists(live)&&(DateTime.UtcNow-File.GetLastWriteTimeUtc(live)).TotalSeconds>90;
   if(stale)check+=15;
  }
  var now=DateTime.Now;
  string cmd=Path.Combine(dir,"in"+n);
  if(File.Exists(cmd)){
   string op=File.ReadAllText(cmd);File.Delete(cmd);n++;
   if(op=="end"){Application.Quit();return;}
   if(op=="pause")clock.Pause(now);
   else if(op=="touch")clock.Touch(now);
   else {
    if(clock!=null&&op[0]=='=') JsonUtility.FromJsonOverwrite(op.Substring(1),config);
    else {
     config=JsonUtility.FromJson<Config>(op.Substring(1));
     clock=new Clock(config,Directory.GetParent(dir).FullName);clock.Start(now,op[0]=='!');
    }
   }
  }
  if(clock==null)return;
  clock.Tick(now);
  string state=JsonUtility.ToJson(new Snapshot{phase=clock.phase,remaining=clock.remaining,round=clock.round,paused=clock.paused,speech=clock.speech,quit=clock.quit});
  if(last!=state){
   string f=Path.Combine(dir,"out");if(File.Exists(f))return;
   File.WriteAllText(f+".tmp",state);File.Move(f+".tmp",f);last=state;
  }
 }
}
