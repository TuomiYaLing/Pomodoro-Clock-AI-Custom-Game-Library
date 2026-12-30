@echo off
setlocal
pushd "%~dp0" || exit /b 1
if not exist out mkdir out
powershell.exe -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop'; $zip='webview.zip'; if(!(Test-Path $zip)){Invoke-WebRequest -UseBasicParsing 'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.2903.40/microsoft.web.webview2.1.0.2903.40.nupkg' -OutFile $zip}; if((Get-FileHash $zip).Hash -ne 'EF128016DD1E51C59178C827ED5B8AA3322C57AFA8675D930F8109505542AD74'){throw 'Unexpected SDK hash'}; Add-Type -AssemblyName System.IO.Compression.FileSystem; $a=[IO.Compression.ZipFile]::OpenRead((Resolve-Path $zip)); try{foreach($name in @('LICENSE.txt','NOTICE.txt','lib/net462/Microsoft.Web.WebView2.Core.dll','lib/net462/Microsoft.Web.WebView2.WinForms.dll','runtimes/win-x64/native/WebView2Loader.dll')){$e=$a.GetEntry($name); [IO.Compression.ZipFileExtensions]::ExtractToFile($e,(Join-Path (Resolve-Path out) $e.Name),$true)}}finally{$a.Dispose()}"
if errorlevel 1 goto fail
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /r:out\Microsoft.Web.WebView2.Core.dll /r:out\Microsoft.Web.WebView2.WinForms.dll /resource:Playback.js,Playback.js /out:out\MusicWeb.exe MusicWeb.cs
if errorlevel 1 goto fail
popd
exit /b 0
:fail
popd
exit /b 1
