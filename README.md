<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://shieldcn.dev/header/document.svg?title=Waller&subtitle=One+wallpaper+workspace+for+every+monitor&logo=windows&theme=orange&align=center&mode=dark" />
    <img alt="Waller — one wallpaper workspace for every monitor" src="https://shieldcn.dev/header/document.svg?title=Waller&subtitle=One+wallpaper+workspace+for+every+monitor&logo=windows&theme=orange&align=center&mode=light" />
  </picture>
</p>

<p align="center">
  <a href="https://github.com/gvastethecreator/waller/actions/workflows/ci.yml"><img alt="CI status" src="https://shieldcn.dev/github/ci/gvastethecreator/waller.svg?workflow=ci&branch=main&variant=secondary&size=xs" /></a>
  <a href="https://gvastethecreator.github.io/waller/"><img alt="Project site" src="https://shieldcn.dev/badge/site-pages-c4512d.svg?logo=githubpages&variant=branded&size=xs" /></a>
  <a href="https://dotnet.microsoft.com/"><img alt=".NET 10" src="https://shieldcn.dev/badge/.NET-10-512bd4.svg?logo=dotnet&variant=branded&size=xs" /></a>
  <a href="https://github.com/gvastethecreator/waller/stargazers"><img alt="GitHub stars" src="https://shieldcn.dev/github/stars/gvastethecreator/waller.svg?variant=secondary&size=xs" /></a>
  <a href="LICENSE"><img alt="GPL-3.0 license" src="https://shieldcn.dev/github/license/gvastethecreator/waller.svg?variant=secondary&size=xs" /></a>
</p>

Waller is a native Windows wallpaper manager for multi-monitor setups. The product is the WinUI 3 application under `native/`, built with C# and .NET 10.

It keeps one editable **Active Session**, lets every **Monitor** use its own **Wallpaper Source** and placement, saves reusable local **Presets**, and applies rendered wallpapers through Windows `IDesktopWallpaper`.

## Current product

- Detects connected monitors and their current wallpapers.
- Supports local images, rotating image folders, solid colors, and empty assignments.
- Supports Fill, Fit, Stretch, Center, Tile, and Span placement. Span stretches one image across every monitor set to Span.
- Drag an image or a folder from Explorer onto a monitor to use it.
- Previews each monitor in its real desktop position, rendered by the same code as Apply, with the Windows display scale.
- Rotates a folder per monitor on its own schedule (1 minute to 1 day).
- Applies one monitor (Apply this monitor) or all of them. On a solid-color desktop, the other monitors keep their color instead of the Windows theme picture.
- Colors each monitor's status: applied, pending, missing source or error, unchanged.
- Current setup and Refresh drop unapplied edits after asking.
- Saves, loads, renames, duplicates, and deletes local Presets.
- Restore previous puts back the wallpapers that were on screen before the last Apply.
- Starts with Windows (More > Start with Windows) and keeps rotating from the notification area.
- Renders one shell-readable PNG per monitor before Apply.
- Reports Apply progress and supports cancellation.
- Provides an English UI, light/dark themes, keyboard access, and packaged launch diagnostics.
- Keeps Save and Apply independent: Save persists a Preset; Apply changes Windows.

[Project site](https://gvastethecreator.github.io/waller/) · [Latest release](https://github.com/gvastethecreator/waller/releases/latest) · [Source and issues](https://github.com/gvastethecreator/waller)

## Product tour

These captures use an isolated proof package with three fictional monitors and an original matte wallpaper generated for the demo. The app never changed the real desktop or read personal presets.

| Monitor workspace | English settings |
| --- | --- |
| <img src="docs/assets/screenshots/monitor-workspace.png" alt="Waller workspace with three fictional monitors and per-monitor wallpaper controls" /> | <img src="docs/assets/screenshots/english-settings.png" alt="Waller English-only Settings modal with theme and cache controls" /> |
| **Preset manager** | **Save a preset** |
| <img src="docs/assets/screenshots/preset-manager.png" alt="Waller Manage Presets modal over the monitor workspace" /> | <img src="docs/assets/screenshots/save-preset.png" alt="Waller Save as modal for naming a local wallpaper preset" /> |

See [capture provenance](docs/assets/screenshots/README.md) for the isolation boundary and example-art source.

## Install

Download the assets from the [latest release](https://github.com/gvastethecreator/waller/releases/latest):

- **`Waller-<version>-Setup-x64.exe`**: per-user installer. It needs no administrator rights and installs to `%LOCALAPPDATA%\Programs\Waller`.
- **`Waller-<version>-portable-x64.zip`**: extract it anywhere and run `Waller.exe`. Nothing is installed.

Both need Windows 10 version 1809 or newer on x64. They carry .NET and the Windows App SDK (without its AI, ML, Search, and Widgets parts, which Waller does not use), so nothing else is installed.

The installer and `Waller.exe` are **unsigned**. Windows SmartScreen may show "Windows protected your PC": select **More info**, then **Run anyway**. To check the download, compare its SHA-256 hash with `SHA256SUMS.txt` from the same release:

```powershell
Get-FileHash .\Waller-<version>-Setup-x64.exe -Algorithm SHA256
```

**Uninstall:** Settings > Apps > Installed apps > Waller > Uninstall. This also removes the Start with Windows entry. For the portable zip, turn off More > Start with Windows, quit Waller from its notification-area icon, and delete the folder. Presets and settings stay in `%LOCALAPPDATA%\Waller`; rendered wallpapers stay in `%USERPROFILE%\.waller
endered`. Delete those folders to remove all Waller data.

**Rotation and the tray:** while a monitor rotates a folder, closing the window keeps Waller running in the notification area. Select the icon to open Waller, or right-click it and select **Quit**. When Waller starts with Windows, it opens in the tray and resumes the last preset if that preset rotates a folder.

To build both assets, run `powershell -ExecutionPolicy Bypass -File .\scripts\Invoke-Native.ps1 -Task Installer`. They are written to `nativertifacts\installer\`; the installer needs [Inno Setup 6](https://jrsoftware.org/isinfo.php).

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
- .NET SDK `10.0.302` or a compatible patch selected by [`global.json`](./global.json)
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
