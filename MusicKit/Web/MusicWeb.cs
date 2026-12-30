using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

sealed class MusicWeb : Form {
    readonly bool bridge;
    readonly Timer poll=new Timer{Interval=300};
    readonly Queue<string> requests=new Queue<string>();
    bool busy,following;string script;CoreWebView2 engine;int generation;
    void Listen(){
        try{while(!IsDisposed){var line=Console.In.ReadLine();
            if(IsDisposed)return;BeginInvoke(new Action(()=>Receive(line)));if(line==null||line=="close")return;
        }}catch(Exception){if(!IsDisposed&&IsHandleCreated)try{BeginInvoke(new Action(Close));}catch(InvalidOperationException){}}
    }
    void Receive(string line){
        if(line==null||line=="close"){Close();return;}
        if(line=="on"){following=true;return;}
        if(line=="off"){following=false;return;}
        if(following&&requests.Count<12)requests.Enqueue(line);
    }
    void Publish(string json){try{Console.Out.WriteLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(json)));Console.Out.Flush();}catch(IOException){Close();}}
    async void Sync(){
        if(busy||engine==null||(!following&&requests.Count==0)||IsDisposed)return;
        busy=true;int nav=generation;
        try{
            Uri uri;if(!Uri.TryCreate(engine.Source,UriKind.Absolute,out uri)||uri.Scheme!="https"||uri.IdnHost!=home.IdnHost||!uri.IsDefaultPort||uri.UserInfo.Length!=0)return;
            string command=requests.Count==0?"status":requests.Dequeue();int ms=0;
            if(command.StartsWith("seek ",StringComparison.Ordinal)&&int.TryParse(command.Substring(5),out ms)&&ms>=0)command="seek";
            if(!Array.Exists(new[]{"status","prev","next","toggle","pause","seek"},s=>s==command))return;
            string value=await engine.ExecuteScriptAsync(script+"('"+command+"',"+ms+")");
            if(nav==generation&&following&&!IsDisposed)Publish(value!=null&&value.Length<=3500?value:"null");
        }catch(Exception){if(!IsDisposed&&following)Publish("null");}finally{busy=false;}
    }
    readonly Uri home;
    readonly Label status = new Label { AutoSize=true, Anchor=AnchorStyles.Left, ForeColor=Color.DarkSlateGray };
    readonly Button reload = new Button { Text="返回首页", AutoSize=true, Enabled=false };
    readonly Panel content = new Panel { Dock=DockStyle.Fill };
    [STAThread] static int Main(string[] args) {
        if(args.Length!=1&&(args.Length!=2||args[1]!="--desktop")) return 2;
        string name, url;
        switch(args[0]) {
#if OFFLINE_CHECK
            case "offline": name="离线测试";url="https://player.invalid/";break;
#endif
            case "netease": name="网易云音乐"; url="https://music.163.com/"; break;
            case "qq": name="QQ 音乐"; url="https://y.qq.com/"; break;
            case "kugou": name="酷狗音乐"; url="https://www.kugou.com/"; break;
            default: return 2;
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MusicWeb(name,new Uri(url),args.Length==2));
        return 0;
    }
    MusicWeb(string name, Uri site,bool link) {
        bridge=link;
        home=site; Text="柿间 · "+name+" · 官方网页";
        StartPosition=FormStartPosition.CenterScreen; Size=new Size(1200,820); MinimumSize=new Size(780,510);
        Font=SystemFonts.MessageBoxFont; BackColor=Color.FloralWhite;
        var toolbar=new FlowLayoutPanel {Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(6)};
        var browser=new Button {Text="用默认浏览器打开官网",AutoSize=true};
        browser.Click+=delegate {
            if(MessageBox.Show(this,"将打开 "+home.Host+"，使用默认浏览器自己的登录状态和隐私设置。继续吗？","外部打开",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
            try{Process.Start(new ProcessStartInfo(home.AbsoluteUri){UseShellExecute=true});}
            catch{status.Text="无法打开浏览器，请手动访问 "+home.Host;}
        };
        toolbar.Controls.AddRange(new Control[]{reload,browser,status});
        var privacy=new Label {Dock=DockStyle.Bottom,AutoSize=true,Padding=new Padding(10),Text="私密浏览 · 登录由网站处理，柿间不读取账号。关闭同平台所有窗口结束私密会话。登录或播放受限时可用默认浏览器。"};
        Controls.Add(content);Controls.Add(toolbar);Controls.Add(privacy);
        status.Text="正在准备私密窗口…";
        Shown+=async delegate {try{if(bridge){System.Threading.ThreadPool.QueueUserWorkItem(delegate{Listen();});using(var r=new StreamReader(typeof(MusicWeb).Assembly.GetManifestResourceStream("Playback.js")))script=r.ReadToEnd().Trim();poll.Tick+=delegate{Sync();};poll.Start();}await StartWeb();}catch{if(!IsDisposed)Failure("无法初始化，请检查 WebView2 运行时或使用默认浏览器。");}};
        FormClosed+=delegate{poll.Dispose();};
    }
    void Failure(string reason){reload.Enabled=false;content.Visible=false;status.Text=reason;}
    async System.Threading.Tasks.Task StartWeb() {
        var view=new WebView2 {Dock=DockStyle.Fill,AllowExternalDrop=false,CreationProperties=new CoreWebView2CreationProperties {
            UserDataFolder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Shijian","MusicWeb",home.Host),
            IsInPrivateModeEnabled=true,ProfileName="ShijianMusic" }};
        content.Controls.Add(view);
        await view.EnsureCoreWebView2Async();
        if(IsDisposed||Disposing)return;
        var core=view.CoreWebView2;
#if OFFLINE_CHECK
        if(home.Host=="player.invalid"){
            core.SetVirtualHostNameToFolderMapping(home.Host,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Fixture"),CoreWebView2HostResourceAccessKind.DenyCors);
            core.IsMuted=true;
        }
#endif
        if(bridge)engine=core;
        if(!core.Profile.IsInPrivateModeEnabled){Failure("无法启用私密浏览，请使用默认浏览器。");return;}
        var options=core.Settings;
        options.IsPasswordAutosaveEnabled=false;options.IsGeneralAutofillEnabled=false;
        options.AreHostObjectsAllowed=false;options.IsWebMessageEnabled=false;options.AreDevToolsEnabled=false;
        options.AreDefaultContextMenusEnabled=false;options.AreBrowserAcceleratorKeysEnabled=false;
        core.NavigationStarting+=(sender,e)=>{
            generation++;requests.Clear();if(bridge&&following)Publish("null");
            Uri target;
            e.Cancel=!Uri.TryCreate(e.Uri,UriKind.Absolute,out target)||target.Scheme!=Uri.UriSchemeHttps||!target.IsDefaultPort||target.UserInfo.Length!=0||target.IdnHost!=home.IdnHost;
            status.Text=e.Cancel?"仅允许官网同域导航，跨站登录请使用默认浏览器。":"正在打开 "+home.Host;
        };
        core.NewWindowRequested+=(s,e)=>{
            e.Handled=true;Uri target;
            if(e.IsUserInitiated&&Uri.TryCreate(e.Uri,UriKind.Absolute,out target)&&target.Scheme=="https"&&target.IsDefaultPort&&target.IdnHost==home.IdnHost&&target.UserInfo.Length==0){
                BeginInvoke(new Action(()=>{if(!IsDisposed)try{core.Navigate(target.AbsoluteUri);}catch{status.Text="请重开窗口。";}}));
            }else status.Text="已阻止弹窗。如需登录弹窗，请使用默认浏览器。";
        };
        core.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
        core.DownloadStarting+=(s,e)=>{e.Cancel=true;e.Handled=true;};
        core.LaunchingExternalUriScheme+=(s,e)=>e.Cancel=true;
        core.NavigationCompleted+=(s,e)=>{
            if(e.IsSuccess&&e.HttpStatusCode<400)status.Text="私密浏览 · https://"+home.Host;
            else if(e.WebErrorStatus!=CoreWebView2WebErrorStatus.OperationCanceled)status.Text="网页未能加载，请重试或用默认浏览器打开。";
        };
        core.ProcessFailed+=(s,e)=>Failure("网页进程异常，请重开窗口或使用默认浏览器。");
        reload.Click+=delegate {try{core.Navigate(home.AbsoluteUri);}catch{Failure("网页进程不可用，请重开窗口。");}};
        reload.Enabled=true;
#if OFFLINE_CHECK
        if(home.Host=="player.invalid"){core.Navigate(home.AbsoluteUri+"index.html");return;}
#endif
        core.Navigate(home.AbsoluteUri);
    }
}
