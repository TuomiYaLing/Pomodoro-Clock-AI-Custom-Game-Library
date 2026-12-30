using System;
[Serializable] public sealed class Config {
 public const int DefaultStretch=24,DefaultSqueeze=17;
 public int stretch=DefaultStretch,squeeze=DefaultSqueeze;
 public string fontName="Microsoft YaHei UI";
 public string barInk="#23463C";
 public bool lockMirror;
 public string[] enabledPlugins=new string[0];
 public bool showMusic=true;
 public string[] songs=new string[0];public int songIndex,musicVolume=45;
 public string musicBase="#FFF8E9",musicInk="#23463C",musicButton="#23463C",musicFill="#EE6D3D",musicRail="#DCDCCD";
 public string accent="#EE6D3D", bubble="#FFFBF0", bubbleInk="#1A4138", restInk="#1A4138", cycleInk="#21473D", controls="#FFFBF0";
 public string file="",user="",pet="",bars="#F5E9D9",middle="#FFFAF2",ink="#23463C",plate="#FFF8E9",timeColor="#21473D";
 public int x=-9999,y=-9999,study=25,work=45,rest=5,cycles=4,scale=100,volume=48,opacity=100,closeMode=0;
 public bool working, pin=true,movable=true,mirror,showPlate=true,showTime=true,showGear=true,showFocus=true,showRest=true,showCycles=true,showTalk=true;
}
[Serializable] public class Snapshot {
 public string phase="",speech=""; public int remaining,round; public bool paused,quit;
}
