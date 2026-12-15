@echo off
rem Builds ClawRecomp.exe with the C# compiler that ships with Windows (.NET Framework 4.x). No other tools needed.
cd /d "%~dp0"
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /platform:anycpu /optimize /win32icon:claw.ico /win32manifest:app.manifest /out:ClawRecomp.exe /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /resource:logo_256.png,logo.png /codepage:65001 ClawRecomp.cs Resimler.cs Surum.cs
