using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal class Settings : Form
{
    static readonly Color Forest = Color.FromArgb(25, 68, 57), Leaf = Color.FromArgb(42, 100, 79),
        Muted = Color.FromArgb(91, 112, 102), Cream = Color.FromArgb(250, 247, 239),
        Mint = Color.FromArgb(231, 242, 232), Orange = Color.FromArgb(240, 104, 55),
        Edge = Color.FromArgb(222, 229, 220), Card = Color.FromArgb(255, 254, 250),
        Hole = Color.FromArgb(1, 2, 4);
    static Font Face(float size, bool bold)
    {
        return new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
    }
    static readonly Font Body = Face(14, false), Small = Face(13, false), Strong = Face(15, true),
        Brand = Face(23, true), Numeral = Face(17, true);
    readonly Config c;
    readonly Action pick, close;
    readonly Action<bool> apply;
    Action refresh = delegate { };
    bool reading, closing;
    readonly ToolTip tips = new ToolTip();
    readonly Panel top = new Panel(), bottom = new Panel(), scroll = new Panel(), sheet = new Panel();
    readonly Panel[] pages = new Panel[7];
    readonly Chip[] tabs = new Chip[7];
    public Action ReloadRequested;
    public Action<PluginRuntime.Item,bool> PluginToggled;
    public Action<PluginRuntime.Item> DeletePlugin;
    readonly Panel pluginRows=new Panel();
    readonly Label pluginSummary=new Label();
    Action updateRows=delegate{};
    public Action ResetRequested, ImportRequested, ManageRequested;
    public string PluginStatus="已启用 0 个  ·  规则 / 功能扩展";
    public Action<PluginRuntime.Item> OpenExtension;
    public Action<PluginRuntime.Item,Panel> EmbedExtension;
    readonly Panel embeddedPage=new Panel();PluginRuntime.Item activeExtension;
    void TogglePage(PluginRuntime.Item item){
        while(embeddedPage.Controls.Count>0)embeddedPage.Controls[0].Dispose();
        activeExtension=item==activeExtension?null:item;
        if(activeExtension!=null&&EmbedExtension!=null)EmbedExtension(activeExtension,embeddedPage);
        embeddedPage.Visible=activeExtension!=null;
        pages[5].Height=activeExtension==null?pluginRows.Bottom:embeddedPage.Bottom;
        if(chosen==5){sheet.Height=pages[5].Bottom;ArrangeSheet();if(activeExtension!=null)scroll.ScrollControlIntoView(embeddedPage);}
    }
    public bool SoundReady;
    public Music Player;public Action MusicRequested;
    Label trackTitle;Chip toggleMusic;
    public void RefreshPlayer(){if(Player==null)return;
        trackTitle.Text=Player.Count==0?"MP3 / WAV  ·  支持多选":((c.songIndex+1)+"/"+Player.Count+"  "+(Player.Error==""?Player.Title:Player.Error));
        if(Player.Desktop.External)trackTitle.Text=Player.Desktop.SourceName+" · "+Player.Desktop.Title;
        toggleMusic.Text=Player.Desktop.Playing?"暂停":"播放";toggleMusic.Enabled=Player.Desktop.CanToggle;
    }
    readonly Backplate backdrop = new Backplate();
    Chip maximize;
    const int WidthInside = 640, Head = 66, Foot = 74;

    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wp, IntPtr lp);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);

    // Only the backing surface fades. Text and controls never inherit a low window opacity.
    sealed class Backplate : Form
    {
        public Backplate()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams p = base.CreateParams; p.ExStyle |= 0x08000080; return p; }
        }
    }
    void SyncBack()
    {
        if (backdrop.IsDisposed || IsDisposed || Disposing) return;
        if (!Visible || WindowState == FormWindowState.Minimized || c.opacity <= 0 || c.opacity >= 100)
        {
            backdrop.Hide();
            return;
        }
        Rectangle r = RectangleToScreen(scroll.Bounds);
        backdrop.BackColor = Parse(c.middle, Cream);
        backdrop.Opacity = c.opacity / 100.0;
        if (backdrop.Bounds != r) backdrop.Bounds = r;
        if (!backdrop.Visible) backdrop.Show();
        SetWindowPos(backdrop.Handle, Handle, 0, 0, 0, 0, 0x13);
    }
    void UpdateSurface()
    {
        Color fill = c.opacity >= 100 ? Parse(c.middle, Cream) : Hole;
        scroll.BackColor = sheet.BackColor = fill;
        foreach (Panel page in pages) page.BackColor = fill;
        SyncBack();
    }
    static Color Parse(string hex, Color fallback)
    {
        try { return String.IsNullOrEmpty(hex) ? fallback : ColorTranslator.FromHtml(hex); }
        catch (Exception) { return fallback; }
    }
    static GraphicsPath Round(Rectangle r, int radius)
    {
        GraphicsPath p = new GraphicsPath();
        int d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        p.AddArc(r.Left, r.Top, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
    static void ClipCorners(Control ctrl, int radius)
    {
        Region old = ctrl.Region;
        if (radius <= 0) ctrl.Region = null;
        else using (GraphicsPath path = Round(ctrl.ClientRectangle, radius))
            ctrl.Region = new Region(path);
        if (old != null) old.Dispose();
    }
    static void Tomato(Graphics g, int x, int y)
    {
        GraphicsState s = g.Save();
        g.TranslateTransform(x, y);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (Brush b = new SolidBrush(Orange))
        {
            g.FillEllipse(b, 1, 9, 29, 29);
            g.FillEllipse(b, 12, 9, 27, 29);
        }
        using (Brush b = new SolidBrush(Leaf))
            g.FillPolygon(b, new Point[] { new Point(19, 9), new Point(22, 1), new Point(25, 2), new Point(22, 9), new Point(34, 8), new Point(25, 13), new Point(29, 18), new Point(20, 15), new Point(12, 18), new Point(15, 13), new Point(7, 8) });
        using (Pen p = new Pen(Color.FromArgb(255, 221, 175), 3))
        { p.StartCap = p.EndCap = LineCap.Round; g.DrawArc(p, 7, 16, 14, 14, 181, 50); }
        g.Restore(s);
    }
    sealed class Chip : Button
    {
        public Color Fill, Hover;
        public int Radius = 10;
        public bool Swatch;
        bool over, down;
        public Chip() { FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; DoubleBuffered = true; Cursor = Cursors.Hand; }
        protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { over = down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent.BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(1, 1, Width - 2, Height - 2);
            using (GraphicsPath p = Round(r, Radius))
            using (Brush b = new SolidBrush(down ? ControlPaint.Dark(Fill, .08f) : over ? Hover : Fill))
            {
                g.FillPath(b, p);
                if (Swatch) using (Pen pen = new Pen(Edge)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(r, -5, -5), ForeColor, Fill);
        }
    }
    sealed class Toggle : CheckBox
    {
        public Toggle() { DoubleBuffered = true; Cursor = Cursors.Hand; AutoSize = false; }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent.BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(Width - 44, (Height - 23) / 2, 42, 23);
            using (GraphicsPath p = Round(r, 12))
            using (Brush b = new SolidBrush(Checked ? Leaf : Color.FromArgb(184, 195, 188))) g.FillPath(b, p);
            g.FillEllipse(Brushes.White, r.Left + (Checked ? 22 : 3), r.Top + 3, 17, 17);
            TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width - 48, Height), Forest, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, ClientRectangle);
        }
    }
    static T Put<T>(Control parent, T item, int x, int y, int w, int h) where T : Control
    {
        item.SetBounds(x, y, w, h);
        parent.Controls.Add(item);
        return item;
    }
    static Label Caption(Control parent, string text, int x, int y, int w, int h, Font font, Color color)
    {
        return Put(parent, new Label { Text = text, AutoEllipsis = true, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft, Font = font, ForeColor = color }, x, y, w, h);
    }
    static Chip ButtonAt(Control parent, string text, int x, int y, int w, int h, Color fill, Color hover, Color ink, Action action)
    {
        Chip b = Put(parent, new Chip { Text = text, Font = Body, Fill = fill, Hover = hover, ForeColor = ink }, x, y, w, h);
        b.Click += delegate { action(); };
        return b;
    }
    static Panel Box(Control parent, int y, int h, string title)
    {
        Panel p = Put(parent, new Panel { BackColor = Card }, 0, y, WidthInside, h);
        ClipCorners(p, 15);
        if (title != null)
        {
            Put(p, new Panel { BackColor = Orange }, 22, 20, 4, 16);
            Caption(p, title, 34, 11, 350, 34, Strong, Forest);
        }
        return p;
    }
    void Switch(Control p, string label, int x, int y, Func<bool> get, Action<bool> set)
    {
        Toggle t = Put(p, new Toggle { Text = label, Font = Body }, x, y, 276, 36);
        t.CheckedChanged += delegate { if (!reading) set(t.Checked); };
        refresh += delegate { t.Checked = get(); };
    }
    void Input(Control p, string title, int x, int y, Func<string> get, Action<string> set)
    {
        Caption(p, title, x, y, 88, 36, Body, Muted);
        Panel field = Put(p, new Panel { BackColor = Mint }, x + 84, y, 192, 36);
        ClipCorners(field, 8);
        TextBox box = Put(field, new TextBox { BorderStyle = BorderStyle.None, BackColor = Mint, ForeColor = Forest, Font = Body, MaxLength = 32, AccessibleName = title }, 9, 8, 174, 24);
        box.TextChanged += delegate { if (!reading) set(box.Text); };
        refresh += delegate { box.Text = get() ?? ""; };
    }
    void Number(Control p, string title, int x, int y, Func<int> get, Action<int> set)
    {
        Caption(p, title, x, y, 135, 32, Body, Muted);
        NumericUpDown n = Put(p, new NumericUpDown { Font = Numeral, ForeColor = Forest, BackColor = Card, Minimum = 1, Maximum = 999, TextAlign = HorizontalAlignment.Center, BorderStyle = BorderStyle.FixedSingle, AccessibleName = title }, x + 159, y + 1, 116, 32);
        n.ValueChanged += delegate { if (!reading) set((int)n.Value); };
        refresh += delegate { n.Value = Math.Max(1, Math.Min(999, get())); };
    }
    void Slider(Control p, string title, int y, int min, int max, Func<int> get, Action<int> set)
    {
        Caption(p, title, 22, y, 146, 34, Body, Forest);
        TrackBar track = Put(p, new TrackBar { Minimum = min, Maximum = max, TickStyle = TickStyle.None, AutoSize = false, BackColor = Card, AccessibleName = title, Cursor = Cursors.Hand }, 169, y + 4, 378, 30);
        Label amount = Caption(p, "", 548, y, 68, 34, Strong, Leaf);
        amount.TextAlign = ContentAlignment.MiddleRight;
        track.ValueChanged += delegate { amount.Text = track.Value + "%"; if (!reading) set(track.Value); };
        refresh += delegate { track.Value = Math.Max(min, Math.Min(max, get())); amount.Text = track.Value + "%"; };
    }
    void BuildClock()
    {
        Panel page = pages[0];
        Panel a = Box(page, 0, 129, "专注模式");
        Chip study = ButtonAt(a, "学习", 22, 57, 134, 46, Mint, Edge, Forest, delegate { c.working = false; RefreshData(); });
        Chip work = ButtonAt(a, "工作", 162, 57, 134, 46, Mint, Edge, Forest, delegate { c.working = true; RefreshData(); });
        Label summary = Caption(a, "", 342, 49, 280, 64, Body, Muted);
        refresh += delegate {
            SelectChip(study, !c.working); SelectChip(work, c.working);
            summary.Text = (c.working ? "工作  " + c.work : "学习  " + c.study) + " 分钟   /   休息  " + c.rest + " 分钟\r\n共 " + c.cycles + " 轮专注";
        };
        Panel b = Box(page, 12 + a.Height, 162, "时长与循环");
        Number(b, "学习（分钟）", 22, 55, () => c.study, v => { c.study = v; RefreshData(); });
        Number(b, "工作（分钟）", 342, 55, () => c.work, v => { c.work = v; RefreshData(); });
        Number(b, "休息（分钟）", 22, 105, () => c.rest, v => { c.rest = v; RefreshData(); });
        Number(b, "循环次数", 342, 105, () => c.cycles, v => { c.cycles = v; RefreshData(); });
        Panel d = Box(page, b.Bottom + 12, 110, null);
        Slider(d, "点击与回弹音量", 16, 0, 100, () => c.volume, v => c.volume = v);
        Slider(d,"音乐音量",59,0,100,()=>c.musicVolume,v=>{if(Player!=null)Player.Volume(v);else c.musicVolume=v;});
        page.Height = d.Bottom;
    }
    void BuildPet()
    {
        Panel page = pages[1];
        Panel a = Box(page, 0, 112, "称呼");
        Input(a, "我的名字", 22, 53, () => c.user, v => c.user = v);
        Input(a, "伙伴名字", 342, 53, () => c.pet, v => c.pet = v);
        Panel b = Box(page, a.Bottom + 12, 236, "桌面伙伴");
        Switch(b, "始终置顶", 22, 48, () => c.pin, v => c.pin = v);
        Switch(b, "允许拖动", 342, 48, () => c.movable, v => c.movable = v);
        Switch(b, "水平镜像", 22, 94, () => c.mirror, v => c.mirror = v);
        Control mirror=b.Controls[b.Controls.Count-1];
        refresh+=delegate{mirror.Enabled=!c.lockMirror; mirror.Text=c.lockMirror?"水平镜像（已锁定）":"水平镜像";mirror.Invalidate();};
        Switch(b, "显示对话", 342, 94, () => c.showTalk, v => c.showTalk = v);
        Slider(b, "伙伴大小", 147, 50, 200, () => c.scale, v => c.scale = v);
        Label sound=Caption(b,"",22,191,595,30,Small,Muted);
        refresh+=delegate {sound.Text=SoundReady?"轻点与拉伸回弹：橡皮鸭 C    ·    在「字体弹性」中试手感":"点击音效   ·   未能加载内置音效";};
        page.Height = b.Bottom;
    }
    FeelPreview feel;
    void BuildFeel(){
        Panel page=pages[6];Panel box=Box(page,0,96,"桌宠字体");
        var fonts=Put(box,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Font=Body,DropDownHeight=260,IntegralHeight=false,AccessibleName="桌宠字体"},22,49,236,30);
        fonts.BeginUpdate();fonts.Items.Add(PetFont.Default);
        using(var catalog=new System.Drawing.Text.InstalledFontCollection())foreach(var family in catalog.Families)using(family){try{if(!family.Name.StartsWith("@")&&family.Name!=PetFont.Default&&family.IsStyleAvailable(FontStyle.Regular))fonts.Items.Add(family.Name);}catch(ArgumentException){}}
        fonts.EndUpdate();
        var sample=Caption(box,"学习  25:00     休息  05:00",279,43,242,38,Strong,Forest);
        ButtonAt(box,"默认字体",526,43,94,37,Mint,Edge,Forest,delegate{c.fontName=PetFont.Default;RefreshData();});
        fonts.SelectedIndexChanged+=delegate{if(!reading&&fonts.SelectedItem!=null){c.fontName=(string)fonts.SelectedItem;RefreshData();}};
        Panel card=Box(page,108,322,"弹性手感");
        feel=Put(card,new FeelPreview(c),18,50,316,254);ClipCorners(feel,12);
        Caption(card,"点击试挤压，按住向任意方向拖动试拉伸。",174,10,448,33,Small,Muted);
        Action<string,int,Func<int>,Action<int>,bool> range=(name,y,get,set,pull)=>{
            Caption(card,name,352,y,159,27,Strong,Forest);var value=Caption(card,"",550,y,65,27,Strong,Leaf);value.TextAlign=ContentAlignment.MiddleRight;
            var slider=Put(card,new TrackBar{Minimum=0,Maximum=40,AutoSize=false,TickStyle=TickStyle.None,BackColor=Card,Cursor=Cursors.Hand,AccessibleName=name},345,y+30,278,33);
            slider.ValueChanged+=delegate{value.Text=slider.Value+"%";if(!reading){set(slider.Value);feel.TryEffect(pull);}};
            refresh+=delegate{slider.Value=Math.Max(0,Math.Min(40,get()));value.Text=slider.Value+"%";};
        };
        range("拉伸上限",50,()=>c.stretch,v=>c.stretch=v,true);range("挤压上限",116,()=>c.squeeze,v=>c.squeeze=v,false);
        Caption(card,"推荐：拉伸 24%  ·  挤压 17%",350,182,270,24,Small,Muted);
        ButtonAt(card,"恢复推荐",350,211,118,36,Mint,Edge,Forest,delegate{c.stretch=Config.DefaultStretch;c.squeeze=Config.DefaultSqueeze;RefreshData();feel.TryEffect(true);});
        var fix=ButtonAt(card,"",477,211,139,36,Forest,Leaf,Card,delegate{c.movable=!c.movable;RefreshData();});
        var hint=Caption(card,"",350,251,272,54,Small,Muted);
        refresh+=delegate{
            int idx=fonts.Items.IndexOf(c.fontName??"");fonts.SelectedIndex=Math.Max(0,idx);
            var old=sample.Font;sample.Font=PetFont.Make(c.fontName,17,true);if(old!=Strong)old.Dispose();
            fix.Text=c.movable?"固定伙伴":"解除固定";
            hint.Text=c.movable?"当前允许移动。固定伙伴后，拖动只拉伸图片，不移动桌宠。":"伙伴已固定。虚线表示原始大小，松开自动回弹。设为 0% 可关闭效果。";
            feel.Reload();
        };
        page.Height=card.Bottom;
    }
    void BuildDisplay()
    {
        Panel page = pages[2];
        Panel a = Box(page, 0, 234, "桌面显示");
        Switch(a, "显示底牌", 22, 49, () => c.showPlate, v => c.showPlate = v);
        Switch(a, "显示当前时间", 342, 49, () => c.showTime, v => c.showTime = v);
        Switch(a, "显示设置按钮", 22, 94, () => c.showGear, v => c.showGear = v);
        Switch(a, "显示专注倒计时", 342, 94, () => c.showFocus, v => c.showFocus = v);
        Switch(a, "显示休息倒计时", 22, 139, () => c.showRest, v => c.showRest = v);
        Switch(a, "显示循环次数", 342, 139, () => c.showCycles, v => c.showCycles = v);
        Switch(a,"限制镜面切换",22,184,()=>c.lockMirror,v=>{c.lockMirror=v;RefreshData();});
        Switch(a,"显示音乐调节",342,184,()=>c.showMusic,v=>c.showMusic=v);
        Panel b = Box(page, a.Bottom + 12, 116, "关闭窗口时");
        Label state = Caption(b, "", 22, 50, 343, 42, Body, Muted);
        Chip reset = ButtonAt(b, "取消记住关闭选择", 394, 49, 224, 42, Mint, Edge, Forest, delegate { c.closeMode = 0; RefreshData(); });
        refresh += delegate {
            state.Text = c.closeMode == 1 ? "已记住：最小化到托盘" : c.closeMode == 2 ? "已记住：退出应用" : "每次关闭时询问";
            reset.Visible = c.closeMode != 0;
        };
        page.Height = b.Bottom;
    }
    void Shade(Control panel, int index, string title, Func<string> get, Action<string> set)
    {
        int x = 20 + 101 * index;
        Caption(panel, title, x, 47, 97, 28, Small, Muted);
        Chip b = ButtonAt(panel, "", x, 79, 95, 45, Card, Edge, Forest, delegate {
            using (ColorDialog palette = new ColorDialog { FullOpen = true, Color = Parse(get(), Forest) })
                if (palette.ShowDialog(this) == DialogResult.OK)
                {
                    Color col = palette.Color;
                    set(String.Format("#{0:X2}{1:X2}{2:X2}", col.R, col.G, col.B));
                    RefreshData();
                }
        });
        b.Swatch = true; b.AccessibleName = title; b.Font = Small;
        refresh += delegate {
            b.Text = get(); b.Fill = Parse(get(), Forest); b.Hover = ControlPaint.Light(b.Fill, .12f);
            b.ForeColor = Contrast(b.Fill); b.Invalidate();
        };
    }
    static Color Contrast(Color bg)
    {
        return bg.R * 299 + bg.G * 587 + bg.B * 114 > 148000 ? Color.FromArgb(13, 35, 29) : Color.White;
    }
    void BuildColor()
    {
        Panel page = pages[3];
        Panel a = Box(page, 0, 112, "主题色板");
        string[][] palettes = {
            new string[] { "柿子青", "#194439", "#FAF7EF", "#194439", "#FFFBEB", "#B94722" },
            new string[] { "暮山蓝", "#304A64", "#EDF2F5", "#304A64", "#E3EFF9", "#244463" },
            new string[] { "杏花茶", "#80452F", "#FCF2E6", "#80452F", "#FFE5CC", "#733923" },
            new string[] { "静夜灰", "#282D31", "#474E50", "#F8F6ED", "#232A2E", "#FFE0A4" }
        };
        for (int i = 0; i < palettes.Length; i++)
        {
            string[] row = palettes[i];
            Color color = Parse(row[1], Forest);
            ButtonAt(a, row[0], 22 + i * 151, 51, 142, 41, color, ControlPaint.Light(color, .16f), Color.White, delegate {
                c.bars = row[1]; c.barInk = "#FFF9EF"; c.middle = row[2]; c.ink = row[3]; c.plate = row[4]; c.timeColor = row[5];
                c.accent=row[5];c.controls=Contrast(Parse(c.accent,Forest))==Color.White?"#FFFFFF":"#0D231D";
                c.restInk=c.cycleInk=c.bubbleInk=c.ink;c.bubble=c.plate;
                c.musicBase=c.plate;c.musicInk=c.musicButton=c.ink;c.musicFill=c.accent;c.musicRail=row[0]=="静夜灰"?"#596161":"#BBC9C8";
                RefreshData();
            });
        }
        Panel b = Box(page, a.Bottom + 12, 146, "自定义颜色  ·  点击色块修改");
        Shade(b, 0, "顶栏与底栏", () => c.bars, v => c.bars = v);
        Shade(b, 1, "中间背景", () => c.middle, v => c.middle = v);
        Shade(b, 2, "计时文字", () => c.ink, v => c.ink = v);
        Shade(b, 3, "桌面底牌", () => c.plate, v => c.plate = v);
        Shade(b, 4, "时间文字", () => c.timeColor, v => c.timeColor = v);
        Shade(b, 5, "栏文字/符号", () => c.barInk, v => c.barInk = v);
        Panel d = Box(page, b.Bottom + 12, 84, null);
        Slider(d, "设置背景不透明度", 9, 0, 100, () => c.opacity, v => { c.opacity = v; UpdateSurface(); });
        Caption(d, "0% 全透明，100% 不透明。操作区始终保持清晰。", 22, 44, 588, 28, Small, Muted);
        page.Height = d.Bottom;
    }
    void BuildDesktop(){
        Panel page=pages[4];
        Panel a=Box(page,0,146,"桌面显示   /   时间与状态");
        Shade(a,0,"底牌",()=>c.plate,v=>c.plate=v);Shade(a,1,"日期时间",()=>c.timeColor,v=>c.timeColor=v);
        Shade(a,2,"专注",()=>c.ink,v=>c.ink=v);Shade(a,3,"休息",()=>c.restInk,v=>c.restInk=v);Shade(a,4,"循环次数",()=>c.cycleInk,v=>c.cycleInk=v);
        Panel b=Box(page,a.Bottom+12,146,"桌面显示   /   按钮与对话");
        Shade(b,0,"暂停按钮",()=>c.accent,v=>c.accent=v);Shade(b,1,"播放符号",()=>c.controls,v=>c.controls=v);
        Shade(b,2,"气泡/齿轮底",()=>c.bubble,v=>c.bubble=v);Shade(b,3,"台词/图标",()=>c.bubbleInk,v=>c.bubbleInk=v);
        Panel sample=Box(page,b.Bottom+12,64,null);
        var date=Caption(sample,"2026-12-28   12:30:00",22,9,212,46,Numeral,Forest);
        var focus=Caption(sample,"学习  24:59",245,9,125,46,Strong,Forest);
        var rest=Caption(sample,"休息  05:00",378,9,125,46,Strong,Forest);
        var cycle=Caption(sample,"1 / 4 轮",522,9,100,46,Strong,Forest);
        refresh+=delegate{sample.BackColor=Parse(c.plate,Cream);date.ForeColor=Parse(c.timeColor,Forest);focus.ForeColor=Parse(c.ink,Forest);rest.ForeColor=Parse(c.restInk,Forest);cycle.ForeColor=Parse(c.cycleInk,Forest);};
        Panel musicBox=Box(page,sample.Bottom+12,146,"桌面显示   /   音乐调节");
        Shade(musicBox,0,"音乐底色",()=>c.musicBase,v=>c.musicBase=v);Shade(musicBox,1,"曲名与时间",()=>c.musicInk,v=>c.musicInk=v);
        Shade(musicBox,2,"控制按钮",()=>c.musicButton,v=>c.musicButton=v);Shade(musicBox,3,"进度与滑块",()=>c.musicFill,v=>c.musicFill=v);Shade(musicBox,4,"轨道底色",()=>c.musicRail,v=>c.musicRail=v);
        page.Height=musicBox.Bottom;
    }
    void SelectChip(Chip b, bool selected)
    {
        Color color=Parse(c.bars,Forest);if(color.GetBrightness()>.75f)color=Parse(c.barInk,Forest);
        b.Fill = selected ? color : Card; b.Hover = selected ? ControlPaint.Light(color,.1f) : Mint;
        b.ForeColor = selected ? Contrast(color) : Muted; b.Font = selected ? Strong : Body; b.Invalidate();
    }
    void BuildPlugins(){
        var page=pages[5];var header=Box(page,0,76,null);
        Caption(header,"已安装插件",22,7,260,29,Strong,Forest);
        pluginSummary.Font=Small;pluginSummary.ForeColor=Muted;pluginSummary.AutoEllipsis=true;
        Put(header,pluginSummary,24,40,340,27);
        ButtonAt(header,"重新加载",370,16,112,43,Mint,Edge,Forest,delegate{if(ReloadRequested!=null)ReloadRequested();});
        ButtonAt(header,"详细管理",494,16,124,43,Mint,Edge,Forest,delegate{if(ManageRequested!=null)ManageRequested();});
        Put(page,pluginRows,0,86,WidthInside,120);pluginRows.BackColor=Card;
        Put(page,embeddedPage,0,220,WidthInside,415);embeddedPage.BackColor=Cream;embeddedPage.Visible=false;
        page.Height=pluginRows.Bottom;
        BindPlugins(new PluginRuntime.Item[0]);
    }
    public void BindPlugins(System.Collections.Generic.IList<PluginRuntime.Item> items){
        TogglePage(null);
        pluginRows.SuspendLayout();updateRows=delegate{};
        while(pluginRows.Controls.Count>0)pluginRows.Controls[0].Dispose();
        int y=0;
        if(items.Count==0){
            Caption(pluginRows,"还没有可用的插件",23,18,580,29,Strong,Forest);
            Caption(pluginRows,"点击上方「导入插件 ZIP」，试试「示例插件」里的窗台花园或小叶子。",23,51,598,39,Small,Muted);y=108;
        }
        foreach(var entry in items){
            var item=entry;var title=Caption(pluginRows,item.Builtin?item.Spec.name:item.Title,22,y+7,204,27,Strong,Forest);tips.SetToolTip(title,item.Title);
            var panel=ButtonAt(pluginRows,"面板",232,y+5,56,30,Mint,Edge,Forest,delegate{TogglePage(item);UpdatePluginState();});
            var launch=ButtonAt(pluginRows,"打开",294,y+5,56,30,Mint,Edge,Forest,delegate{if(OpenExtension!=null)OpenExtension(item);});
            var info=Caption(pluginRows,"",22,y+36,458,25,Small,Muted);
            var check=Put(pluginRows,new Toggle{Font=Body,AccessibleName="启用 "+item.Title,Enabled=item.Spec!=null},493,y+16,123,36);
            bool syncing=false;
            updateRows+=delegate{
                syncing=true;check.Checked=item.Enabled;syncing=false;
                launch.Visible=item.Code&&item.Spec.Allows("window");launch.Enabled=item.Client!=null;
                panel.Visible=item.Code&&item.Spec.Allows("window");panel.Enabled=item.Client!=null;panel.Text=item==activeExtension?"收起":"面板";
                check.Text=item.Spec==null?"不可用":item.Enabled?"已启用":"已停用";
                info.ForeColor=item.Error==""?Muted:Color.Firebrick;
                info.Text=item.Error!=""?item.Error:(item.Code?(item.Enabled?"API 2 · 已永久授权":"功能扩展 · API 2"):item.Spec.Art?"外观素材 · 无代码":item.Spec.rules.Length+" 条规则 · API 1")+"  ·  "+item.Last;
                title.ForeColor=item.Enabled?Forest:Muted;
            };
            check.CheckedChanged+=delegate{if(!syncing&&PluginToggled!=null){PluginToggled(item,check.Checked);UpdatePluginState();}};
            var detail=ButtonAt(pluginRows,"详情",356,y+5,56,30,Mint,Edge,Forest,delegate{MessageBox.Show(this,item.Details(),item.Title,MessageBoxButtons.OK,MessageBoxIcon.Information);});detail.Font=Small;
            var delete=ButtonAt(pluginRows,"删除",418,y+5,58,30,Color.FromArgb(255,235,229),Color.FromArgb(255,214,201),Color.Firebrick,delegate{if(DeletePlugin!=null)DeletePlugin(item);});
            delete.Font=Small;delete.AccessibleName="删除插件："+item.Title;tips.SetToolTip(delete,"删除已安装的 "+item.File+"，保留存档");
            if(item.Builtin){delete.Enabled=false;delete.Text="内置";delete.AccessibleName="内置插件";tips.SetToolTip(delete,"随游戏保留，可随时停用");}
            Put(pluginRows,new Panel{BackColor=Edge},22,y+68,596,1);y+=70;
        }
        pluginRows.Height=y;embeddedPage.Top=pluginRows.Bottom+10;pages[5].Height=pluginRows.Bottom;pluginRows.ResumeLayout();
        if(chosen==5){sheet.Height=pages[5].Bottom;ArrangeSheet();}UpdatePluginState();
    }
    public void UpdatePluginState(){if(activeExtension!=null&&activeExtension.Client==null)TogglePage(null);pluginSummary.Text=PluginStatus;updateRows();}
    public void ShowPlugins(){Choose(5);UpdatePluginState();}
    public void FirstPage(){Choose(0);RefreshData();}
    void Choose(int index)
    {
        chosen=index;
        if(index==5)UpdatePluginState();
        scroll.AutoScrollPosition = Point.Empty;
        for (int i = 0; i < pages.Length; i++)
        { pages[i].Visible = i == index; SelectChip(tabs[i], i == index); }
        sheet.Height = pages[index].Bottom;
        ArrangeSheet();
    }
    int chosen;
    void ArrangeSheet()
    {
        scroll.AutoScrollMinSize = new Size(WidthInside + 24, sheet.Height + 32);
        Point offset = scroll.AutoScrollPosition;
        sheet.Location = new Point(Math.Max(12, (scroll.ClientSize.Width - WidthInside) / 2) + offset.X, 16 + offset.Y);
    }
    void ImportRow()
    {
        Panel p = Box(sheet, 0, 73, null);
        Caption(p, "伙伴图片", 22, 6, 164, 32, Strong, Forest);
        Label filename = Caption(p, "", 22, 35, 422, 26, Small, Muted);
        ButtonAt(p, "＋  导入单张图片", 459, 15, 159, 43, Mint, Edge, Forest, delegate { pick(); RefreshData(); });
        refresh += delegate {
            filename.Text = String.IsNullOrWhiteSpace(c.file) ? "尚未导入图片" : System.IO.Path.GetFileName(c.file);
            tips.SetToolTip(filename, filename.Text);
        };
        Panel songs=Box(sheet,81,67,null);
        Caption(songs,"导入音乐",22,4,160,29,Strong,Forest);
        trackTitle=Caption(songs,"MP3 / WAV  ·  支持多选",22,31,278,26,Small,Muted);
        toggleMusic=ButtonAt(songs,"播放",304,12,67,43,Mint,Edge,Forest,delegate{if(Player!=null){Player.Desktop.Toggle();RefreshPlayer();}});
        var list=ButtonAt(songs,"歌单",378,12,73,43,Mint,Edge,Forest,delegate{});
        list.Click+=delegate{if(Player==null||Player.Count==0){if(MusicRequested!=null)MusicRequested();return;}
            var popup=new ContextMenuStrip();popup.Closed+=delegate{BeginInvoke((Action)popup.Dispose);};
            for(int i=0;i<Player.Count;i++){int k=i;var item=new ToolStripMenuItem(System.IO.Path.GetFileNameWithoutExtension(c.songs[i]).Replace("&","&&"),null,delegate{Player.Select(k,true);RefreshPlayer();});item.Checked=i==c.songIndex;popup.Items.Add(item);}popup.Show(list,0,list.Height);};
        ButtonAt(songs,"＋  导入音乐",459,12,159,43,Mint,Edge,Forest,delegate{if(MusicRequested!=null)MusicRequested();});
        refresh+=RefreshPlayer;
        Panel plugin=Box(sheet,156,67,null);
        Caption(plugin,"导入插件",22,4,160,29,Strong,Forest);
        Label status=Caption(plugin,"",22,31,326,26,Small,Muted);
        ButtonAt(plugin,"插件列表",354,12,97,43,Mint,Edge,Forest,ShowPlugins);
        ButtonAt(plugin,"＋  导入插件 ZIP",459,12,159,43,Mint,Edge,Forest,delegate{if(ImportRequested!=null)ImportRequested();});
        refresh+=delegate{status.Text=PluginStatus;tips.SetToolTip(status,PluginStatus);};
        Panel menu = Box(sheet, 233, 50, null);
        string[] names = { "专注计时", "伙伴设置", "显示与关闭", "配色与透明度", "桌面配色", "插件管理", "字体弹性" };
        int tabLeft=5;
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            int width=i==3?112:i==2?98:84;
            tabs[i] = ButtonAt(menu, names[i], tabLeft, 5, width-2, 40, Card, Mint, Forest, delegate { Choose(index); });tabLeft+=width;
            pages[i] = Put(sheet, new Panel(), 0, 293, WidthInside, 400);
        }
    }
    void MaximizeOrRestore()
    {
        if (WindowState == FormWindowState.Maximized) WindowState = FormWindowState.Normal;
        else { MaximizedBounds = Screen.FromControl(this).WorkingArea; WindowState = FormWindowState.Maximized; }
    }
    void BuildBars()
    {
        top.BackColor = bottom.BackColor = Forest;
        Label title = Caption(top, "专注设置", 24, 0, 218, Head, Brand, Card);
        MouseEventHandler drag = delegate(object sender, MouseEventArgs e) {
            if (e.Button != MouseButtons.Left) return;
            if (e.Clicks > 1) MaximizeOrRestore();
            else if (WindowState == FormWindowState.Normal) { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); }
        };
        top.MouseDown += drag; title.MouseDown += drag;
        Chip minimize = ButtonAt(top, "─", 0, 14, 41, 38, Forest, Leaf, Card, delegate { WindowState = FormWindowState.Minimized; });
        maximize = ButtonAt(top, "□", 0, 14, 41, 38, Forest, Leaf, Card, MaximizeOrRestore);
        Chip exit = ButtonAt(top, "×", 0, 14, 41, 38, Forest, Orange, Card, Close);
        minimize.Font = maximize.Font = exit.Font = Numeral;
        tips.SetToolTip(minimize, "最小化"); tips.SetToolTip(maximize, "最大化 / 还原"); tips.SetToolTip(exit, "关闭");
        Chip clear=ButtonAt(bottom,"重置存档",16,16,104,42,Card,Edge,Forest,delegate{if(ResetRequested!=null)ResetRequested();});
        Label hint = Caption(bottom, "", 134, 0, 201, Foot, Small, Card);
        Chip back = ButtonAt(bottom, "保持进度返回", 0, 14, 162, 46, Card, Mint, Forest, delegate { ValidateChildren(); apply(false); });
        Chip start = ButtonAt(bottom, "开始专注", 0, 14, 152, 46, Orange, Color.FromArgb(255, 124, 69), Color.White, delegate { ValidateChildren(); apply(true); });
        back.Font = start.Font = Strong;
        tips.SetToolTip(back, "保存设置并保留当前计时进度"); tips.SetToolTip(start, "保存设置并从第一轮开始");
        Action align = delegate {
            exit.Left = top.Width - 56; maximize.Left = exit.Left - 44; minimize.Left = maximize.Left - 44;
            start.Left = bottom.Width - 22 - start.Width; back.Left = start.Left - 12 - back.Width;
            hint.Visible = back.Left >= 335;
        };
        top.SizeChanged += delegate { align(); }; bottom.SizeChanged += delegate { align(); }; align();
        refresh += delegate {
            Color bars = Parse(c.bars, Forest), ink = Parse(c.barInk, Contrast(bars));
            top.BackColor = bottom.BackColor = bars;
            title.ForeColor = hint.ForeColor = ink;
            clear.Fill=bars;clear.ForeColor=ink;clear.Hover=ControlPaint.Light(bars,.18f);clear.Invalidate();
            back.Fill=Parse(c.plate,Card);back.ForeColor=Contrast(back.Fill);back.Hover=ControlPaint.Dark(back.Fill,.05f);back.Invalidate();
            start.Fill=Parse(c.accent,Orange);start.ForeColor=Contrast(start.Fill);start.Hover=ControlPaint.Light(start.Fill,.15f);start.Invalidate();
            foreach (Chip b in new Chip[] { minimize, maximize, exit })
            {
                b.ForeColor = ink; b.Fill = bars;
                b.Hover = b == exit ? Orange : bars.GetBrightness() < .5f ? ControlPaint.Light(bars, .14f) : ControlPaint.Dark(bars, .08f);
                b.Invalidate();
            }
            hint.Text = (c.working ? "工作  " + c.work : "学习  " + c.study) + " 分钟   ·   " + c.cycles + " 轮";
            start.Text = c.working ? "开始工作" : "开始学习";
        };
    }
    public Settings(Config c, Action pick, Action<bool> apply, Action close)
    {
        this.c = c; this.pick = pick; this.apply = apply; this.close = close;
        SuspendLayout();
        Text = "柿间 · 专注设置"; Font = Body; AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None; DoubleBuffered = true;
        BackColor = Cream; TransparencyKey = Hole;
        StartPosition = FormStartPosition.Manual;
        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Size = new Size(Math.Min(740, area.Width), Math.Min(900, area.Height));
        Location = new Point(area.Left + (area.Width - Width) / 2, area.Top + (area.Height - Height) / 2);
        top.Dock = DockStyle.Top; top.Height = Head; bottom.Dock = DockStyle.Bottom; bottom.Height = Foot;
        scroll.AutoScroll = true; scroll.Dock = DockStyle.Fill;
        Controls.Add(scroll); Controls.Add(bottom); Controls.Add(top);
        sheet.Width = WidthInside; scroll.Controls.Add(sheet);
        BuildBars(); ImportRow(); BuildClock(); BuildPet(); BuildDisplay(); BuildColor(); BuildDesktop();BuildPlugins();BuildFeel();
        Choose(0); RefreshData();
        scroll.SizeChanged += delegate { ArrangeSheet(); SyncBack(); };
        Resize += delegate {
            if (WindowState != FormWindowState.Minimized)
            {
                bool full = WindowState == FormWindowState.Maximized;
                ClipCorners(this, full ? 0 : 20); maximize.Text = full ? "❐" : "□";
            }
            SyncBack();
        };
        LocationChanged += delegate { SyncBack(); }; VisibleChanged += delegate { SyncBack(); };
        Activated += delegate { SyncBack(); };
        FormClosing += delegate(object sender, FormClosingEventArgs e) {
            if (e.CloseReason != CloseReason.UserClosing) return;
            e.Cancel = true; if (closing) return;
            closing = true;
            BeginInvoke((Action)delegate { try { ValidateChildren(); close(); } finally { closing = false; } });
        };
        ClipCorners(this, 20); ResumeLayout(true); ArrangeSheet();
    }
    public void RefreshData()
    {
        if (reading || IsDisposed) return;
        reading = true;
        try { refresh(); UpdateSurface();for(int i=0;i<tabs.Length;i++)SelectChip(tabs[i],chosen==i); }
        finally { reading = false; }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) { backdrop.Dispose(); tips.Dispose(); }
        base.Dispose(disposing);
    }
}
