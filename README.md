PKHeX Thor
==========

*[Español](README.es.md)*

![License](https://img.shields.io/badge/License-GPLv3-blue.svg)

Pokémon core series save editor for Android, tailored for the **AYN Thor** handheld
(Android 13, Snapdragon 8 Gen 2, dual OLED screens and built-in controls).

Fork of [kwsch/PKHeX.Mobile](https://github.com/kwsch/PKHeX.Mobile), migrated from Xamarin.Forms (out of support since 2024) to **.NET 10 MAUI**.

Built on **PKHeX.Core 26.10.18**, so it edits saves from every game PKHeX supports:

| Gen | Games |
|---|---|
| 1 | Red / Blue / Green / Yellow, Stadium |
| 2 | Gold / Silver / Crystal, Stadium 2 |
| 3 | Ruby / Sapphire, Emerald, FireRed / LeafGreen, Colosseum, XD, Box (GameCube memory cards too) |
| 4 | Diamond / Pearl, Platinum, HeartGold / SoulSilver, Battle Revolution, My Pokémon Ranch |
| 5 | Black / White, Black 2 / White 2 |
| 6 | X / Y, Omega Ruby / Alpha Sapphire |
| 7 | Sun / Moon, Ultra Sun / Ultra Moon, Let's Go Pikachu / Eevee |
| 8 | Sword / Shield, Brilliant Diamond / Shining Pearl, Legends: Arceus |
| 9 | Scarlet / Violet, Legends: Z-A |

Pokémon Champions and Pokémon Winds / Waves are known to PKHeX.Core only as origin games: there is no save support
for them in any PKHeX yet.

Also supported: individual Pokémon files (.pk\*, \*.ck3, \*.xk3, \*.bk4, \*.pb7…) and transferring between
generations, converting formats along the way. Switch saves must be decrypted ("main" from Checkpoint/JKSM or
from an emulator).

**We do not support or condone cheating at the expense of others. Do not use significantly hacked Pokémon in battle or in trades with those who are unaware hacked Pokémon are in use.**

## What's new compared to PKHeX.Mobile

### For the AYN Thor
* **Full gamepad control**: the D-pad/stick moves the focus, shown with a red outline.
  | Button | Main menu | Save editor | Pokémon editor |
  |---|---|---|---|
  | A | Open save | Slot actions | Edit field |
  | B | Back | Exit (warns about unsaved changes) | Back |
  | L1 / R1 | – | Previous / next box | Previous / next tab |
  | X | – | Copy slot to the active panel | Legality report |
  | Y | Scan for saves | Place the active panel into the slot | Legalize |
  | Start | Open file… | Save | Done |
  | Select | Settings | Box / Party / Cheats | – |
* **Bottom screen** (Android Presentation API): shows the selected Pokémon's large sprite, Showdown set and
  legality report, plus the button legend for the current page. Can be turned off in Settings.
* **Landscape layout** for the 1920×1080 screen: 6×5 box and active panel side by side.
* **AMOLED theme** (pure black) and pixel-perfect sprite scaling (no blur).
* **QR from image** (the Thor has no camera): import a QR code from a screenshot or picture.
* **arm64-only APK** with profiled AOT and R8: smaller download, faster startup.

### Emulator saves
* Background scan of the usual folders (internal storage and microSD):
  `PKHeX`, `RetroArch/saves`, `ROMs`, `melonDS`, `Saves`, `Download`… Configurable in Settings.
  Files are filtered by extension and size before being read (the original read every file in full on the UI thread).
* **Save in place**: overwrites the original save (atomic write) after storing a backup in
  `/PKHeX/backups`. You can also export a copy to `/PKHeX/exports/<date>/`.
* Requires the "All files access" permission (the app opens the Android screen to grant it).

### Performance and fixes
* Box sprites (and their legality check) are rendered off the UI thread.
* Editor legality is recomputed in the background with a debounce, not on every binding read.
* Fixed swapped red/blue channels on modified sprites (Android decodes as RGBA, the code expected BGRA).
* Thread-safe resource cache; the resource manifest is no longer listed on every load.
* "Edit" on a slot now writes the result back into that slot.
* Proper confirmation when leaving with unsaved changes (it did not work before).
* No paid dependencies: Syncfusion (and its embedded license key), Acr.UserDialogs, Fody and ZXing.Mobile are gone.

## Download

Ready-to-install APKs are published on the repository's **Releases** page, each with its changelog.
See [CHANGELOG.md](CHANGELOG.md) for the full history.

## Building

Requirements: .NET 10 SDK with the `maui-android` workload, JDK 17 and the Android SDK (API 36).

```powershell
dotnet workload install maui-android
.\build.ps1
```

The signed APK ends up in `artifacts\com.jous.pkhexthor-Signed.apk`. `build.ps1` uses a local toolchain in
`%LOCALAPPDATA%\pkhex-toolchain` (`dotnet\`, `jdk\`, `android-sdk\`) when present; override it with the
`PKHEX_TOOLCHAIN` environment variable. Local builds are signed with the debug key.

To test on the PC emulator (x86_64) instead of the Thor:

```powershell
dotnet build PKHeX.Mobile\PKHeX.Mobile.csproj -f net10.0-android -c Release -p:EmulatorBuild=true
```

## Publishing a release

The main repository lives on Forgejo (`git.joustech.space/Jous/PKHeX.Mobile`) and is push-mirrored to
GitHub (`github.com/Jous99/PKHeX.Mobile`). The [`.github/workflows/release.yml`](.github/workflows/release.yml)
workflow runs on **GitHub-hosted runners**: when a `v*` tag reaches GitHub through the mirror, it builds the APK and
publishes the same release (APK + SHA-256 + changelog) **on both GitHub and Forgejo**.
Existing releases are never deleted or overwritten; re-running only adds missing attachments.

1. Add a section for the new version to `CHANGELOG.md` (`## [2.1.0] - YYYY-MM-DD`).
2. Tag and push to Forgejo (the mirror forwards the tag to GitHub):
   ```powershell
   git tag -a v2.1.0 -m "PKHeX Thor 2.1.0"
   git push origin v2.1.0
   ```
3. The release notes are the matching `CHANGELOG.md` section, followed by the list of commits since the previous tag.

You can also publish an existing tag manually from GitHub: *Actions → Release APK → Run workflow*.

Versioning: `ApplicationDisplayVersion` comes from the tag (`v2.1.0` → `2.1.0`) and `ApplicationVersion`
(the Android versionCode) from the workflow run number, so every release can be installed over the previous one.

### Signing key (important)

Android only installs an update over an existing install if both APKs are signed with the **same key**.
Create a keystore once and keep it safe:

```powershell
keytool -genkeypair -v -keystore pkhex-thor.keystore -alias pkhexthor -keyalg RSA -keysize 4096 -validity 36500
[Convert]::ToBase64String([IO.File]::ReadAllBytes("pkhex-thor.keystore")) | Set-Clipboard
```

Then add these secrets on **GitHub**, under *Settings → Secrets and variables → Actions*:

| Secret | Value |
|---|---|
| `ANDROID_KEYSTORE_BASE64` | The keystore file in base64 (copied by the command above) |
| `ANDROID_KEYSTORE_PASSWORD` | Keystore password |
| `ANDROID_KEY_ALIAS` | Key alias (`pkhexthor` in the example) |
| `ANDROID_KEY_PASSWORD` | Key password |
| `FORGEJO_TOKEN` | Forgejo access token with `write:repository` scope (*Forgejo → Settings → Applications*). Without it the release is only published on GitHub |

Without the signing secrets the workflow still publishes, but signed with a throwaway debug key: you would have to
uninstall before installing each new version (and lose the app settings).

## Installing on the Thor

1. Copy the APK to the handheld (or `adb install -r PKHeX-Thor-vX.Y.Z.apk`).
2. Open the app and press **Grant access** → enable "Allow access to manage all files".
3. Press **Scan for saves** (Y). If your saves live in another folder, add it in Settings.

## Notes

* **Legalize** uses AutoMod from the `external/PKHeX-Plugins` git submodule
  ([santacrab2/PKHeX-Plugins](https://github.com/santacrab2/PKHeX-Plugins), MIT), pinned to the release that matches
  PKHeX.Core. Clone with `git clone --recursive` (or run `git submodule update --init`; `build.ps1` does it for you).
  To update: bump `PKHeX.Core` in both `.csproj` files and move the submodule to the matching PKHeX-Plugins tag.
  If AutoMod cannot find a legal encounter, the Pokémon is left unchanged and the reason is shown.
* Sprites come from PKHeX (`PKHeX.Drawing.PokeSprite` / `PKHeX.Drawing.Misc`, 26.10.18, GPLv3), ported to SkiaSharp.
* The bottom screen is detected automatically; if the system reserves it for another app, PKHeX keeps working
  on the top screen.
* The in-app UI is in Spanish; game data (species, moves, items…) follows the language chosen in Settings.

## License

GPLv3, same as the original project. Credits: Kaphotics and the PKHeX / PKHeX.Mobile contributors.
