<p align="center"><img src="assets/logo.png" width="104" alt="TVPushr raccoon"></p>
<h1 align="center">TVPushr</h1>
<p align="center">Manage files on Android TV and Google TV over Wi-Fi from Windows.</p>
<p align="center"><a href="https://github.com/valerahood/TVPushr/releases/latest"><strong>Download for Windows</strong></a> · <a href="docs/README.ru.md">Инструкция на русском</a></p>

## Get started

1. Download the Windows ZIP from **Releases** and extract it to a writable folder.
2. Run `Setup-ADB.cmd` to install Platform-Tools from Google, or select an existing `adb.exe` under **ADB path**.
3. Connect the PC and TV to the same trusted network. Open **Help** in TVPushr for instructions on enabling ADB.
4. Choose **Find TV** or enter the TV address. Check the address before connecting and approve the prompt on the TV.

Requires Windows 10 or 11 x64 and .NET Framework 4.8. Switch between English and Russian before connecting. Disable debugging on the TV when finished.

## What you can do

- Drag files into a TV folder, monitor speed and time remaining, cancel a batch or retry failed files.
- Download files to your PC. TVPushr verifies SHA-256 before replacing a destination file. The TV needs `sha256sum`.
- Browse shared storage, rename files, copy or move folders and check free space.
- Install trusted APKs and launch, stop or uninstall third-party apps. Uninstalling removes the app's data for the current user.

## Build and test

Run these commands from the repository root in PowerShell. The scripts use the .NET Framework compiler included with Windows.

```powershell
.\scripts\build.cmd
.\scripts\test.cmd
```

Launch `bin\TVPushr.exe`. The smoke tests simulate ADB and exercise both interface languages. Testing on a physical TV is still pending.

| Directory | Contents |
| --- | --- |
| [src](src/) | Application startup, language settings, UI and services |
| [assets](assets/) | Raccoon artwork and Windows icon |
| [tests](tests/) | Smoke tests and simulated ADB |
| [scripts](scripts/) | Build, test and icon generation scripts |
| [packaging](packaging/) | Portable mode flag and ADB installer |
| [docs](docs/) | Russian user guide and developer notes |
