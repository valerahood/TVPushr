@echo off
cd /d "%~dp0"
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /resource:TVPushr.ico /resource:Window.xaml /resource:Raccoon.xaml /r:"%windir%\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationFramework.dll" /r:"%windir%\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll" /r:"%windir%\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" /r:System.Xaml.dll /win32icon:TVPushr.ico /codepage:65001 /main:Explorer.Smoke /out:Smoke.exe Adb.cs Language.cs Explorer.cs Connection.cs Browser.cs Packages.cs TransferService.cs TransferQueue.cs Transfers.cs Shell.cs Smoke.cs
if errorlevel 1 exit /b 1
Smoke.exe
exit /b %errorlevel%
