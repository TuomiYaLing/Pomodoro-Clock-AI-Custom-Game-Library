@echo off
setlocal
pushd "%~dp0" || exit /b 1
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:library /r:Shijian.SDK.dll /out:Scene\Orchard.dll Scene\Orchard.cs || exit /b 1
powershell.exe -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop';Compress-Archive -LiteralPath 'Scene\manifest.json','Scene\Orchard.dll','Scene\lime.png','Scene\blink.png','Scene\peach.png' -DestinationPath 'Orchard.zip' -Force;Compress-Archive -LiteralPath 'Skin\manifest.json','Skin\lime.png','Skin\blink.png','Skin\smile.png' -DestinationPath 'Lime.zip' -Force" || exit /b 1
popd
