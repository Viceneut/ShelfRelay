# ShelfRelay changelog

## 1.0.0

ShelfRelay is an independent MIT-licensed fork of UWPHook 2.15.RC for adding Windows and Xbox PC apps to Steam.

- Steam starts a small native helper. It verifies an app window, then exits. Failed launches display a Windows error.
- The app works offline using Steam’s local library data and icons from installed apps.
- Re-exporting keeps existing Steam names, icons, launch arguments, play history, and artwork. Editing a name in ShelfRelay still renames the existing shortcut.
- New shortcuts start with an empty play history. Window probes use the time remaining before the launch deadline.
- Settings credits Viceneut as the maintainer. The portable package includes third-party notices.

[Upstream release history](https://github.com/BrianLima/UWPHook/releases)
