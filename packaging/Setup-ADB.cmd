@echo off
setlocal
cd /d "%~dp0"
if exist "platform-tools" (
  echo Existing platform-tools folder found. Nothing changed.
  pause
  exit /b 1
)
echo Download Android SDK Platform-Tools for Windows directly from Google.
echo Review the Android SDK terms at https://developer.android.com/studio/terms
choice /M "Do you accept the terms and want to download ADB"
if errorlevel 2 exit /b 1
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; $dir=New-Item -ItemType Directory -Path ([guid]::NewGuid().ToString()); try { $zip=Join-Path $dir.FullName 'tools.zip'; Invoke-WebRequest -UseBasicParsing -Uri 'https://dl.google.com/android/repository/platform-tools-latest-windows.zip' -OutFile $zip; Expand-Archive -LiteralPath $zip -DestinationPath $dir.FullName; $tools=Join-Path $dir.FullName 'platform-tools'; foreach($name in 'adb.exe','AdbWinApi.dll','AdbWinUsbApi.dll'){ $sig=Get-AuthenticodeSignature -LiteralPath (Join-Path $tools $name); if($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notmatch '^CN=Google LLC,'){throw 'Invalid Google signature'} }; [IO.Directory]::Move($tools,(Join-Path (Get-Location).Path 'platform-tools')) } finally {Remove-Item -LiteralPath $dir.FullName -Recurse -Force}"
if errorlevel 1 (
  echo Setup failed. See README.md for manual setup.
  pause
  exit /b 1
)
echo ADB installed. Run TVPushr.exe.
pause
