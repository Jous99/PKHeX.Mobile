# Changelog

All notable changes to PKHeX Thor. The release workflow copies the section that matches the tag
(`## [X.Y.Z]`) into the release notes.

## [2.0.1] - 2026-11-28

### Changed
- First build signed with the project's stable release key. From this version on, updates install over the
  previous one without uninstalling.
- Releases are built on GitHub-hosted runners and published on both GitHub and Forgejo.

> ⚠️ Coming from 2.0.0 (signed with a temporary debug key): uninstall 2.0.0 once before installing 2.0.1.

## [2.0.0] - 2026-11-28

### Added
- Full gamepad control (L1/R1 box/tab switching, X/Y copy/place Pokémon, Start save, Select view switch) with a visible focus outline.
- Bottom screen companion panel on the AYN Thor: large sprite, Showdown set, legality report and button legend.
- Background scan for emulator saves (RetroArch, ROMs, melonDS…, internal storage and microSD), configurable in Settings.
- Save in place with automatic backup and atomic write; export a copy to `/PKHeX/exports`.
- Import a Pokémon QR code from an image (the Thor has no camera).
- Settings page: game data language, bottom screen toggle, illegal slot marking, scan folders.
- Pokémon editor: shiny toggle, max IVs, clear EVs, max/clear PP Ups, illegal moves highlighted.

### Changed
- Migrated from Xamarin.Forms to .NET 10 MAUI (Android only, arm64, profiled AOT + R8).
- Landscape layout and AMOLED black theme; pixel-perfect sprite scaling.
- Sprites and legality analysis run off the UI thread.
- Removed Syncfusion, Acr.UserDialogs, Fody, ZXing.Mobile and SkiaSharp.QrCode.

### Fixed
- "Legalize" always failed (also in the original app): ribbon strings were never initialized, so AutoMod threw `KeyNotFoundException`.
- Box names containing padding bytes showed up blank; they now fall back to "Box N".
- After granting "All files access" in Android settings, the app now refreshes and scans when you come back.
- Focus returns to the slot you were on after closing the Pokémon editor.
- Swapped red/blue channels on modified sprites on Android.
- Editing a box/party slot now writes the result back to that slot.
- The unsaved-changes prompt when leaving a save now works.
- Crash in the save title when the backup name had no `[`.
