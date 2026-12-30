# 柿间玩家开发包 · 1.4.0

### 新的创作示例

- 不写代码：复制 Skin，修改 manifest.json 的 id、name、version 和图片。将清单和声明的 PNG 一起压为 ZIP。示例为青柚团子，点按有独立状态。保留原文件名时双击 BuildScene.cmd 即能打包。
- 代码插件：Scene/Orchard.cs 使用无音乐帧、旋转、颗粒与双伙伴交互，支持只叠加伙伴的 layer 模式。双击 BuildScene.cmd 生成 Orchard.zip 和 Lime.zip。修改素材名时一并修改脚本的打包列表。
- 发布前在此目录执行 `CheckPack.exe Lime.zip Orchard.zip`。工具不会加载作品 DLL，仅核对声明、资源范围、重复 ID 与内容指纹。预检后还要手动测试安装、启用、停用、恢复和删除。API 详见插件开发说明.md。

### 最简音乐呼吸示例

需要 Windows x64、.NET Framework 4.8 和 Windows PowerShell。无需 Unity、游戏源码、账号或联网。

1. 完整解压到可写目录，双击 Build.cmd，生成 Breathing.zip。
2. 在游戏设置中导入 Breathing.zip，确认名称、作者来源和权限后启用，播放一首本地音乐。若同时启用其他形变插件，最后激活的动画生效。
3. 编辑 Breathing.cs 改变效果，修改 manifest.json 的 id 为个人唯一标识，如 author.breathe，修改名称与版本。重新运行 Build.cmd。更新同 ID 的非内置插件前请在游戏内停用并删除旧安装副本，不会删除独立存档。
4. 分享时只发生成的 ZIP。不要附带账号数据、游戏存档、个人音乐或授权文件。此示例不需要默认输出混音数据，不读取网络或任意文件。

此包不是 Steam 上传程序。正式开通创意工坊需要开发者配置 Steam AppID、协议与内容政策、接入 ISteamUGC 上传更新及订阅安装流程，在 Steam 测试分支验证，并在运行第三方代码前进行授权与安全评估。不要自动执行未知来源 DLL。
