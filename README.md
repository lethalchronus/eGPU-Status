<div align="center">

# eGPU Status

**A small Windows tray app for people who run an external NVIDIA GPU.**
See what the card is doing, eject it safely, and choose which apps use it.

<img width="1500" height="4428" alt="image" src="https://github.com/user-attachments/assets/618f3f35-d8f8-4f84-910c-f9dee9e14816" />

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

</div>

<!-- Screenshots: these two are from an older version. Replace them with new ones of v1.7.9 (right-click menu and the left-click readings panel). -->
<img width="528" height="654" alt="Readings panel" src="https://github.com/user-attachments/assets/7ea95918-8531-4c7e-85f5-5ee89756cd3d" /> <img width="465" height="468" alt="Right-click menu" src="https://github.com/user-attachments/assets/d192306c-7335-40d7-8582-c481f2ac5b1c" />

---

## What it does

- Shows the eGPU's name, temperature, fan speed, load, power draw and VRAM use, both in the tray and in a panel that opens when you left-click the icon.
- Ejects the eGPU safely. It lists the apps still using the card and offers **Close and eject** (it never force-closes anything). If your only screen is plugged into the eGPU, it tells you before the screen goes dark.
- Sets the Windows graphics preference per app: eGPU, iGPU, or let Windows decide. Choose an app from **Apps and GPU** and pick from the pop-up.
- Turns Windows **Game Mode** on or off from the menu.
- Switches **Resizable BAR** off for games, or back to NVIDIA's own setting, straight through the NVIDIA driver. No other tool is needed.
- Notices plug and unplug straight away, and has a Refresh item that rescans hardware if Windows is slow to pick the card up.
- Checks GitHub once a day for a new version and can update itself, checking the download's checksum first. You can turn this off.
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
- Administrator rights for hardware scans, and for changing Resizable BAR

## Download or build

**Download:** grab `eGPU-Status.exe` from the [Releases](https://github.com/lethalchronus/eGPU-Status/releases) page. If you are on v1.2.2 or older, download it once by hand; from then on the app can update itself.

**Build it yourself:** put `eGPU-Status.cs`, `build.bat` and `egpu-status.ico` in one folder and run `build.bat`. It uses the C# compiler that is already part of Windows, so there is nothing to install.

## Using it

Left-click the tray icon for the readings panel. Right-click for the menu:

| Item | What it does |
|---|---|
| Eject eGPU | Stops the card so you can unplug it. Lists apps still using it first. |
| Refresh | Rescans hardware and rechecks the eGPU (needs administrator) |
| Apps and GPU | Lists open apps; click one to set its GPU preference |
| Game Mode | Turns Windows Game Mode on or off |
| Resizable BAR | Off, or NVIDIA's driver default. Shown only for cards that support it and drivers that offer it. Needs administrator. |
| NVIDIA Profile Inspector | Opens it, and offers to download it if it is missing (optional) |
| Settings | Start with Windows, Always run as administrator, update speeds, daily update check, log file, About |
| Check for updates | Looks for a newer version on GitHub |
| Support item | Optional. Opens the Ko-fi page. The wording changes every time you open the menu. |
| Exit | Closes the app |

If you move the exe, open **Settings** and use **Fix** next to **Start with Windows** so the startup task points at the new location.

### About the Windows graphics preference

The per-app choice is Windows' own setting (Settings > System > Display > Graphics). Two things to know:

- Windows applies a changed choice **when the app next starts**, so the app has to be restarted.
- **Some apps ignore it.** Games in particular can pick their own GPU, and nothing in this app can force them. If an app does not follow the choice, check the app's own graphics settings.

Since Windows 10 version 2004, Windows' per-app choice also takes priority over the NVIDIA Control Panel's "Preferred graphics processor" for that app.

### About Resizable BAR

The Resizable BAR item changes only the `rBAR - Enable` setting in the NVIDIA driver's profiles. It never changes the BIOS or the card, and choosing **Driver default** puts NVIDIA's own setting back. It reads the value back after each change and warns you if it did not stick. It is shown only for GeForce RTX 30 series and newer and RTX A / PRO / Ada / Blackwell cards, and only when the driver has the setting.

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
| `ProfileInspectorPath` | empty | Use a copy of NVIDIA Profile Inspector kept somewhere else |
| `ProfileInspectorPreRelease` | `false` | When downloading Profile Inspector, highlight Pre-release instead of Stable |

The update speeds you pick in Settings are remembered in `pollspeed.txt` and `idlepollspeed.txt`.

## What it changes on your PC

Only what you choose, and all of it can be undone:

- Windows' per-app graphics preference (set from **Apps and GPU**)
- Windows Game Mode (current user)
- The NVIDIA driver's Resizable BAR profile setting (**Driver default** undoes it)
- A startup task, if you turn on **Start with Windows** or **Always run as administrator**

The BIOS and the card are never changed.

## Notes

- The log is capped at about 200 KB and rotates to `log.old.txt`. It contains your PC model and file paths, so check it before posting it anywhere.
- Windows SmartScreen may warn about an unsigned exe. Each release lists the file's SHA-256 so you can verify your download with `Get-FileHash .\eGPU-Status.exe`.
- Internet use is GitHub only: the update check and, if you choose, the Profile Inspector download. The support item opens ko-fi.com in your browser.
- The version number lives in one place, the `AppInfo` class at the top of `eGPU-Status.cs`.

## Credits and disclaimer

- eGPU Status is a free, independent project. It is not made, endorsed or sponsored by NVIDIA, Microsoft, Intel, AMD or any PC or eGPU maker. NVIDIA, GeForce, Windows, Thunderbolt and other names belong to their owners and are used only to say what the app works with.
- [NVIDIA Profile Inspector](https://github.com/Orbmu2k/nvidiaProfileInspector) by Orbmu2k (MIT license) is a separate tool. It is not included; the app only opens it, or downloads it from GitHub after you confirm.
- Readings and the Resizable BAR switch use NVML and NVAPI (`nvml.dll`, `nvapi64.dll`), which come with the NVIDIA driver. No NVIDIA code is included or redistributed.
- Icons come from Windows' own Segoe MDL2 Assets font, used from Windows and not included.
- Provided as is, without any warranty. Use it at your own risk, and save your work before ejecting.

## Stable and experimental

This repository is the Stable line. It aims to stay predictable, so changes are kept small and unrelated code is left alone. Features that are still being tried live in a separate experimental build.

## Community and support

Questions, bug reports or ideas? Join the Discord:

[![Discord](https://img.shields.io/badge/Discord-Join%20the%20server-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.gg/tTUCbmvF8a)

You can also open an [issue](https://github.com/lethalchronus/eGPU-Status/issues) on GitHub. If you attach `log.txt`, check it first, since it contains your PC model and file paths.

If the app is useful to you, you can [buy me a coffee](https://ko-fi.com/payaso13th). It is entirely optional.
