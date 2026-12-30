@echo off
chcp 65001 >nul
setlocal
pushd "%~dp0.." || exit /b 1
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "m=%WINDIR%\System32\WinMetadata"
set "refs=/r:%m%\Windows.Media.winmd /r:%m%\Windows.Foundation.winmd /r:%m%\Windows.Storage.winmd /r:%WINDIR%\Microsoft.NET\assembly\GAC_MSIL\System.Runtime\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Runtime.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll"
if not exist Release\SDK\Web mkdir Release\SDK\Web
call MusicKit\Web\build.cmd || goto fail
for %%F in (MusicWeb.exe Microsoft.Web.WebView2.Core.dll Microsoft.Web.WebView2.WinForms.dll WebView2Loader.dll LICENSE.txt NOTICE.txt) do copy /y "MusicKit\Web\out\%%F" "Release\SDK\Web\%%F" >nul || goto fail
"%CSC%" /nologo /codepage:65001 /target:library /optimize+ /out:Release\SDK\Shijian.SDK.dll Native\ExtensionApi.cs || goto fail
if not exist Release\音乐插件 mkdir Release\音乐插件
call :plugin Dance Rhythm || goto fail
call :plugin Lyrics LyricBubble || goto fail
"%CSC%" /nologo /codepage:65001 /platform:x64 /optimize+ /r:System.Web.Extensions.dll /r:Release\SDK\Shijian.SDK.dll /out:Release\SDK\Shijian.Host.exe Host\ExtensionHost.cs || goto fail
set "built=/resource:Release\示例插件\小叶子.zip,Builtin.小叶子.zip /resource:Release\示例插件\窗台花园.zip,Builtin.窗台花园.zip /resource:Release\音乐插件\Rhythm.zip,Builtin.Rhythm.zip /resource:Release\音乐插件\LyricBubble.zip,Builtin.LyricBubble.zip /resource:Release\音乐插件\SystemMusic.zip,Builtin.SystemMusic.zip /resource:Release\音乐插件\OnlineMusic.zip,Builtin.OnlineMusic.zip"
"%CSC%" /nologo /utf8output /define:MUSIC_BUILD /target:winexe /platform:x64 /optimize+ /codepage:65001 /win32icon:Native\Clock.ico %refs% %built% /resource:Sounds\press.wav,press.wav /resource:Sounds\release.wav,release.wav /out:Release\柿间.exe Assets\Config.cs Native\*.cs MusicKit\Media\*.cs || goto fail
if exist CreatorKit\BuildScene.cmd (
 copy /y Release\SDK\Shijian.SDK.dll CreatorKit\Shijian.SDK.dll >nul || goto fail
 "%CSC%" /nologo /utf8output /define:MUSIC_BUILD /main:CheckPack /platform:x64 /optimize+ /codepage:65001 %refs% %built% /out:CreatorKit\CheckPack.exe Assets\Config.cs Native\*.cs MusicKit\Media\*.cs Host\CheckPack.cs || goto fail
 call CreatorKit\BuildScene.cmd || goto fail
 CreatorKit\CheckPack.exe CreatorKit\Lime.zip CreatorKit\Orchard.zip || goto fail
 if not exist Release\创作示例 mkdir Release\创作示例
 copy /y CreatorKit\Lime.zip Release\创作示例\Lime.zip >nul || goto fail
 copy /y CreatorKit\Orchard.zip Release\创作示例\Orchard.zip >nul || goto fail
)
"%CSC%" /nologo /codepage:65001 /platform:x64 /out:Tests\ReleaseImport.exe Tests\ReleaseImport.cs || goto fail
Tests\ReleaseImport.exe Release || goto fail
popd
exit /b 0
:fail
popd
exit /b 1
:plugin
"%CSC%" /nologo /codepage:65001 /target:library /optimize+ /r:Release\SDK\Shijian.SDK.dll /out:MusicKit\%1\%2.dll MusicKit\%1\%2.cs || exit /b 1
powershell.exe -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop'; Compress-Archive -LiteralPath 'MusicKit\%1\manifest.json','MusicKit\%1\%2.dll' -DestinationPath 'Release\音乐插件\%2.zip' -Force" || exit /b 1
exit /b 0
