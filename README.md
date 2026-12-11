# ShelfRelay

ShelfRelay adds installed Windows and Xbox PC apps to Steam as non-Steam shortcuts. Viceneut maintains this independent fork of UWPHook 2.15.RC, commit `46a400b`, by Brian Lima and contributors. [Upstream release](https://github.com/BrianLima/UWPHook/releases/tag/2.15.RC)

## Use ShelfRelay

1. Extract the complete ZIP to a permanent folder on a local drive.
2. Open `ShelfRelay.exe`. Select the apps you want in Steam and choose **Export to Steam**.
3. Start an exported app from your Steam library.

Re-export old UWPHook shortcuts to switch them to ShelfRelay. Re-exporting matches the Windows app ID and preserves the Steam shortcut ID, name, icon, custom arguments, library artwork, and play history. Edit an app’s name in ShelfRelay before exporting if you want to rename its shortcut. Selected collections are added to existing memberships. If you move ShelfRelay, move both executables together and re-export. ShelfRelay can import Steam account and collection preferences from UWPHook.

Steam starts the native `ShelfRelay.Launch.exe` helper. It exits after finding the same visible, responsive app window on consecutive checks. Windows activation errors and launches that stay unverified for up to 35 seconds produce a Windows dialog. App loading and sign-in may continue after verification. Steam may stop tracking playtime and its Playing status once the helper exits. The UWPHook Remote Play startup mode is unavailable in ShelfRelay.

## Offline operation

ShelfRelay uses local Windows and Steam data. Both executables work without internet access. ShelfRelay contains no updater, artwork downloader, API-key storage, or telemetry. The portable ZIP includes the .NET runtime used by the library manager. Steam and the apps it launches have their own connectivity and licensing requirements.

## Build from source

Install PowerShell 7, the .NET 10 SDK, and Zig 0.17.1 on Windows. Add Zig to PATH and run the following commands. [.NET SDK](https://dotnet.microsoft.com/download/dotnet/10.0) · [Zig](https://ziglang.org/download/)

```powershell
./Build.ps1
dotnet test ShelfRelay.slnx -c Release -p:NuGetAuditMode=all
./Launcher/Build-Launcher.ps1 -Destination ./publish -Test
```

The default build targets Windows x64 and writes to `publish`. The build script also accepts `-Runtime win-arm64` for Windows on Arm. The first dependency restore and the NuGet dependency audit require network access.

## License and credits

ShelfRelay and its upstream code are available under the MIT license. The portable ZIP includes the licenses for its bundled components. [MIT license](License.md) · [Third-party notices](ThirdPartyNotices/README.md)

The library design applies Unslop by Damir Sokolovsky (@heydamir), licensed under CC BY 4.0. [Unslop](https://heydamir.design/unslop) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)

