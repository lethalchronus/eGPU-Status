<img width="330" height="428" alt="{11F08A9F-F3B2-4703-9EE5-D7BF63659779}" src="https://github.com/user-attachments/assets/49174d9f-5654-4440-b67b-ac22873e244e" /># eGPU Status

A small Windows tray app for people who run an external NVIDIA GPU. It shows what the card is doing, lets you eject it without hunting through Windows menus, and lets you choose which apps use it.

Current version: **1.2.2 (Stable)**

<!-- Add a screenshot of the stats panel here:
![Stats panel](docs/stats-panel.png)
-->

<img width="330" height="428" alt="{11F08A9F-F3B2-4703-9EE5-D7BF63659779}" src="https://github.com/user-attachments/assets/df638bd1-fbab-4942-8f01-4ebb6c6c167f" />

<img width="291" height="282" alt="{9E5AC117-CF5C-4342-9232-3EF98248C476}" src="https://github.com/user-attachments/assets/e5dea590-79a7-4c0c-a71b-268191c7ce6d" />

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

The easiest way is to grab `eGPU-Status.exe` from the [Releases](../../releases) page.

To build it yourself, put `eGPU-Status.cs`, `build.bat` and `egpu-status.ico` in one folder and run `build.bat`. It uses the C# compiler that is already part of Windows, so there is nothing to install.

## Using it

Left-click the tray icon for the stats panel. Right-click for the menu:

| Item | What it does |
| --- | --- |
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
| --- | --- | --- |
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
