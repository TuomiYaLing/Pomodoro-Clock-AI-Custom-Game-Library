using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal sealed class Pet : Form
{
    readonly Config c;
    readonly Action gear, touch, pause, exit;
    readonly Timer tick = new Timer();
    readonly Stopwatch watch = Stopwatch.StartNew();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    Image picture;
    MemoryStream source;
    readonly ToySound sound=new ToySound();
    public bool HasSound {get{return sound.Ready;}}
    Rectangle crop;
    int[] delays;
    int frame, remaining, round = 1;
    long advance;
    readonly Elastic motion=new Elastic();
    readonly DanceMotion dance=new DanceMotion();
    PulseMeter meter;string activeDance;Point parking;long hoverUntil;
    int topPad,scenePad,sceneRevision,artRevision;long touchedAt=-1000;string touchedActor;
    PointF center;float rotation;Bitmap skin;
    void ScenePadding(int amount){
        int delta=amount-scenePad;if(delta==0)return;
        sidePad+=delta;scenePad=amount;SetBounds(Left-delta,Top,Width+2*delta,Height);
    }
    void DancePadding(int pixels){
        int delta=pixels-topPad;if(delta==0)return;
        topPad=pixels;
        SetBounds(Left,Top-delta,Width,Height+delta);
    }
    long frameStart,frameLast,stepLast;int revision;bool hitX,hitY;
    void StopDance(){
        if(meter!=null){meter.Dispose();meter=null;}
        if(activeDance=="party"||dance.Driven)Location=parking;
        dance.Driven=false;
        rotation=0;skin=null;touchedActor=null;ScenePadding(0);
        DancePadding(0);
        activeDance=null;PetExtras.AudioError="";
    }
    void SyncDance(){
        string mode=Visible&&PetExtras.Mode!="off"&&(PetExtras.Mode=="ambient"||Player!=null&&Bar.Playing)?PetExtras.Mode:null;
        if(activeDance==mode&&revision==PetExtras.Revision&&sceneRevision==PetScene.Revision&&artRevision==SceneArt.Revision)return;
        sceneRevision=PetScene.Revision;artRevision=SceneArt.Revision;
        revision=PetExtras.Revision;
        StopDance();motion.Clear();
        if(PetScene.Active||mode!=null&&PetScene.Wide){ScenePadding(Math.Max(0,(int)Math.Ceiling(140*scale)-sidePad));DancePadding((int)Math.Ceiling(88*scale));}
        if(mode!=null){activeDance=mode;if(topPad==0)DancePadding((int)Math.Ceiling(66*scale));parking=Location;dance.Begin(watch.ElapsedMilliseconds,new Point(Left+sidePad,Top));
            dance.Driven=PetExtras.Animator!=null;dance.ZoomX=dance.ZoomY=1;hitX=hitY=false;
            frameStart=frameLast=stepLast=watch.ElapsedMilliseconds;PetExtras.Pose=new Shijian.SDK.MotionOutput();
            if(mode=="normal"||mode=="audio")try{meter=new PulseMeter();}catch(Exception ex){PetExtras.AudioError=ex.Message;}}
        Render();
    }
    void DanceFrame(long now){
        if(dance.Driven){
            var client=PetExtras.Animator;if(client==null||revision!=PetExtras.Revision||activeDance!="ambient"&&(Player==null||!Bar.Playing))return;
            bool blocked=down||menu.Visible||now<hoverUntil;
            try{
                client.PumpFrame(null);
                if(client.FrameReady){
                    var frame=new Shijian.SDK.FrameInput{ElapsedMs=(int)Math.Min(int.MaxValue,now-frameStart),DeltaMs=(int)Math.Min(100,now-frameLast),Playing=Player!=null&&Bar.Playing,Blocked=blocked,HitX=hitX,HitY=hitY,Touched=touchedActor,Actors=PetScene.States(PetExtras.Pose)};
                    if(meter!=null){frame.Level=meter.Level;frame.Bass=meter.Bass;frame.High=meter.High;frame.Beat=meter.BeatSerial;PetExtras.AudioError=meter.Error??"";}
                    client.PumpFrame(frame);frameLast=now;hitX=hitY=false;touchedActor=null;
                }
            }catch(Exception ex){client.FrameFailure=ex;return;}
            var output=PetExtras.Pose;dance.ZoomX=output.ScaleX;dance.ZoomY=output.ScaleY;rotation=output.Angle;
            double dt=Math.Min(.064,(now-stepLast)/1000.0);stepLast=now;
            if(blocked||now-frameLast>250||(output.VelocityX==0&&output.VelocityY==0))return;
            var bounds=Screen.FromRectangle(new Rectangle(parking,Size)).WorkingArea;
            int margin=Math.Min(scenePad,Math.Max(0,(bounds.Width-Width+2*sidePad)/2));
            int left=bounds.Left+margin,right=Math.Max(left,bounds.Right-Width+2*sidePad-margin),bottom=Math.Max(bounds.Top,bounds.Bottom-Height+lowerPad);
            dance.X+=output.VelocityX*dt;dance.Y+=output.VelocityY*dt;
            if(dance.X<left||dance.X>right){hitX=dance.X<left?output.VelocityX<0:output.VelocityX>0;dance.X=Math.Max(left,Math.Min(right,dance.X));if(hitX)output.VelocityX=0;}
            if(dance.Y<bounds.Top||dance.Y>bottom){hitY=dance.Y<bounds.Top?output.VelocityY<0:output.VelocityY>0;dance.Y=Math.Max(bounds.Top,Math.Min(bottom,dance.Y));if(hitY)output.VelocityY=0;}
            Location=new Point((int)Math.Round(dance.X)-sidePad,(int)Math.Round(dance.Y));return;
        }
        if(activeDance=="normal"&&meter!=null){dance.Normal(now,meter.Level,meter.Bass,meter.High,meter.BeatSerial);PetExtras.AudioError=meter.Error??"";}
        if(activeDance!="party")return;
        Rectangle area=Screen.FromRectangle(new Rectangle(parking,Size)).WorkingArea;
        int w=Width-2*sidePad,h=Height-lowerPad;
        dance.Party(now,new Rectangle(area.X,area.Y,Math.Max(0,area.Width-w),Math.Max(0,area.Height-h)),down||menu.Visible||now<hoverUntil);
        if(!down)Location=new Point((int)Math.Round(dance.X)-sidePad,(int)Math.Round(dance.Y));
    }
    int sidePad,lowerPad;
    string phase, speech = "", clock = "";
    bool paused, down, moved;
    Point origin, anchor,localAnchor;
    int target;
    float scale = 1;
    const int W = 244, H = 306;
    public Music Player;
    DesktopPlayback Bar {get{return Player.Desktop;}}
    bool barSized;
    string pluginPlate;
    public void PluginColor(string color){if(pluginPlate==color)return;pluginPlate=color;Render();}
    bool HasBar {get{return Player!=null&&c.showMusic&&Bar.Available;}}
    double seek=-1;string lastPlayer="";
    public void MusicChanged(){if(barSized!=HasBar){seek=-1;lastPlayer="";Apply();}SyncDance();if(!HasBar||!Visible)return;string key=Bar.External+":"+Bar.Title+":"+Bar.Playing+":"+Bar.Position+":"+Bar.Duration+":"+Bar.Error+":"+Bar.CanToggle+":"+Bar.CanSeek+":"+Bar.CanStep(-1)+":"+Bar.CanStep(1);if(key!=lastPlayer){lastPlayer=key;Render();}}
    static readonly Color Pine = Color.FromArgb(26,65,56), Cream = Color.FromArgb(255,251,240), Orange = Color.FromArgb(238,109,61);
    RectangleF mirrorBox = new RectangleF(10,66,29,29), gearBox = new RectangleF(205,66,29,29), pauseBox;
    RectangleF body;

    public Pet(Config c, Action gear, Action touch, Action pause, Action exit)
    {
        this.c = c; this.gear = gear; this.touch = touch; this.pause = pause; this.exit = exit;
        phase = c.working ? "工作" : "学习";
        remaining = (c.working ? c.work : c.study) * 60;
        Text = "桌面伙伴";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.None;
        menu.ShowImageMargin = true;
        menu.BackColor = Cream; menu.ForeColor = Pine;
        tick.Tick += Animate;
        Apply();
    }

    protected override CreateParams CreateParams
    {
        get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80000 | 0x80; return p; }
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!Visible) { tick.Stop();StopDance();motion.Clear();down=false; return; }
        sceneRevision=-1;SyncDance();
    }
    public void Apply()
    {
        StopDance();sceneRevision=-1;
        barSized=HasBar;
        scale = Math.Max(50, Math.Min(200, c.scale)) / 100f;
        int w = (int)Math.Ceiling(W * scale), h = (int)Math.Ceiling((H+(HasBar?82:0)) * scale);
        bool auto = c.x == -9999 || c.y == -9999;
        Rectangle area = (auto ? Screen.PrimaryScreen : Screen.FromRectangle(new Rectangle(c.x,c.y,w,h))).WorkingArea;
        int x = auto ? area.Right - w - 26 : c.x;
        int y = auto ? area.Bottom - h - 20 : c.y;
        sidePad=c.movable?0:(int)Math.Ceiling(64*scale);lowerPad=c.movable?0:(int)Math.Ceiling(62*scale);
        Bounds = new Rectangle(Math.Max(area.Left,Math.Min(area.Right-w,x))-sidePad,Math.Max(area.Top,Math.Min(area.Bottom-h,y)),w+2*sidePad,h+lowerPad);
        TopMost = c.pin;
        Render();
    }

    // Keep the decoder's stream alive without locking the original file.
    public void LoadPicture(string absolutePath)
    {
        Image next = null;
        MemoryStream stream = null;
        Rectangle bounds = Rectangle.Empty;
        int[] timing = null;
        try
        {
            if (!String.IsNullOrEmpty(absolutePath) && File.Exists(absolutePath))
            {
                stream = new MemoryStream(File.ReadAllBytes(absolutePath), false);
                next = Image.FromStream(stream,false,true);
                bounds = new Rectangle(0,0,next.Width,next.Height);
                if (ImageAnimator.CanAnimate(next))
                {
                    timing = new int[next.GetFrameCount(FrameDimension.Time)];
                    byte[] data = new byte[0];
                    try { data = next.GetPropertyItem(0x5100).Value; } catch (ArgumentException) { }
                    for (int i=0;i<timing.Length;i++)
                    {
                        int d = data.Length >= (i+1)*4 ? BitConverter.ToInt32(data,i*4) : 10;
                        timing[i] = d <= 1 ? 100 : Math.Min(6000,d)*10;
                    }
                }
                else if (Image.IsAlphaPixelFormat(next.PixelFormat)) bounds = Trim(next);
            }
        }
        catch (Exception)
        {
            if (next != null) next.Dispose();
            if (stream != null) stream.Dispose();
            next = null; stream = null; timing = null;
        }
        if (picture != null) picture.Dispose();
        if (source != null) source.Dispose();
        picture = next; source = stream; crop = bounds; delays = timing;
        frame = 0; advance = watch.ElapsedMilliseconds + (delays == null ? 0 : delays[0]);
        Render();
    }
    static Rectangle Trim(Image image)
    {
        float f = Math.Min(1f,384f / Math.Max(image.Width,image.Height));
        int w = Math.Max(1,(int)(image.Width*f)), h = Math.Max(1,(int)(image.Height*f));
        int l=w,t=h,r=-1,b=-1;
        using (Bitmap mask = new Bitmap(image,w,h))
        {
            for (int y=0;y<h;y++) for(int x=0;x<w;x++)
                if(mask.GetPixel(x,y).A > 10)
                { l=Math.Min(l,x); t=Math.Min(t,y); r=Math.Max(r,x); b=Math.Max(b,y); }
        }
        if (r<0) return new Rectangle(0,0,image.Width,image.Height);
        return Rectangle.FromLTRB(Math.Max(0,l-1)*image.Width/w,Math.Max(0,t-1)*image.Height/h,
            Math.Min(w,r+2)*image.Width/w,Math.Min(h,b+2)*image.Height/h);
    }
    public void Status(string phase,int remaining,int round,bool paused,string speech)
    {
        speech = speech ?? "";
        if (this.phase==phase && this.remaining==remaining && this.round==round && this.paused==paused && this.speech==speech) return;
        this.phase=phase; this.remaining=Math.Max(0,remaining); this.round=round;
        this.paused=paused; this.speech=speech;
        Render();
    }
    void Animate(object sender,EventArgs e)
    {
        long now = watch.ElapsedMilliseconds;
        bool dirty = motion.Advance(now) || (c.showTime && DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") != clock);
        if(activeDance!=null){DanceFrame(now);dirty=true;}
        if(PetScene.Active){PetScene.Pump(Player!=null&&Bar.Playing,down||menu.Visible||now<hoverUntil);dirty=true;}
        if(SceneArt.Animated||SceneArt.HasSkin&&now-touchedAt<700)dirty=true;
        if (AdvancePicture()||dirty)Render();
    }
    internal bool AdvancePicture(){
        long now=watch.ElapsedMilliseconds;
        if (delays != null && now >= advance)
        {
            frame = (frame+1)%delays.Length;
            picture.SelectActiveFrame(FrameDimension.Time,frame);
            advance = Math.Max(now+15,advance+delays[frame]);
            return true;
        }
        return false;
    }
    static Color ColorOf(string s,Color fallback)
    {
        int v;
        return s != null && s.Length == 7 && s[0]=='#' && Int32.TryParse(s.Substring(1),System.Globalization.NumberStyles.HexNumber,
            System.Globalization.CultureInfo.InvariantCulture,out v) ? Color.FromArgb(255,Color.FromArgb(v)) : fallback;
    }
    static void Pill(Graphics g, RectangleF r, float rad, Color color)
    {
        float d = Math.Min(Math.Min(r.Width,r.Height),2*rad);
        using (GraphicsPath p = new GraphicsPath())
        using (Brush brush = new SolidBrush(color))
        {
            p.AddArc(r.Left,r.Top,d,d,180,90); p.AddArc(r.Right-d,r.Top,d,d,270,90);
            p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90); p.AddArc(r.Left,r.Bottom-d,d,d,90,90);
            p.CloseFigure(); g.FillPath(brush,p);
        }
    }
    void Label(Graphics g,string text,RectangleF r,float size,Color color,bool wrap)
    {
        using (Font font = PetFont.Make(c.fontName,size,true))
        using (Brush brush = new SolidBrush(color))
        using (StringFormat fmt = new StringFormat())
        {
            fmt.Alignment = fmt.LineAlignment = StringAlignment.Center;
            fmt.Trimming = StringTrimming.EllipsisCharacter;
            if (!wrap) fmt.FormatFlags = StringFormatFlags.NoWrap;
            if(!wrap&&text!=null&&text.Length<=19){
                float measured=g.MeasureString(text,font).Width;
                if(measured>r.Width){using(var fit=PetFont.Make(c.fontName,Math.Max(size*.65f,size*r.Width/measured),true))g.DrawString(text,fit,brush,r,fmt);return;}
            }
            g.DrawString(text,font,brush,r,fmt);
        }
    }
    void Badge(Graphics g,RectangleF box,bool settings)
    {
        GraphicsState state = g.Save();
        g.TranslateTransform(box.X+14.5f,box.Y+14.5f);
        Pill(g,new RectangleF(-14,-13,28,28),14,Color.FromArgb(44,Pine));
        Pill(g,new RectangleF(-14,-14,28,28),14,ColorOf(c.bubble,Cream));
        using (Pen p = new Pen(ColorOf(c.bubbleInk,Pine),1.8f))
        {
            p.StartCap = p.EndCap = LineCap.Round;
            if (settings)
            {
                g.DrawEllipse(p,-5.7f,-5.7f,11.4f,11.4f);
                g.DrawEllipse(p,-2,-2,4,4);
                for(int i=0;i<8;i++){ g.DrawLine(p,0,-6,0,-7.6f); g.RotateTransform(45); }
            }
            else
            {
                g.DrawLine(p,0,-7,0,7);
                for(int i=0;i<2;i++)
                {
                    g.DrawPolygon(p,new PointF[]{new PointF(3,-5),new PointF(7,5),new PointF(3,5)});
                    g.ScaleTransform(-1,1);
                }
            }
        }
        g.Restore(state);
    }
    public int ActiveCycles;
    void Draw(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.TranslateTransform(sidePad,topPad);g.ScaleTransform(scale,scale);
        Color ink=ColorOf(c.ink,Pine), plate=ColorOf(pluginPlate??c.plate,Cream), time=ColorOf(c.timeColor,Pine);
        bool resting=phase=="休息", finished=phase=="完成";
        bool timer = resting ? c.showRest : c.showFocus;
        bool status = timer || c.showCycles;
        int top = 300 - (status ? 39 : 0) - (c.showTime ? 29 : 0);
        long sceneTime=watch.ElapsedMilliseconds;
        skin=dance.Driven?SceneArt.Get(PetExtras.Animator,PetExtras.Pose.Sprite,sceneTime):null;
        if(skin==null)skin=SceneArt.Skin(sceneTime,touchedAt);
        body=AvatarBounds(W/2,top-3);center=new PointF(W/2,top-86);
        // Preserve the original rest pose. Only the current beat deforms the image.
        if(activeDance!=null&&!motion.Running)body=dance.Transform(body);
        bool over=motion.Running&&motion.Bounds(body,c,watch.ElapsedMilliseconds).Bottom>top;
        if(!over)DrawAvatar(g,body,motion,watch.ElapsedMilliseconds);
        if(dance.Driven)PetScene.Draw(g,center,PetExtras.Animator,PetExtras.Pose,sceneTime);
        if(PetScene.Active)PetScene.DrawLayers(g,center,sceneTime);
        DrawInfo(g,top,status,timer,resting,finished,ink,plate,time);
        if(over)DrawAvatar(g,body,motion,watch.ElapsedMilliseconds);
    }
    internal RectangleF AvatarBounds(float center,float bottom){
        float ratio=skin!=null?(float)skin.Width/skin.Height:picture==null?1:(float)crop.Width/crop.Height;
        float width=Math.Min(212,166*ratio);return new RectangleF(center-width/2,bottom-width/ratio,width,width/ratio);
    }
    internal void DrawAvatar(Graphics g,RectangleF original,Elastic effect,long now){
        float w=original.Width,h=original.Height;RectangleF rect=effect.Bounds(original,c,now);
        GraphicsState state=g.Save();g.TranslateTransform(rect.X+rect.Width/2,rect.Bottom-rect.Height/2);g.RotateTransform(rotation);g.TranslateTransform(0,rect.Height/2);
        g.ScaleTransform((c.mirror?-1:1)*rect.Width/w,rect.Height/h);
        if(skin!=null)g.DrawImage(skin,-w/2,-h,w,h);
        else if (picture != null)
        {
            using (ImageAttributes attr = new ImageAttributes())
            {
                attr.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(picture,new PointF[]{new PointF(-w/2,-h),new PointF(w/2,-h),new PointF(-w/2,0)},crop,GraphicsUnit.Pixel,attr);
            }
        }
        else
        {
            using (Brush leaf = new SolidBrush(Pine)) using (Brush fruit = new SolidBrush(Orange))
            {
                g.FillEllipse(leaf,-4,-153,45,23); g.FillEllipse(fruit,-75,-134,150,132);
                g.FillEllipse(leaf,-33,-79,9,14); g.FillEllipse(leaf,24,-79,9,14);
                using (Pen smile = new Pen(Pine,3)) g.DrawArc(smile,-10,-68,20,14,10,160);
                g.FillEllipse(Brushes.PeachPuff,-51,-63,17,8); g.FillEllipse(Brushes.PeachPuff,34,-63,17,8);
            }
        }
        g.Restore(state);
    }
    void DrawInfo(Graphics g,int top,bool status,bool timer,bool resting,bool finished,Color ink,Color plate,Color time){
        gearBox.X=c.mirror?205:10; mirrorBox.X=c.mirror?10:205;
        float restTop=activeDance==null?body.Top:AvatarBounds(W/2,top-3).Top;
        gearBox.Y = mirrorBox.Y = Math.Min(restTop+1,top-39);
        if (c.showGear) { if(!c.lockMirror)Badge(g,mirrorBox,false); Badge(g,gearBox,true); }
        if (c.showTalk && !String.IsNullOrWhiteSpace(speech))
        {
            float y = Math.Min(body.Top-60,gearBox.Y-60);
            if(topPad>0)y=Math.Max(y,-topPad/scale);
            Pill(g,new RectangleF(9,y+2,226,48),16,Color.FromArgb(46,Pine));
            Color bg=ColorOf(c.bubble,Cream);
            Pill(g,new RectangleF(9,y,226,48),16,bg);
            using(Brush b=new SolidBrush(bg)) g.FillPolygon(b,new PointF[]{new PointF(112,y+46),new PointF(132,y+46),new PointF(122,y+56)});
            Label(g,speech,new RectangleF(17,y+3,210,42),13,ColorOf(c.bubbleInk,Pine),true);
        }
        pauseBox = RectangleF.Empty;
        if (c.showPlate && (status || c.showTime))
        {
            RectangleF panel = new RectangleF(6,top,232,300-top);
            RectangleF shadow=panel; shadow.Offset(0,2);
            Pill(g,shadow,17,Color.FromArgb(32,Pine));
            Pill(g,panel,17,plate);
        }
        if (c.showTime) Label(g,clock,new RectangleF(0,top,W,status ? 32 : 29),17,time,false);
        if (status)
        {
            float y=261;
            string duration=String.Format("{0:00}:{1:00}",remaining/60,remaining%60);
            if(timer)
            {
                bool control=!finished;
                float left = 122-((control?32:0)+52+(finished?0:74)+(c.showCycles?54:0))/2f;
                if(control)
                {
                    pauseBox=new RectangleF(left,y+5,28,28);
                    Pill(g,pauseBox,14,ColorOf(c.accent,Orange));
                    using(Brush b=new SolidBrush(ColorOf(c.controls,Cream)))
                    {
                        if(paused) g.FillPolygon(b,new PointF[]{new PointF(left+11,y+13),new PointF(left+11,y+25),new PointF(left+21,y+19)});
                        else { g.FillRectangle(b,left+9,y+13,3,12); g.FillRectangle(b,left+16,y+13,3,12); }
                    }
                    left+=32;
                }
                if(resting)ink=ColorOf(c.restInk,ink);
                Label(g,paused && !finished ? "暂停" : phase,new RectangleF(left,y,52,37),14,ink,false);
                left+=52;
                if(!finished) { Label(g,duration,new RectangleF(left,y,74,37),17,ink,false); left+=74; }
                if(c.showCycles) Label(g,round+"/"+(ActiveCycles>0?ActiveCycles:c.cycles),new RectangleF(left,y,54,37),c.cycles>=100?11:13,ColorOf(c.cycleInk,ink),false);
            }
            else Label(g,"循环  "+round+" / "+(ActiveCycles>0?ActiveCycles:c.cycles),new RectangleF(0,y,W,37),14,ColorOf(c.cycleInk,ink),false);
        }
        if(HasBar)DrawPlayer(g);
    }
    void DrawPlayer(Graphics g){
        Color ink=ColorOf(c.musicInk,Pine),button=ColorOf(c.musicButton,Pine),fill=ColorOf(c.musicFill,Orange);
        Pill(g,new RectangleF(6,306,232,77),16,ColorOf(c.musicBase,Cream));
        Label(g,Bar.Error==""?Bar.Title:Bar.Error,new RectangleF(15,308,214,23),13,ink,false);
        double fraction=seek>=0?seek:Bar.Duration==0?0:Math.Min(1,(double)Bar.Position/Bar.Duration);
        float x=20+204*(float)fraction;
        using(var rail=new Pen(ColorOf(c.musicRail,Color.LightGray),4))using(var done=new Pen(fill,4))using(var knob=new SolidBrush(fill)){
            rail.StartCap=rail.EndCap=done.StartCap=done.EndCap=LineCap.Round;
            g.DrawLine(rail,20,339,224,339);g.DrawLine(done,20,339,x,339);if(Bar.CanSeek)g.FillEllipse(knob,x-5,334,10,10);
        }
        Label(g,Music.TimeLabel((int)(fraction*Bar.Duration)),new RectangleF(10,348,55,30),11,ink,false);
        Label(g,Bar.External&&Bar.Duration==0?"--:--":Music.TimeLabel(Bar.Duration),new RectangleF(179,348,55,30),11,ink,false);
        using(var brush=new SolidBrush(button)){
            for(int i=-1;i<=1;i++){
                brush.Color=(i==0?Bar.CanToggle:Bar.CanStep(i))?button:Color.FromArgb(78,button);
                GraphicsState st=g.Save();g.TranslateTransform(122+i*36,363);if(i<0)g.ScaleTransform(-1,1);
                if(i==0&&Bar.Playing){g.FillRectangle(brush,-6,-7,4,14);g.FillRectangle(brush,2,-7,4,14);}
                else{g.FillPolygon(brush,new PointF[]{new PointF(-6,-7),new PointF(-6,7),new PointF(5,0)});if(i!=0)g.FillRectangle(brush,5,-7,2,14);}
                g.Restore(st);
            }
        }
    }
    double SeekAt(int x){return Math.Max(0,Math.Min(1,(x/scale-20)/204.0));}

    // A top-down DIB shared with GDI+ avoids converting premultiplied edges to a color key.
    [StructLayout(LayoutKind.Sequential)]
    struct Header
    {
        public int size,width,height;
        public short planes,bits;
        public int compression,imageSize,xppm,yppm,colors,important;
    }
    [StructLayout(LayoutKind.Sequential,Pack=1)]
    struct Blend { public byte op,flags,alpha,format; }
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,ref Header info,uint usage,out IntPtr pixels,IntPtr section,uint offset);
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dest,ref Point pos,ref Size size,IntPtr src,ref Point start,int key,ref Blend blend,int flags);
    IntPtr surface,bitmap,oldBitmap;
    Bitmap canvas;
    void ReleaseSurface()
    {
        if(canvas!=null) { canvas.Dispose(); canvas=null; }
        if(oldBitmap!=IntPtr.Zero) SelectObject(surface,oldBitmap);
        if(bitmap!=IntPtr.Zero) DeleteObject(bitmap);
        if(surface!=IntPtr.Zero) DeleteDC(surface);
        bitmap=surface=oldBitmap=IntPtr.Zero;
    }
    void Render()
    {
        if(!IsHandleCreated || !Visible || IsDisposed || Disposing || Width<=0 || Height<=0) return;
        Size size=Size;
        if(canvas==null || canvas.Size!=size)
        {
            ReleaseSurface();
            Header info=new Header { size=40,width=size.Width,height=-size.Height,planes=1,bits=32 };
            IntPtr pixels;
            surface=CreateCompatibleDC(IntPtr.Zero);
            bitmap=CreateDIBSection(surface,ref info,0,out pixels,IntPtr.Zero,0);
            if(surface==IntPtr.Zero || bitmap==IntPtr.Zero || pixels==IntPtr.Zero) { ReleaseSurface(); return; }
            oldBitmap=SelectObject(surface,bitmap);
            canvas=new Bitmap(size.Width,size.Height,size.Width*4,PixelFormat.Format32bppPArgb,pixels);
        }
        clock=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        using(Graphics g=Graphics.FromImage(canvas)) { g.Clear(Color.Transparent); Draw(g); }
        Point position=Location, zero=Point.Empty;
        Blend blend=new Blend {alpha=255,format=1};
        UpdateLayeredWindow(Handle,IntPtr.Zero,ref position,ref size,surface,ref zero,0,ref blend,2);
        bool bouncing=motion.Running&&!motion.Holding;
        bool scene=PetScene.Active||SceneArt.Animated||SceneArt.HasSkin&&watch.ElapsedMilliseconds-touchedAt<600;
        tick.Interval=bouncing||activeDance=="party"||dance.Driven ? 16 : activeDance!=null||scene?30:(delays==null ? 200 : Math.Min(40,delays[frame]));
        tick.Enabled=scene||activeDance!=null || bouncing || delays!=null || c.showTime;
    }

    int Hit(Point pt)
    {
        PointF p=new PointF((pt.X-sidePad)/scale,(pt.Y-topPad)/scale);
        if(HasBar&&p.Y>=306){
            if(p.Y>=329&&p.Y<348&&p.X>=11&&p.X<=233)return Bar.CanSeek?8:0;
            if(p.Y>=348&&p.Y<=381&&p.X>=68&&p.X<176){int d=(int)((p.X-68)/36)-1;return (d==0?Bar.CanToggle:Bar.CanStep(d))?6+d:0;}
            return 0;
        }
        if(c.showGear && gearBox.Contains(p)) return 1;
        if(c.showGear && !c.lockMirror && mirrorBox.Contains(p)) return 2;
        if(pauseBox.Contains(p)) return 3;
        var relative=new PointF(p.X-center.X,p.Y-center.Y);
        if(PetScene.HitLayer(relative,false)||dance.Driven&&PetScene.Hit(PetExtras.Pose,relative)!=null)return 9;
        if(rotation!=0){double a=-rotation*Math.PI/180;float x=body.X+body.Width/2,y=body.Y+body.Height/2;float u=p.X-x,v=p.Y-y;p=new PointF(x+(float)(u*Math.Cos(a)-v*Math.Sin(a)),y+(float)(u*Math.Sin(a)+v*Math.Cos(a)));}
        return body.Contains(p) ? 4 : 0;
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if(e.Button!=MouseButtons.Left) return;
        target=Hit(e.Location); down=true; moved=false;
        if(target==9){var pt=new PointF((e.X-sidePad)/scale-center.X,(e.Y-topPad)/scale-center.Y);if(!PetScene.HitLayer(pt,true))touchedActor=PetScene.Hit(PetExtras.Pose,pt);down=false;return;}
        if(target==4&&c.movable)sound.Press(c.volume);
        if(target==8){seek=SeekAt(e.X-sidePad);Render();}
        localAnchor=e.Location;anchor=Cursor.Position; origin=Location; Capture=true;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if(activeDance=="party"||dance.Driven)hoverUntil=watch.ElapsedMilliseconds+750;
        if(!down || !Capture) { Cursor=Hit(e.Location)>0 ? Cursors.Hand : Cursors.Default; return; }
        if(target==8){seek=SeekAt(e.X-sidePad);Render();return;}
        Point p=Cursor.Position;
        int dx=p.X-anchor.X, dy=p.Y-anchor.Y;
        if(!c.movable){dx=e.X-localAnchor.X;dy=e.Y-localAnchor.Y;}
        if(!moved && Math.Abs(dx)<4 && Math.Abs(dy)<4) return;
        moved=true;
        if(target==4&&!c.movable){motion.Pull(dx/scale,dy/scale);Render();return;}
        if(!c.movable || (target!=0 && target!=4)) return;
        Rectangle area=Screen.FromPoint(p).WorkingArea;
        c.x=Math.Max(area.Left,Math.Min(area.Right-Width+2*sidePad,origin.X+dx+sidePad));
        c.y=Math.Max(area.Top,Math.Min(area.Bottom-Height,origin.Y+dy))+topPad;
        Location=new Point(c.x-sidePad,c.y-topPad);
        if(activeDance=="party"||dance.Driven){parking=Location;dance.X=Left+sidePad;dance.Y=Top;}
        Cursor=Cursors.SizeAll;
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if(down&&target==4&&c.movable)sound.Release();
        if(down&&target==4&&motion.Holding){motion.Release(watch.ElapsedMilliseconds);if(e.Button==MouseButtons.Left&&c.stretch>0)sound.Bounce(c.volume);Render();}
        if(down&&target==8){down=false;Capture=false;bool valid=seek>=0;seek=-1;if(valid&&e.Button==MouseButtons.Left)Bar.Seek(SeekAt(e.X-sidePad));Render();return;}
        bool click=down && !moved && target==Hit(e.Location);
        down=false; Capture=false; Cursor=Cursors.Default;
        if(e.Button==MouseButtons.Right) { OpenMenu(e.Location); return; }
        if(e.Button!=MouseButtons.Left || !click) return;
        switch(target)
        {
            case 1: gear(); break;
            case 2: c.mirror=!c.mirror; Render(); break;
            case 3: pause(); break;
            case 4: if(!c.movable){sound.Press(c.volume);sound.Release();}touchedAt=watch.ElapsedMilliseconds;touchedActor="main";PetScene.MainTap();motion.Press(touchedAt); Render(); touch(); break;
            case 5: Bar.Step(-1);Render();break;
            case 6: Bar.Toggle();Render();break;
            case 7: Bar.Step(1);Render();break;
        }
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);
        if(!Capture&&down&&IsHandleCreated&&!IsDisposed&&!Disposing)BeginInvoke((Action)delegate{
            if(!down||Capture||IsDisposed)return;down=false;seek=-1;motion.Release(watch.ElapsedMilliseconds);Render();
        });
    }
    void OpenMenu(Point p)
    {
        while(menu.Items.Count>0) menu.Items[0].Dispose();
        menu.Items.Add("打开设置…",null,delegate { gear(); });
        if(Player!=null&&Bar.Available){menu.Items.Add(Bar.Playing?"暂停音乐":"播放音乐",null,delegate{Bar.Toggle();Render();}).Enabled=Bar.CanToggle;menu.Items.Add("上一首",null,delegate{Bar.Step(-1);Render();}).Enabled=Bar.CanStep(-1);menu.Items.Add("下一首",null,delegate{Bar.Step(1);Render();}).Enabled=Bar.CanStep(1);}
        if(Player!=null&&Bar.Following)menu.Items.Add("切回本地音乐",null,delegate{Bar.UseLocal();MusicChanged();});
        menu.Items.Add(paused?"继续计时":"暂停计时",null,delegate { pause(); }).Enabled=phase!="完成";
        menu.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem zoom=new ToolStripMenuItem("桌宠大小  ·  "+c.scale+"%");
        foreach(int percent in new int[]{50,75,100,125,150,175,200})
        {
            int value=percent;
            ToolStripMenuItem item=new ToolStripMenuItem(value+"%",null,delegate { c.scale=value; Apply(); });
            item.Checked=value==c.scale; zoom.DropDownItems.Add(item);
        }
        menu.Items.Add(zoom);
        menu.Items.Add(new ToolStripMenuItem("水平镜像",null,delegate { if(!c.lockMirror)c.mirror=!c.mirror; Render(); }){Checked=c.mirror,Enabled=!c.lockMirror});
        menu.Items.Add(new ToolStripMenuItem("允许拖动",null,delegate { StopDance();c.x=Left+sidePad;c.y=Top;c.movable=!c.movable;motion.Clear();Apply(); }){Checked=c.movable});
        menu.Items.Add(new ToolStripMenuItem("始终置顶",null,delegate { c.pin=!c.pin; TopMost=c.pin; }){Checked=c.pin});
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出",null,delegate { exit(); });
        menu.Show(this,p);
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;BeginInvoke(exit);}
        base.OnFormClosing(e);
    }
    protected override void Dispose(bool disposing)
    {
        if(disposing)
        {
            tick.Stop(); StopDance();tick.Dispose(); menu.Dispose(); sound.Dispose(); ReleaseSurface();
            if(picture!=null) { picture.Dispose(); picture=null; }
            if(source!=null) { source.Dispose(); source=null; }
        }
        base.Dispose(disposing);
    }
}
