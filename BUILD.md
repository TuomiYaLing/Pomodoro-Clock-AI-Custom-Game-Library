# 柿间 1.4.0

正式构建新增 Host/CheckPack.cs，编译 CreatorKit 的本地预检工具与场景示例，输出至 Release/创作示例。Tests/SceneCheck.cs 用 /main:SceneCheck、Assets/Config.cs 和 Native/*.cs 编译，引用 System.Web.Extensions 与 System.IO.Compression，测试 EXE 旁需有配套 SDK。从根目录运行，使用 CreatorKit 中两个新 ZIP。Tests/DrawLime.cs 可重新绘制示例透明 PNG。旧版发布包和个人数据禁止直接复制到新压缩包。

Host/Build.cmd 编译新版接口及律动 DLL 并内嵌六个 ZIP。保留源码包的 Release 下示例及音乐资源。CreatorKit/Build.cmd 可离线生成独立玩家包。Tests/BuiltinCheck.cs 在项目根运行，检查内置防删、同 ID 以及 CreatorKit/Breathing.zip 的导入、卸载。Tests/ManualSoundCheck.cs 以 /define:SOUND_CHECK 及内嵌按下、松开资源编译，测试程序旁放 SDK 文件夹；该标记只用于拦截测试声音，不得加入发行构建。

Host\Build.cmd 同时构建 MusicKit/Dance 和 MusicKit/Lyrics 两个 API 2 插件，产物在 Release/音乐插件。SDK、主程序、插件宿主请配套升级。Tests/ExtrasCheck.cs 验证音频频段、运动边界、插件配置和歌词气泡，按测试源码注释在隔离目录运行。

在线联动版：`MusicKit/Web/build.cmd` 将 `Playback.js` 编入 MusicWeb。`Native/OnlineBridge.cs` 仅与所启动的内置窗口通信。`MusicKit/C/Online.cs` 配合 `manifest.json` 编译为 Online.dll 后与清单一起压成 `Release/音乐插件/OnlineMusic.zip`。编译时用 `/target:library /r:Release\SDK\Shijian.SDK.dll /codepage:65001`。`OFFLINE_CHECK` 只用于临时测试版 MusicWeb，正式构建不定义它；对应 `Tests/OnlineBarCheck.cs`、`Tests/OnlineFixture.html`。不把测试页面、个人账户数据或歌曲放入游戏包。

**目录分工**：`Release` 是可重新生成的构建暂存区，不是日常运行目录。将正式成品放在项目以外的普通用户可写目录，始终从该处启动。不要通过目录联接把 Release 指向正式目录。构建、测试、备份和发布规则见 `目录管理.md`。

**普通版正式构建**：先构建 Unity，再运行 `Host\Build.cmd`。该脚本统一启用 MUSIC_BUILD，编译系统媒体控制台、WebView2 工具、SDK、宿主和前端，最后加载真实 Release 程序集测试该发行目录下「音乐插件」中的两个 ZIP，测试只安装到隔离目录，不启用。Windows 10 1809+ / 11 x64，.NET Framework 4.8。音乐网页需 Edge WebView2 Runtime；构建使用本地 MusicKit/Web/webview.zip 或由脚本下载并校验固定哈希的 WebView2 SDK。发行保留整个 Release/SDK、示例插件、音乐插件和说明。下方其他测试编译命令只生成独立测试，不可用作发行构建。

音乐版：Native/Music.cs 使用 Windows winmm 播放本地 MP3/WAV。发行包只创建空 Music 文件夹，并排除用户音乐与存档。音乐回归测试使用 Sounds 下两段已授权的非音乐音效。使用下方脚本中的 `$csc`、`$audio`，在工程根目录执行：
```powershell
& $csc @audio /nologo /codepage:65001 /main:MusicCheck /r:System.IO.Compression.dll /r:System.Web.Extensions.dll /out:Tests\MusicCheck.exe Assets\Config.cs Native\*.cs Tests\MusicCheck.cs
.\Tests\MusicCheck.exe
```

Unity 6000.6.8f1，Windows x64 Mono。Unity 播放器运行 Assets/Tomato.cs 和 Clock.cs，负责真实时钟、阶段、事件和记录。Windows Forms 负责图片解码、原生透明层、窗口、托盘及持久化。双方以进程号隔离的本地文件收发消息。编辑器 Play 不能直接展示桌宠，需构建两个部分。

用 Unity Hub 添加当前目录并选 Windows 平台，运行菜单「柿间 / 构建 Windows x64」。退出已运行的柿间后，在工程根目录的 PowerShell 中编译桌面层：

```powershell
$csc='C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$audio=@('/resource:Sounds\press.wav,press.wav','/resource:Sounds\release.wav,release.wav')
& .\Host\Build.cmd
if ($LASTEXITCODE) { throw '构建或导入验证失败' }
```

将干净的发行包完整解压到独立目录运行，首次自动建立 Imports、Plugins、Music 和 Saves。发行时保留整个 Engine、SDK、使用说明、音效来源、示例伙伴、示例插件、音乐插件和插件开发说明。不要打包使用过的存档、个人插件或用户图片。ToySound 使用内嵌的单声道 44.1 kHz / 16 位标准 PCM WAV（44 字节头）。Sounds/ 中含 CC0 原始预览及裁切后的两段音效，来源见 Release/音效来源.txt。无需安装任何挂件。

Native/PluginRuntime.cs 实现 API 1，Native/PluginManager.cs 提供管理界面。示例插件源清单见 PluginExamples/manifest.json，将其单独打包为 Release/示例插件/小叶子.zip。开发协议见 Release/插件开发说明.md。测试：
```powershell
& $csc @audio /nologo /codepage:65001 /main:PluginCheck /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /out:Tests\PluginCheck.exe Assets\Config.cs Native\*.cs Tests\PluginCheck.cs
.\Tests\PluginCheck.exe
```

可选离屏预览及自动化检查（在工程根目录，使用上面的 $csc）：

```powershell
& $csc @audio /nologo /codepage:65001 /main:Preview /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /out:Tests\Preview.exe Assets\Config.cs Native\*.cs Tests\Preview.cs
.\Tests\Preview.exe
& $csc @audio /nologo /codepage:65001 /main:Check /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /out:Tests\Check.exe Assets\Config.cs Assets\Clock.cs Native\*.cs Tests\Check.cs
.\Tests\Check.exe
& $csc /nologo /platform:x64 /codepage:65001 /out:Tests\TrayCheck.exe Native\DesktopTray.cs Tests\TrayCheck.cs
.\Tests\TrayCheck.exe
```

托盘测试需要正常登录的 Explorer 桌面。低完整性目录中的可执行文件可能无法注册通知图标。应测试用户正常解压到普通可写目录的副本；不要修改系统安全策略。

正式发布前，使用自己的受信任代码签名服务或 Windows SDK SignTool，签署最终启动程序与自建 Unity 播放器，使用 SHA-256 和证书服务商提供的 RFC 3161 时间戳，在打包前以 `signtool verify /pa /v` 分别核验。不要重签第三方文件，也不要把私钥放进项目。当前便携版未签名；签名不保证 SmartScreen 对新文件立即建立信誉。
