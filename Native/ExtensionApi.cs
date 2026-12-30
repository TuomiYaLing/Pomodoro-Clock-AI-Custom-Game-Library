using System;

// Public surface of Shijian.SDK.dll. Wire DTOs are also compiled into the desktop client.
namespace Shijian.SDK {
 public interface IExtension { Result Handle(Input input); }
  [Serializable] public sealed class Input {
   public FrameInput Frame;
  public string Event,Phase,Action,Text,State;
  public int Round,Remaining; public bool Paused;
  public long UtcMilliseconds;
 }
  [Serializable] public sealed class Result {
   public string Animation;
   public MotionOutput Motion;
  // A null value means no change. Return a complete Page to redraw the extension window.
    public string State,Speech,Plate,Music;
    public string OpenTool; // Named, user-triggered host capability; never a path or URL.
    public string DanceMode, LyricMode;
    public int Squash, Stretch, Speed, LyricOffset;
    public bool RandomStops;
  public int Seconds=4;
  public Page Page;
 }
  [Serializable] public sealed class Page {
   public Field[] Fields;
   public int Primary=-1;
  public string Title,Body,InputHint;
  public int Progress=-1;
  public string[] Buttons;
  public int[] DanceValues;
   public bool RandomStops;
  }
  [Serializable] public sealed class Field {
   public string Id,Label,Kind;
   public int Min,Max,Step,Value;
  }
  [Serializable] public sealed class FrameInput {
   public int ElapsedMs,DeltaMs,Beat;
   public float Bass,High,Level;
    public bool Playing,Blocked,HitX,HitY;
    public string Touched;
    public CompanionState[] Actors;
  }
  [Serializable] public sealed class CompanionState {
    public string Id; public float X,Y,Size; public bool NearMain,TouchingPeer;
  }
  [Serializable] public sealed class Companion {
    public string Id,Sprite; public float X,Y,Size=48,Angle; public bool Mirror;
  }
  [Serializable] public sealed class Particle {
    public float X,Y,Size=6,Angle; public int Opacity=255; public string Color="#FFC85A",Shape="dot",Sprite;
  }
  [Serializable] public sealed class MotionOutput {
    public float ScaleX=1,ScaleY=1,VelocityX,VelocityY;
    public float Angle;
    public Particle[] Particles;
    public Companion[] Companions;
    public string Sprite;
  }
}
