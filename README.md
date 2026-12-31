<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://shieldcn.dev/header/document.svg?title=Waller&subtitle=One+wallpaper+workspace+for+every+monitor&logo=windows&theme=orange&align=center&mode=dark" />
    <img alt="Waller — one wallpaper workspace for every monitor" src="https://shieldcn.dev/header/document.svg?title=Waller&subtitle=One+wallpaper+workspace+for+every+monitor&logo=windows&theme=orange&align=center&mode=light" />
  </picture>
</p>

<p align="center">
  <a href="https://github.com/gvastethecreator/waller/actions/workflows/ci.yml"><img alt="CI status" src="https://shieldcn.dev/github/ci/gvastethecreator/waller.svg?workflow=ci&branch=main&variant=secondary&size=xs" /></a>
  <a href="https://gvastethecreator.github.io/waller/"><img alt="Project site" src="https://shieldcn.dev/badge/site-pages-c4512d.svg?logo=githubpages&variant=branded&size=xs" /></a>
  <a href="https://dotnet.microsoft.com/"><img alt=".NET 11" src="https://shieldcn.dev/badge/.NET-11-512bd4.svg?logo=dotnet&variant=branded&size=xs" /></a>
  <a href="https://github.com/gvastethecreator/waller/stargazers"><img alt="GitHub stars" src="https://shieldcn.dev/github/stars/gvastethecreator/waller.svg?variant=secondary&size=xs" /></a>
  <a href="LICENSE"><img alt="GPL-3.0 license" src="https://shieldcn.dev/github/license/gvastethecreator/waller.svg?variant=secondary&size=xs" /></a>
</p>

Waller is a native Windows wallpaper manager for multi-monitor setups. The product is the WinUI 3 application under `native/`, built with C# and .NET 11.

The window shows your desktop as Windows arranges it. You edit the wallpaper on each **Monitor**, save the whole setup as a local **Preset**, and apply it when you are ready.

## Current product

- Shows every connected monitor in its real position, with its wallpaper drawn by the same code that applies it.
- Uses a local image, a folder that rotates, or a color on each monitor. Drop an image or a folder from Explorer on a monitor to use it.
- Drag the picture, or use the arrow keys, to choose the part that shows.
- Fits images with Fill, Fit, Stretch, Center, Tile, or Span. Span spreads one image over every monitor.
- Rotates a folder per monitor on its own schedule, from 1 minute to 1 day.
- Marks the monitors that differ from the desktop. Apply changes only those, or only the selected one.
- Saves, opens, renames, duplicates, and deletes presets, each drawn as the desktop it gives.
- Saving a preset never changes the desktop. Changing the setup never deletes unapplied edits without asking.
- Restore previous puts back the wallpapers that were on screen before the last Apply.
- Starts with Windows and keeps rotating from the notification area.
- Speaks English and Spanish, follows the language and theme of Windows, and works with the keyboard, screen readers, and contrast themes.

[Project site](https://gvastethecreator.github.io/waller/) · [Latest release](https://github.com/gvastethecreator/waller/releases/latest) · [Source and issues](https://github.com/gvastethecreator/waller)

## Product tour

These captures use a test build with fictional monitors and wallpapers made for the demo. It never changed a real desktop or read personal presets.

| Your monitors | Presets |
| --- | --- |
| <img src="docs/assets/screenshots/workspace.png" alt="Waller showing three monitors with their wallpapers and the options of the selected one below it" /> | <img src="docs/assets/screenshots/presets.png" alt="The preset list, with every preset drawn as the desktop it gives" /> |
| **One image over every monitor** | **Settings** |
| <img src="docs/assets/screenshots/span.png" alt="One mountain picture spread over three monitors" /> | <img src="docs/assets/screenshots/settings.png" alt="Waller settings in the light theme" /> |

See [capture provenance](docs/assets/screenshots/README.md) for how they were made.

### Keyboard

| Keys | Action |
| --- | --- |
| Tab, arrows | Move through monitors and options |
| Arrows on a monitor | Move the picture inside it |
| Enter on a monitor, Esc | Go to its options and back |
| Ctrl+Enter | Apply |
| Ctrl+S, Ctrl+Shift+S | Save the preset, save as a new one |
| Ctrl+M | Presets. F2 renames and Del asks before deleting |
| Ctrl+I | Settings |
| Ctrl+R | Detect monitors |

## Install

Download the assets from the [latest release](https://github.com/gvastethecreator/waller/releases/latest):

- **`Waller-<version>-Setup-x64.exe`**: per-user installer. It needs no administrator rights and installs to `%LOCALAPPDATA%\Programs\Waller`.
- **`Waller-<version>-portable-x64.zip`**: extract it anywhere and run `Waller.exe`. Nothing is installed.

Both need Windows 10 version 1809 or newer on x64. They carry .NET and the Windows App SDK (without its AI, ML, Search, and Widgets parts, which Waller does not use), so nothing else is installed.

The installer and `Waller.exe` are **unsigned**. Windows SmartScreen may show "Windows protected your PC": select **More info**, then **Run anyway**. To check the download, compare its SHA-256 hash with `SHA256SUMS.txt` from the same release:

```powershell
Get-FileHash .\Waller-<version>-Setup-x64.exe -Algorithm SHA256
```

**Uninstall:** Settings > Apps > Installed apps > Waller > Uninstall. This also removes the Start with Windows entry. For the portable zip, turn off Settings > Start with Windows, quit Waller from its notification-area icon, and delete the folder. Presets and settings stay in `%LOCALAPPDATA%\Waller`; rendered wallpapers stay in `%USERPROFILE%\.waller\rendered`. Delete those folders to remove all Waller data.

**Rotation and the tray:** while a monitor rotates a folder, closing the window keeps Waller running in the notification area. Select the icon to open Waller, or right-click it and select **Quit**. When Waller starts with Windows, it opens in the tray and resumes the last preset if that preset rotates a folder.

To build both assets, run `powershell -ExecutionPolicy Bypass -File .\scripts\Invoke-Native.ps1 -Task Installer`. They are written to `native\artifacts\installer\`; the installer needs [Inno Setup 6](https://jrsoftware.org/isinfo.php).

## Solution map

```text
native/
  Waller.Native.App/    WinUI shell, view models, composition, and Windows adapters
  Waller.Native.Workflows/ XAML-free use cases and shell state
  Waller.Native.Core/   domain models, rendering, persistence, and Windows contracts
  Waller.Native.Tests/  xUnit tests for Core and public workflows
  scripts/              verification, smoke, packaging, and diagnostic commands
```

Dependency direction is `App -> Workflows -> Core`, with `App -> Core` for UI adapters. Tests reference Workflows and Core.

## Requirements

- Windows 10 version 1809 or newer
- .NET SDK `11.0.101` or a compatible patch selected by [`global.json`](./global.json)
- Developer Mode for packaged local launch

The repository can install the required SDK into `.scratch/toolchains` without changing the machine-wide installation:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\BootstrapDotnet.ps1
```

## Run

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Invoke-Native.ps1 -Task Run
```

The root executor uses the workspace-local SDK when present, builds the interactive run self-contained, and delegates to the canonical native scripts.

## Verify

Fast repository gate without launching the app:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Invoke-Native.ps1 -Task Verify -SkipSmoke
```

Packaged launch and optional UI Automation smoke:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Invoke-Native.ps1 -Task Verify -SurfaceSmoke -SettingsRoundTrip
```

Apply smoke temporarily changes the current user's wallpapers and restores them in `finally`. Run it only when that desktop mutation is acceptable:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Invoke-Native.ps1 -Task Verify -ApplySmoke
```

## Build and packaging

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Invoke-Native.ps1 -Task Release
powershell -ExecutionPolicy Bypass -File .\scripts\Invoke-Native.ps1 -Task Package
```

`Package` creates a development-signed MSIX under `native/artifacts/`. It is for local install validation, not public distribution. Production signing, Store publication, and clean-machine qualification remain separate release gates.

Microsoft Store preparation, Partner Center identity setup, `.msixupload` generation, certification notes, listing copy, and lifecycle evidence are documented in [`docs/store/README.md`](./docs/store/README.md). The Store build remains blocked until Waller has a reserved Partner Center identity.

## Local data

- Presets and settings use package-local `LocalCache\Local\Waller` storage in the MSIX build, and `%LOCALAPPDATA%\Waller` in the installer and portable builds.
- `restore-point.json` next to the presets keeps the wallpapers that were on screen before the last Apply.
- Rendered wallpapers use `%USERPROFILE%\.waller\rendered` so the Windows shell can read them.
- Repository cleanup and build commands do not migrate or delete user data.

See [`PRIVACY.md`](./PRIVACY.md) for the public data-access and retention policy.

## Documentation

- [`docs/INDEX.md`](./docs/INDEX.md) — documentation map
- [`native/README.md`](./native/README.md) — native solution and commands
- [`native/docs/TESTING.md`](./native/docs/TESTING.md) — verification and smoke
- [`native/docs/PACKAGING.md`](./native/docs/PACKAGING.md) — packaging and install policy
- [`docs/store/README.md`](./docs/store/README.md) — Microsoft Store submission
- [`PRIVACY.md`](./PRIVACY.md) — privacy policy

## Support

If Waller improves your multi-monitor setup, you can [sponsor continued development](https://github.com/sponsors/gvastethecreator) or [support the maintainer on Ko-fi](https://ko-fi.com/gvaste). Focused bug reports and improvements are welcome through [GitHub Issues](https://github.com/gvastethecreator/waller/issues) and [CONTRIBUTING.md](CONTRIBUTING.md).

## License

[GPL-3.0](LICENSE), with a permission for the Windows App SDK in [COPYRIGHT.md](COPYRIGHT.md).
