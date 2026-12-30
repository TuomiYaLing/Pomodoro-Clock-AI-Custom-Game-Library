using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

sealed class FeelPreview:Control {
 readonly Config c;readonly Elastic motion=new Elastic();readonly Stopwatch watch=Stopwatch.StartNew();
 readonly ToySound sounds=new ToySound();
 readonly Timer timer=new Timer{Interval=16};Pet avatar;string loaded;Point start;bool down,moved;
 const float Zoom=.84f;
 RectangleF Area {get{return avatar.AvatarBounds(Width/2/Zoom,Height/2/Zoom+83);}}
 public FeelPreview(Config config){c=config;DoubleBuffered=true;BackColor=Color.FromArgb(229,240,229);Cursor=Cursors.Hand;
  timer.Tick+=delegate{if(avatar==null)return;bool active=motion.Advance(watch.ElapsedMilliseconds);if(avatar.AdvancePicture()||active)Invalidate();timer.Interval=motion.Running?16:40;};
 }
 public void Reload(){
  if(Visible&&Parent!=null){if(avatar==null)avatar=new Pet(c,delegate{},delegate{},delegate{},delegate{});
   string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Imports",Path.GetFileName(c.file??""));
   if(path!=loaded){avatar.LoadPicture(path);loaded=path;}
  }Invalidate();
 }
 protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(Visible){Reload();timer.Start();}else{timer.Stop();motion.Clear();down=false;if(avatar!=null){avatar.Dispose();avatar=null;loaded=null;}}}
 public void TryEffect(bool pull){motion.Clear();if(pull){motion.Pull(140,-90);motion.Release(watch.ElapsedMilliseconds+270);}else motion.Press(watch.ElapsedMilliseconds);timer.Interval=16;Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left||avatar==null)return;start=e.Location;down=true;moved=false;Capture=true;motion.Clear();}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(!down)return;float x=e.X-start.X,y=e.Y-start.Y;if(!moved&&Math.Abs(x)<4&&Math.Abs(y)<4)return;moved=true;motion.Pull(x/Zoom,y/Zoom);Invalidate();}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(!down)return;down=false;Capture=false;if(moved){motion.Release(watch.ElapsedMilliseconds);if(c.stretch>0)sounds.Bounce(c.volume);}else{motion.Press(watch.ElapsedMilliseconds);sounds.Press(c.volume);sounds.Release();}timer.Interval=16;Invalidate();}
 protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture&&down&&motion.Holding){motion.Release(watch.ElapsedMilliseconds);down=false;Invalidate();}}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);if(avatar==null)return;
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.ScaleTransform(Zoom,Zoom);
  RectangleF original=Area;var now=watch.ElapsedMilliseconds;
  using(var pen=new Pen(Color.FromArgb(88,40,93,73),1.2f)){pen.DashStyle=DashStyle.Dash;g.DrawRectangle(pen,original.X,original.Y,original.Width,original.Height);}
  avatar.DrawAvatar(g,original,motion,now);
 }
 protected override void Dispose(bool disposing){if(disposing){timer.Dispose();sounds.Dispose();if(avatar!=null)avatar.Dispose();}base.Dispose(disposing);}
}
