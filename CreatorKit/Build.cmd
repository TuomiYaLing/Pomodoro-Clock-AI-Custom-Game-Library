@echo off
setlocal
pushd "%~dp0" || exit /b 1
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:library /r:Shijian.SDK.dll /out:Breathing.dll Breathing.cs || exit /b 1
powershell.exe -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop';Compress-Archive -LiteralPath 'manifest.json','Breathing.dll' -DestinationPath 'Breathing.zip' -Force" || exit /b 1
popd
