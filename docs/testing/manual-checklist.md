# Windows release checks

- Extract the release ZIP to a local test folder with spaces in its name. Run ShelfRelay and check its Settings panel, version, and maintainer credit.
- Export into temporary Steam test data. Re-export a UWPHook shortcut that has a custom name and icon, extra arguments, artwork, and a collection. Verify that the same Steam ID and customizations survive and that a new shortcut starts with zero last-play time.
- Launch an installed packaged app while closed and while already open. Verify that its window appears and both launch helpers exit after their checks.
- Launch with an invalid app ID and an app that cannot display a window. Verify the error dialog and exit status.
- Launch from Steam Big Picture, close the target, and check that the shortcut offers Play again. Repeat from a Steam installation with spaces in its path if available.
- Verify export and app activation with networking unavailable using a test account and an app that launches without online licensing.
