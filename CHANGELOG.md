# Changelog

All notable changes to PKHeX Thor. The release workflow copies the section that matches the tag
(`## [X.Y.Z]`) into the release notes.

## [2.3.1] - 2026-11-30

### Added
- Create a new Pokémon from scratch: press A on an empty box or party slot and choose "Crear Pokémon nuevo".
  Pick the species (only those in the save's game); AutoMod generates it legal for that game with your trainer
  data and the editor opens so you can adjust it. If it can't be made legal automatically, a basic level 5
  Pokémon is created instead and you are told.

## [2.3.0] - 2026-11-30

### Changed
- Scan folders are now chosen with a built-in folder browser instead of typing paths. Navigate internal
  storage and microSD cards with the gamepad (A: open, B: up, Start/Y: use this folder, L1/R1: switch storage);
  each folder shows how many possible saves it contains. Folders can be removed one by one or reset to defaults.

## [2.2.0] - 2026-11-28

### Changed
- New interface across the whole app: black OLED background, layered surfaces, clear type hierarchy and a single
  accent colour taken from the open save's game (focus ring, active tab, primary button).
- Save list: each save shows a tile with its game's code and colour; empty state and a gamepad legend.
- Box editor: own header with game, trainer and play time; segmented tabs; box inside a card; Pokémon card with
  types, ability, nature, item, trainer, moves (by type colour) and stat bars.
- Pokémon editor: labelled form fields in a three-column layout; selectors look like form fields.
- Settings, About, QR and the search list restyled; current option highlighted in the search list.
- Fullscreen (immersive) mode on Android.

### Added
- Only forms that exist in the save's game are offered.
- Importing from Showdown, Base64 or QR rejects species/forms that don't exist in the save's game.

### Fixed
- Opening a save focuses the first box slot, even when the save was opened by touch.
- Backups in `/PKHeX/backups` no longer show up as saves.
- Lists no longer use the default orange selection colour.

## [2.1.0] - 2026-11-28

### Added
- Support for every game with editable saves in PKHeX: **Brilliant Diamond / Shining Pearl, Legends: Arceus,
  Scarlet / Violet and Legends: Z-A**, on top of Gen 1–8.
- Up-to-date sprites from PKHeX 26.10.18: all 1025 species and their forms (Hisui, Paldea, Ogerpon masks…),
  shiny sprites, new items and Poké Balls (Hisuian balls, Strange Ball), BDSP / SV box wallpapers.
  Scarlet / Violet and Z-A use the "artwork" sprite set like PKHeX desktop.
- Tera Type stripe on box sprites (Scarlet / Violet), Alpha and Gigantamax markers.

### Changed
- PKHeX.Core updated from 21.8.6 (2021) to **26.10.18**.
- AutoMod (Legalize) is now built from source: git submodule `external/PKHeX-Plugins`
  (santacrab2/PKHeX-Plugins, MIT) pinned to release 26.10.18. The old prebuilt DLL is gone.
- Legalize uses the open save as trainer and tries the save's own game versions first.
- QR codes are generated and read with PKHeX.Core's `QRMessageUtil` (same format as PKHeX desktop).
- Before overwriting a save, the original file on disk is copied to `/PKHeX/backups`.
- Readable error messages in release builds.

### Fixed
- Legalize no longer replaces a Pokémon with an AutoMod "easter egg" (e.g. a level 100 Bidoof) when it fails:
  the Pokémon is kept and the reason is shown.
- Legalize no longer crashes on Gen 8b+ Pokémon (PKHeX.Core 26.10.18 lists Pokémon Winds/Waves without a game context).
- Pokémon with an invalid ability can now be legalized (the ability is left for AutoMod to pick).
- Form sprites (Rotom, Alcremie, regional forms…) were never found because of a resource naming mismatch.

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
