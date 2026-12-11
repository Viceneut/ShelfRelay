# ![ShelfRelay](docs/images/shelfrelay-banner.png)

**Add Microsoft Store and Xbox PC apps to Steam.**

Pick an installed app in ShelfRelay, export it as a non-Steam shortcut, then launch it from your Steam library or Big Picture. ShelfRelay runs offline and comes as a portable ZIP for Windows x64.

**[Download the Windows x64 ZIP](https://github.com/Viceneut/ShelfRelay/releases/download/v1.0.0/ShelfRelay-1.0.0-Windows-x64.zip)** · [Release notes and checksum](https://github.com/Viceneut/ShelfRelay/releases/tag/v1.0.0)

![ShelfRelay’s Installed apps screen with Minecraft for Windows and Xbox selected and the Export to Steam button visible](docs/images/installed-apps.png)

## Quick start

1. **Extract the ZIP.** Keep `ShelfRelay.exe` and `ShelfRelay.Launch.exe` together in a folder you plan to keep.
2. **Choose your apps.** Open `ShelfRelay.exe`, select the apps you want, and click **Export to Steam**. If Steam is running, ShelfRelay asks before closing it and restarts it when the export is done.
3. **Launch from Steam.** Open the shortcut from your library. ShelfRelay’s small launcher verifies that an app window opens, then exits. If Windows reports a launch failure or a window can’t be verified within 35 seconds, you’ll see an error.

![Demo of exporting Minecraft for Windows in ShelfRelay and launching it from Steam Big Picture](docs/images/minecraft-big-picture-demo.gif)

## Choose where shortcuts go

In **Settings**, choose your Steam accounts and enter the collections you want to add shortcuts to. The screenshot shows an example account.

![ShelfRelay Settings showing a demo Steam account, Xbox PC and Favorites collections, and the app version and credits](docs/images/steam-settings.png)

Already using UWPHook? Re-export your apps from ShelfRelay to update their shortcuts in place. ShelfRelay preserves Steam shortcut IDs, existing names, icons, artwork, custom arguments, and play history. To rename an existing shortcut, edit the app’s name before exporting. If you move the portable folder, re-export so Steam uses the new path.

## Offline use and Steam behavior

ShelfRelay reads local Windows and Steam data. It uses icons from installed apps, has no telemetry, and includes the .NET runtime in the ZIP. Steam and the apps you launch still handle their own sign-ins and licensing.

Steam may stop tracking playtime and your Playing status when ShelfRelay’s helper exits. UWPHook’s Remote Play startup mode is unavailable in ShelfRelay.

For a launch issue, include the app name, Windows version, and whether you used Big Picture. [Report a problem](https://github.com/Viceneut/ShelfRelay/issues)

## Build from source

On Windows, install PowerShell 7, the .NET 10 SDK, and Zig 0.17.1. Add Zig to PATH. [.NET SDK](https://dotnet.microsoft.com/download/dotnet/10.0) · [Zig](https://ziglang.org/download/)

```powershell
./Build.ps1
dotnet test ShelfRelay.slnx -c Release -p:NuGetAuditMode=all
./Launcher/Build-Launcher.ps1 -Destination ./publish -Test
```

The default build targets Windows x64 and writes to `publish`. Use `-Runtime win-arm64` to build for Windows on Arm. The first dependency restore and the NuGet dependency audit require network access.

## License and credits

Maintained by **Viceneut**. ShelfRelay is an independent MIT-licensed fork of UWPHook 2.15.RC, commit `46a400b`, by Brian Lima and contributors. [Upstream release](https://github.com/BrianLima/UWPHook/releases/tag/2.15.RC) · [MIT license](License.md) · [Bundled software notices](ThirdPartyNotices/README.md)

The library design applies Unslop by Damir Sokolovsky (@heydamir), licensed under CC BY 4.0. [Unslop](https://heydamir.design/unslop) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)
