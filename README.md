<p align="center">
  <img src="docs/banner.png" alt="KillAny — silent AnyDesk kill switch for Windows" width="100%">
</p>

<p align="center">
  <a href="https://github.com/crabbycrabb1111/anykill/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/crabbycrabb1111/anykill?color=ff3b3b&label=release"></a>
  <a href="https://github.com/crabbycrabb1111/anykill/actions/workflows/build.yml"><img alt="Build status" src="https://github.com/crabbycrabb1111/anykill/actions/workflows/build.yml/badge.svg"></a>
  <a href="https://github.com/crabbycrabb1111/anykill/releases"><img alt="Downloads" src="https://img.shields.io/github/downloads/crabbycrabb1111/anykill/total?color=ff3b3b"></a>
  <img alt="Windows 10/11" src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-0078D6?logo=windows&logoColor=white">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white">
  <img alt="MIT License" src="https://img.shields.io/badge/license-MIT-22c55e">
</p>

<p align="center">
  <strong>One hotkey. Fullscreen takeover. AnyDesk is gone.</strong><br>
  A local Windows utility that plays a short SFX + fullscreen clip, then kills AnyDesk processes and stops its service.
</p>

<p align="center">
  <a href="https://anykill-site.netlify.app/"><strong>Website</strong></a> — interactive field guide, sequence preview, and downloads. Source in <code>site/</code>.
</p>

> **Use only on machines you own or administer.** KillAny is a local process/service utility, not a remote-access backdoor. It does not connect to the network, install a kernel driver, or persist across reboots.

## Demo

<p align="center">
  <img src="docs/preview.gif" alt="KillAny fullscreen sequence" width="720">
</p>

## Why KillAny?

Remote support is useful — until a session stays open longer than you want. KillAny gives you a single, deliberate exit: a loud visual takeover, a short stock SFX, and a clean kill of AnyDesk on your own machine.

- **Silent by default** — no window, tray icon, or taskbar button on startup.
- **One global hotkey** — works regardless of which app has focus.
- **Fullscreen takeover** — covers every monitor, stays on top, and blocks input while it runs.
- **Audio-timed** — the SFX decides when the sequence ends; the video follows it.
- **Actually cleans up** — kills AnyDesk processes, stops its service, then sweeps again.
- **Configurable media** — swap the stock MP3/MP4 for your own files in `settings.json`.
- **Auditable** — full C#/WPF source ships with every release.

## How it works

1. Press **Ctrl+Alt+K**.
2. `anykillersfx.mp3` starts and `antiany.mp4` opens fullscreen.
3. When the sound ends, the video stops and the last frame is held for about 0.9 seconds.
4. AnyDesk processes are killed, its service is stopped, and the process list is swept again.
5. The overlay closes and KillAny waits for the next trigger.

The program runs elevated (UAC) and enables `SeDebugPrivilege` at startup. It does not install a driver or modify the kernel.

## Download

| Build | Size | Requirements |
|---|---:|---|
| **Portable** (recommended) | ~55 MB | None — .NET runtime is bundled |
| **Lite** | ~2 MB | [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) |

Get the latest packages from the [Releases page](https://github.com/crabbycrabb1111/anykill/releases/latest):

- `KillAny-portable.zip` — self-contained, runs on a clean Windows machine.
- `KillAny-lite.zip` — small framework-dependent build.

Both packages include the full source in `source\`. Keep `KillAny.exe`, `settings.json`, and the `assets\` folder together.

## Quick start

1. Download and extract the zip.
2. Run `KillAny.exe` and approve the UAC prompt.
3. Press **Ctrl+Alt+K** when you want to end the AnyDesk session.
4. To exit KillAny completely, press **Ctrl+Alt+Shift+Q**.
5. If the exit hotkey does not work, use Task Manager → `KillAny.exe` → **End task**.

> Pressing **Ctrl+Alt+Shift+Q** while the sequence is playing cancels the presentation and closes KillAny. AnyDesk is left untouched in that case. On a normal finish, the video stops and AnyDesk is killed.

## Hotkeys

| Action | Default |
|---|---|
| Trigger the sequence | `Ctrl+Alt+K` |
| Exit KillAny | `Ctrl+Alt+Shift+Q` |

Change them in `settings.json`. Examples: `Ctrl+Shift+K`, `F9`, `Alt+F8`.

## Configuration

`settings.json` sits next to `KillAny.exe`:

```json
{
  "hotkey": "Ctrl+Alt+K",
  "exitHotkey": "Ctrl+Alt+Shift+Q",
  "sound": "assets/anykillersfx.mp3",
  "video": "assets/antiany.mp4",
  "volume": 100,
  "muteVideo": true,
  "allMonitors": true,
  "log": true
}
```

| Key | Description |
|---|---|
| `hotkey` | Global trigger hotkey. |
| `exitHotkey` | Global exit hotkey. |
| `sound` | SFX path, relative to the executable or absolute. |
| `video` | Video path, relative to the executable or absolute. |
| `volume` | SFX volume, 0–100. |
| `muteVideo` | `true` mutes the video's own audio; `false` mixes it with the SFX. |
| `allMonitors` | `true` covers the whole virtual desktop. |
| `log` | `true` writes `%LOCALAPPDATA%\KillAny\killany.log`. |

### Timing rule

The **sound duration is the master timer**. The video plays until the sound ends:

- Video shorter than the sound → it loops.
- Video longer than the sound → it is cut when the sound ends.
- Sound missing → the video's own duration becomes the timer.
- Video missing → a black screen is shown while the sound plays.
- Both missing → AnyDesk is killed immediately.

## Default media

The included defaults are original, project-generated assets — **not third-party footage**:

| File | Details |
|---|---|
| `assets/antiany.mp4` | 1280×720, 8.3 s, H.264, silent |
| `assets/anykillersfx.mp3` | 7.6 s, original synthesized SFX |

The two durations are matched, so the full clip plays and the kill lands on the final card. Replace either file and update `settings.json` if you want your own media. If you replace the SFX, its duration becomes the new sequence length.

## Build from source

Requirements: Windows 10/11 and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
dotnet build KillAny.csproj -c Release
```

Small framework-dependent single file:

```powershell
dotnet publish KillAny.csproj -c Release -p:PublishSingleFile=true `
  -p:SelfContained=false -o dist
```

Portable self-contained single file:

```powershell
dotnet publish KillAny.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o dist-standalone
```

The publish target automatically adds the complete source to `dist\source\` and `dist-standalone\source\`.

## Safety and limitations

- **Windows only.** Built with C#/WPF on `net10.0-windows`.
- **Administrator required.** Needed to stop the AnyDesk service and terminate elevated processes.
- **No kernel driver.** No rootkit, no bootkit, no driver installation.
- **No persistence.** It does not add itself to startup, scheduled tasks, or services.
- **No network access.** It never phones home.
- **Still killable.** Task Manager can end it — that is a deliberate safety boundary.
- **Unsigned binaries.** SmartScreen or antivirus heuristics may warn. The full source is included so you can inspect and rebuild it yourself.
- **AnyDesk only.** Other remote-access tools are not targeted.

KillAny is not designed to bypass security products, hide from administrators, or survive removal. Use it only where you have permission.

## FAQ

**Is this malware?**  
No. It is a local utility that terminates a specific remote-access program on your own machine. It has no network code, no persistence, and no kernel component. The complete source is in the repository and inside every release package.

**Why does it need administrator rights?**  
Stopping the AnyDesk service and terminating processes owned by other users requires elevation.

**The video ends before the clip finishes. Why?**  
The SFX is the timer. Make the MP3 at least as long as the video, or replace it with a longer track.

**Can I use my own video and sound?**  
Yes. Put them anywhere and point `sound` / `video` in `settings.json` at them.

**Does it start with Windows?**  
No. Add a shortcut to your Startup folder yourself if you want that.

**Why is there no tray icon?**  
KillAny is intentionally invisible until triggered. Use `Ctrl+Alt+Shift+Q` or Task Manager to exit.

## Contributing

Issues and pull requests are welcome. Please read [CONTRIBUTING.md](CONTRIBUTING.md) first. For security reports, use [SECURITY.md](SECURITY.md) — not a public issue.

## License

MIT — see [LICENSE](LICENSE).

Default media assets are original works generated for this project and are covered by the same license.
