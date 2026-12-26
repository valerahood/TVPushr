@echo off
cd /d "%~dp0.." || exit /b 1
if not exist bin mkdir bin
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /resource:assets\TVPushr.ico,TVPushr.ico /resource:src\UI\Window.xaml,Window.xaml /resource:assets\Raccoon.xaml,Raccoon.xaml /r:"%windir%\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationFramework.dll" /r:"%windir%\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll" /r:"%windir%\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" /r:System.Xaml.dll /win32icon:assets\TVPushr.ico /codepage:65001 /optimize+ /target:winexe /out:bin\TVPushr.exe src\*.cs src\Services\*.cs src\UI\*.cs
if errorlevel 1 exit /b 1
copy /Y packaging\portable.flag bin\ >nul || exit /b 1
copy /Y packaging\Setup-ADB.cmd bin\ >nul || exit /b 1
if not exist bin\docs mkdir bin\docs
if not exist bin\assets mkdir bin\assets
copy /Y docs\README.ru.md bin\docs\ >nul || exit /b 1
copy /Y assets\logo.png bin\assets\ >nul || exit /b 1
copy /Y README.md bin\ >nul
exit /b %errorlevel%
