@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32manifest:admin.manifest /win32icon:flow.ico /out:Flow.exe Flow.cs
