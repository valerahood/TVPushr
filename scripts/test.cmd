@echo off
cd /d "%~dp0.." || exit /b 1
if not exist bin mkdir bin
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /resource:assets\TVPushr.ico,TVPushr.ico /resource:src\UI\Window.xaml,Window.xaml /resource:assets\Raccoon.xaml,Raccoon.xaml /r:"%windir%\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationFramework.dll" /r:"%windir%\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll" /r:"%windir%\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" /r:System.Xaml.dll /win32icon:assets\TVPushr.ico /codepage:65001 /main:Explorer.Smoke /out:bin\Smoke.exe src\*.cs src\Services\*.cs src\UI\*.cs tests\Smoke.cs
if errorlevel 1 exit /b 1
bin\Smoke.exe
exit /b %errorlevel%
