<div align="center">

# eGPU Status

**A small Windows tray app for people who run an external NVIDIA GPU.**
See what the card is doing, eject it safely, and choose which apps use it.

[![Buy me a coffee](https://img.shields.io/badge/☕_Buy_me_a_coffee-Ko--fi-FF5E5B?style=for-the-badge&logo=ko-fi&logoColor=white&labelColor=29abe0)](https://ko-fi.com/payaso13th)

[![release](https://img.shields.io/github/v/release/lethalchronus/eGPU-Status?style=flat-square)](https://github.com/lethalchronus/eGPU-Status/releases)
[![downloads](https://img.shields.io/github/downloads/lethalchronus/eGPU-Status/total?style=flat-square)](https://github.com/lethalchronus/eGPU-Status/releases)
[![stars](https://img.shields.io/github/stars/lethalchronus/eGPU-Status?style=flat-square)](https://github.com/lethalchronus/eGPU-Status/stargazers)
[![last commit](https://img.shields.io/github/last-commit/lethalchronus/eGPU-Status?style=flat-square)](https://github.com/lethalchronus/eGPU-Status/commits/main)
![platform](https://img.shields.io/badge/platform-Windows-0078D4?style=flat-square&logo=windows&logoColor=white)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.x-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![NVIDIA](https://img.shields.io/badge/GPU-NVIDIA-76B900?style=flat-square&logo=nvidia&logoColor=white)
[![Discord](https://img.shields.io/badge/Discord-Join-5865F2?style=flat-square&logo=discord&logoColor=white)](https://discord.gg/tTUCbmvF8a)

[![Download](https://img.shields.io/badge/Download-eGPU--Status.exe-2ea44f?style=for-the-badge&logo=github&logoColor=white)](https://github.com/lethalchronus/eGPU-Status/releases)
[![Join our Discord](https://img.shields.io/badge/Discord-Join%20the%20community-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.gg/tTUCbmvF8a)

<!-- Paste your two screenshot lines from the current README here -->

</div>

<img width="528" height="654" alt="{5873B3A9-30AC-4C7F-8679-1AB2E90E12E6}" src="https://github.com/user-attachments/assets/7ea95918-8531-4c7e-85f5-5ee89756cd3d" />

<img width="465" height="468" alt="{5CBED5B9-E1D0-4A59-B589-3E37E1DB8828}" src="https://github.com/user-attachments/assets/d192306c-7335-40d7-8582-c481f2ac5b1c" />

---

## What it does

- Shows the eGPU's name, temperature, fan speed, load, power draw and VRAM use, both in the tray and in a panel that opens when you left-click the icon.
- Ejects the eGPU safely. If your only screen is plugged into the eGPU, it tells you before the screen goes dark.
- Sets the Windows graphics preference per app: eGPU, iGPU, or let Windows decide. Choose an app from the **Apps and GPU** menu and pick from the pop-up.
- Notices plug and unplug straight away, and has a Refresh item that rescans hardware if Windows is slow to pick the card up.
- Writes a short `log.txt` next to the exe. Each start begins with a self-check of your setup, which makes problems much easier to track down.

## What it is for

An **external NVIDIA GPU** connected over **USB4 or Thunderbolt 3, 4 or 5**, on an Intel or AMD laptop or handheld. OCuLink also works, as long as Windows treats the card as external.

Things it deliberately does not do:

- It ignores NVIDIA GPUs that are built into the PC. A laptop's own RTX card is not an eGPU, and the app will not show it as one.
- It does not support AMD or Intel eGPUs. The readings come from the NVIDIA driver.

To decide whether a card is external, the app asks Windows whether the port or devices around it are marked removable, which is the same flag behind "Safely Remove Hardware". If a genuine eGPU is not recognised (some OCuLink setups), add `ExternalOnly=false` to `config.ini` and it will fall back to using the first NVIDIA GPU.

Developed and tested on an ROG Xbox Ally X with an RTX 5050 over USB4.

## Requirements

- 64-bit Windows (written on Windows 11)
- NVIDIA driver installed
- .NET Framework 4.x, which ships with Windows
- Administrator rights for hardware scans and eject

## Download or build

**Download:** grab `eGPU-Status.exe` from the [Releases](https://github.com/lethalchronus/eGPU-Status/releases) page.

**Build it yourself:** put `eGPU-Status.cs`, `build.bat` and `egpu-status.ico` in one folder and run `build.bat`. It uses the C# compiler that is already part of Windows, so there is nothing to install.

## Using it

Left-click the tray icon for the stats panel. Right-click for the menu:

| Item | What it does |
|---|---|
| Refresh | Rescans hardware and rechecks the eGPU |
| Eject eGPU | Stops the card so you can unplug it |
| NVIDIA Profile Inspector | Opens it, and offers to download it if it is missing |
| Apps and GPU | Lists open apps; click one to set its GPU preference |
| Update speed | How often it polls while connected and while no eGPU is present |
| Open log | Opens `log.txt` |
| Start with Windows | Adds or removes a startup task |

If you move the exe, switch **Start with Windows** off and on again so the task points at the new location.

## Settings

Everything works without a config file. To change defaults, create `config.ini` next to the exe with `Key=Value` lines:

| Key | Default | Meaning |
|---|---|---|
| `PollSeconds` | `5` | Seconds between checks while the eGPU is connected |
| `DisconnectedPollSeconds` | `60` | Seconds between checks while no eGPU is present. Plug-in is detected instantly either way. |
| `ConfirmEject` | `true` | Ask before ejecting |
| `ExternalOnly` | `true` | Only count a GPU that Windows treats as external |
| `EjectDevicePattern` | empty | Pick the eject target by name if automatic detection chooses wrong |
| `Logging` | `true` | Write `log.txt` |

The update speeds you pick in the tray menu are remembered in `pollspeed.txt` and `idlepollspeed.txt`.

## Notes

- The log is capped at about 200 KB and rotates to `log.old.txt`. It contains your PC model and file paths, so check it before posting it anywhere.
- Windows SmartScreen may warn about an unsigned exe. Each release lists the file's SHA-256 so you can verify your download with `Get-FileHash .\eGPU-Status.exe`.
- The version number lives in one place, the `AppInfo` class at the top of `eGPU-Status.cs`.

## Stable and experimental

This repository is the Stable line. It aims to stay predictable, so changes are kept small and unrelated code is left alone. Features that are still being tried live in a separate experimental build.

## Community and support

Questions, bug reports or ideas? Join the Discord:

[![Discord](https://img.shields.io/badge/Discord-Join%20the%20server-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.gg/tTUCbmvF8a)

You can also open an [issue](https://github.com/lethalchronus/eGPU-Status/issues) on GitHub. If you attach `log.txt`, check it first, since it contains your PC model and file paths.
