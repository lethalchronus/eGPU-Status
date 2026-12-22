<div align="center">

https://github.com/user-attachments/assets/f17ff7da-84b5-4fb0-bc0f-8427e2425124

# eGPU Status

**A small Windows tray app for people who run an external NVIDIA GPU.**
See what the card is doing, eject it safely, choose which apps use it, keep the connection awake, and control it all from an in-game overlay by touch, keyboard or controller.

[![Buy me a coffee](https://img.shields.io/badge/☕_Buy_me_a_coffee-Ko--fi-FF5E5B?style=for-the-badge&logo=ko-fi&logoColor=white&labelColor=29abe0)](https://ko-fi.com/payaso13th)

[![release](https://img.shields.io/github/v/release/lethalchronus/eGPU-Status?style=flat-square)](https://github.com/lethalchronus/eGPU-Status/releases)
[![downloads](https://img.shields.io/github/downloads/lethalchronus/eGPU-Status/total?style=flat-square)](https://github.com/lethalchronus/eGPU-Status/releases)
[![stars](https://img.shields.io/github/stars/lethalchronus/eGPU-Status?style=flat-square)](https://github.com/lethalchronus/eGPU-Status/stargazers)
[![last commit](https://img.shields.io/github/last-commit/lethalchronus/eGPU-Status?style=flat-square)](https://github.com/lethalchronus/eGPU-Status/commits/main)
![platform](https://img.shields.io/badge/platform-Windows-0078D4?style=flat-square&logo=windows&logoColor=white)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.x-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![NVIDIA](https://img.shields.io/badge/GPU-NVIDIA-76B900?style=flat-square&logo=nvidia&logoColor=white)
[![Discord](https://img.shields.io/badge/Discord-Join-5865F2?style=flat-square&logo=discord&logoColor=white)](https://discord.gg/DgfnGBkjCu)

[![Download](https://img.shields.io/badge/Download-eGPU--Status.exe-2ea44f?style=for-the-badge&logo=github&logoColor=white)](https://github.com/lethalchronus/eGPU-Status/releases)
[![Join our Discord](https://img.shields.io/badge/Discord-Join%20the%20community-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.gg/DgfnGBkjCu)

<img width="2160" height="10604" alt="egpu-status-showcase-v1 21 24-2160w" src="https://github.com/user-attachments/assets/6e7d197b-0b3a-4bab-a6d7-42b99c0d0d66" />

</div>

---

It was **built with AI assistance**. I guided the design, tested it on my own ROG Xbox Ally X with an RTX 5050 and decided what stays. If you find anything sloppy, unsafe or wrong, please open an [issue](https://github.com/lethalchronus/eGPU-Status/issues) or tell me on [Discord](https://discord.gg/DgfnGBkjCu).

## What it does

- Shows the eGPU's name, temperature, fan speed, load, power draw and VRAM use, both in the tray and in a panel that opens when you left-click the icon.
- Ejects the eGPU safely. It lists the apps still using the card and offers **Close and eject** (it never force-closes anything). If your only screen is plugged into the eGPU, it tells you before the screen goes dark.
- Sets the Windows graphics preference per app: eGPU, iGPU, or let Windows decide. Choose an app from **Apps and GPU** and pick from the pop-up.
- Shows an optional **in-game overlay**: FPS, 1% low FPS, a frame-time graph and CPU, iGPU and eGPU readings. It also counts the frames **Lossless Scaling** puts on screen. It is off until you switch it on.
- Has a **Controls panel** beside the overlay with big rows for touch, mouse, keyboard and controller: Game Mode, Resizable BAR, GPU Power Mode, the power settings, Eject, Apps and GPU, and Settings. Handy on a handheld or in Xbox full screen mode.
- Lets you set the overlay's **keyboard and controller shortcuts** from inside the overlay (default Ctrl + Alt + Shift + E, and View + X on a fresh install).
- Turns Windows **Game Mode** on or off from the menu.
- Switches **Resizable BAR** off for games, or back to NVIDIA's own setting, straight through the NVIDIA driver. No other tool is needed.
- **Power Management** in one place: NVIDIA's **GPU Power Mode**, Windows' **Link State Power** and **USB Selective Suspend**, and **Restore Windows defaults** to undo it all.
- Notices plug and unplug straight away, and has a Refresh item that rescans hardware if Windows is slow to pick the card up.
- **Start with Windows** also works in **Xbox full screen mode**.
- Checks GitHub once a day for a new version and can update itself, checking the download's checksum first. You can turn this off.
- Writes a short `log.txt` next to the exe. Each start begins with a self-check of your setup, which makes problems much easier to track down.

## What it is for

An **external NVIDIA GPU** connected over **USB4 or Thunderbolt 3, 4 or 5**, on an Intel or AMD laptop or handheld. OCuLink also works, as long as Windows treats the card as external.

Things it deliberately does not do:

- It ignores NVIDIA GPUs that are built into the PC. A laptop's own RTX card is not an eGPU, and the app will not show it as one.
- It does not support AMD or Intel eGPUs. The readings come from the NVIDIA driver.

To decide whether a card is external, the app asks Windows whether the port or devices around it are marked removable, which is the same flag behind "Safely Remove Hardware". If a genuine eGPU is not recognised (some OCuLink setups), add `ExternalOnly=false` to `config.ini` and it will fall back to using the first NVIDIA GPU.

Developed on an ROG Xbox Ally X with an RTX 5050 over USB4.

## Requirements

- 64-bit Windows (written on Windows 11)
- NVIDIA driver installed
- .NET Framework 4.x, which ships with Windows
- Administrator rights for hardware scans, Resizable BAR, GPU Power Mode, the overlay's FPS counter, and showing the power settings in Power Options. Turn on **Always run as administrator** in Settings if you want these every time.

## Download or build

**Download:** grab `eGPU-Status.exe` from the [Releases](https://github.com/lethalchronus/eGPU-Status/releases) page. If you are on v1.3.1 or older (before the updater), download it once by hand; from then on the app can update itself.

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
| Overlay | Switches the in-game overlay on or off. Options are in Settings and in the Controls panel. |
| **Power Management** | Opens the four items below |
| &nbsp;&nbsp;&nbsp;GPU Power Mode | Default / Optimal power / Adaptive / Maximum performance, in the NVIDIA driver. Needs administrator. |
| &nbsp;&nbsp;&nbsp;Link State Power | Off, or back to what it was, for the current power plan |
| &nbsp;&nbsp;&nbsp;USB Selective Suspend | Off, or back to what it was, for the current power plan |
| &nbsp;&nbsp;&nbsp;Restore Windows defaults | Asks first, then undoes what the app changed or resets to Windows' own values |
| Settings | Start with Windows, Always run as administrator, daily update check, overlay and Controls panel options, update speeds, and the Log file and About buttons |
| Check for updates | Looks for a newer version on GitHub |
| Support item | Optional. Opens the Ko-fi page. The wording changes every time you open the menu. |
| Exit | Closes the app |

If you move the exe, open **Settings** and use **Fix** next to **Start with Windows** so the startup task points at the new location.

### About the Windows graphics preference

The per-app choice is Windows' own setting (Settings > System > Display > Graphics). Two things to know:

- Windows applies a changed choice **when the app next starts**, so the app has to be restarted.
- **Some apps ignore it.** Games in particular can pick their own GPU, and nothing in this app can force them. If an app does not follow the choice, check the app's own graphics settings.

Since Windows 10 version 2004, Windows' per-app choice also takes priority over the NVIDIA Control Panel's "Preferred graphics processor" for that app.

### About the overlay

The overlay is a click-through box that never takes focus. It is drawn in a corner of the screen of the game that has focus.

- **Top:** the game's FPS, 1% low FPS and a frame-time graph (the last 120 frames). On a laptop or handheld the battery level and charge or discharge watts sit beside the 1% low.
- **Below:** one block each for CPU, iGPU and eGPU with usage, temperature, watts and memory. The CPU watts are the chip's package power minus the iGPU's, so CPU plus iGPU adds up to the package. Any other discrete GPU (AMD Radeon, Intel Arc) gets its own block from Windows counters. A block or column is left out when the PC cannot report it, so nothing shows made-up numbers.
- **Needs administrator for FPS.** Without it the FPS and graph show `--` and the other readings still work.
- **Lossless Scaling:** while it runs, the frames it puts on the screen are counted next to the game's own. When frame generation is clearly on (its output is more than 25 % above the game's rate), the big number is what reaches your screen and is marked **FPS FG**, and a **GAME FPS** row shows the game's own rate. The 1% low and the graph stay the game's. Frame generation built into a game (DLSS, FSR) is not told apart.
- **Never counted as a game:** NVIDIA Profile Inspector, the Snipping Tool host, NVIDIA Control Panel and app, MSI Afterburner, RTSS, HWiNFO and GPU-Z.
- **Off until you switch it on**, from the menu, from Settings or with a shortcut. While it is off or hidden it reads nothing.
- Settings > Overlay lets you choose Only in games, the corner, the size (50 to 150 %), how see-through the background is (Solid, 25, 50 or 75 %) and the colour.

### About the Controls panel

A slim arrow tab sits against the side of the overlay. Tap or click it, or switch the overlay **on** with its shortcut, and the panel opens beside the overlay.

- **What is in it:** Game Mode, Resizable BAR (greyed out, with the reason, when the card or driver cannot use it), GPU Power Mode, Link State Power, USB Selective Suspend, Eject, Apps and GPU, and More (Settings, Overlay, Refresh, NVIDIA Profile Inspector, Restore Windows defaults). Each row does exactly what the same right-click menu item does, with the same checks, saved earlier values and read-backs.
- **Questions** (Eject, Restore Windows defaults, the app graphics choice, the Profile Inspector download, Restart as administrator) appear as a card inside the panel, in the middle of the screen. A card nobody answers is dismissed as Cancel after 30 seconds.
- **Controller:** D-pad or left stick up and down, **A** to choose, **B** to go back. **Keyboard:** arrow keys, Enter and Esc. **Touch and mouse:** tap or click a row.
- **Auto-hide:** a panel opened by the overlay shortcut folds by itself after 3, 2 or 1 seconds if nobody touches it. The first tap or button press keeps it open until you close it. A panel opened by tapping the tab stays open the same way.
- **Focus:** while it is open the panel takes the focus, so the Xbox app and most games stop reacting to the same buttons. The app can only *read* a controller, not hide it, so a game that reads the pad even when it is not in front may still see your presses. Touch always works, and you can also open the panel while the game is paused.
- Options are in Settings > Controls panel: **Controls tab** (on or off), **Hotkey opens Controls**, **Vibrate on switch-on** (a short buzz in connected controllers when the overlay turns on, off by default) and **Auto-hide**.

### About the overlay shortcuts

- **Keyboard:** the default is **Ctrl + Alt + Shift + E**. Change it in the Settings window (**Change hotkey**) or record a new one in the Controls panel (Settings > Overlay > **Keyboard**): press Ctrl, Alt and/or Shift with a key. Windows-key shortcuts are refused.
- **Controller:** a fresh install starts with **View + X**. In the Controls panel (Settings > Overlay > **Controller**) pick a ready-made combination (LB + RB + View, LB + RB + Menu, L3 + R3, View + Menu) or **Record your own**: hold two to four buttons (LT and RT can be included), let go, and it is saved. B alone cancels. The shortcut is also read in the background, so it works in Xbox full screen mode while the Xbox app or a game is in front.
- Each page has a **Restore default** row that restores only its own shortcut. A shortcut you saved earlier is never replaced by a new default.
- The shortcuts are paused while you record one, so your current shortcut cannot fire in the middle of it.

### About Resizable BAR

The Resizable BAR item changes only the `rBAR - Enable` setting in the NVIDIA driver's profiles. It never changes the BIOS or the card, and choosing **Driver default** puts NVIDIA's own setting back. It reads the value back after each change and warns you if it did not stick. It is shown only for GeForce RTX 30 series and newer and RTX A / PRO / Ada / Blackwell cards, and only when the driver has the setting.

### About Power Management

These are the settings that decide whether Windows or the driver lets the eGPU connection sleep or slow down to save power.

- **GPU Power Mode** is NVIDIA's "Power management mode" for all games (the global profile): Optimal power, Adaptive or Maximum performance. A game that has its own profile in the driver keeps that profile's value, and games read it when they start. **Maximum performance** keeps the GPU clocks high, so it runs warmer and uses more power at idle. **Default** removes the app's change, so NVIDIA's own value applies.
- **Link State Power** is Windows' PCI Express Link State Power Management. **Off** stops Windows from putting the link to the eGPU to sleep to save power.
- **USB Selective Suspend** is Windows' own setting. **Off** stops Windows from suspending USB devices, which can include the USB4 connection.
- Link State Power and USB Selective Suspend change **the current power plan only**, on battery and plugged in, and can use a little more battery. When you switch one, the setting is also made visible in Control Panel > Power Options > Change advanced power settings if Windows hides it there.
- Every change saves the earlier value first. If it cannot be saved (for example the app sits in a folder you cannot write to), nothing is changed and a message says so. After each change the value is read back, and you get a warning if Windows or the driver did not keep it.

**Restore Windows defaults** asks first (Cancel is the default) and has two choices:

- **Undo app changes** puts back only what this app changed, using the values it saved before each change. Anything you changed yourself afterwards is left alone.
- **Reset to defaults** sets these to Windows' own or usual values, whatever they are now: Game Mode on, Link State Power Moderate and USB Selective Suspend Enabled in the current power plan, GPU Power Mode Default and Resizable BAR Default. Resizable BAR is then reset for all games, which also clears per-game choices made in other tools. The two NVIDIA items need administrator rights.

You can also undo any of it by hand: Control Panel > Power Options > Change advanced power settings (PCI Express > Link State Power Management, and USB settings > USB selective suspend), or NVIDIA Control Panel > Manage 3D settings > Power management mode.

## Settings

Open **Settings** from the right-click menu (or from More in the Controls panel). On a wide screen the window has two columns with the same groups as the Controls panel: **General** (Start with Windows, Always run as administrator, Check for new versions), **Overlay**, **Overlay look**, **Controls panel** and **Readings**. **Log file** and **About** are buttons in the header. On a narrow screen it is one column that scrolls. **Start with Windows** creates a task that also starts the app in Xbox full screen mode; if you move the exe, use **Fix** next to it.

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

The update speeds and overlay options you pick in Settings are remembered in small files next to the exe (see below).

## What it changes on your PC

Nothing changes until you switch it on yourself. Only watching (the readings and the overlay) changes nothing in Windows. What you can switch on, and where it goes:

- **Start with Windows:** a startup task named `eGPU-Status` in Windows Task Scheduler (or, if Windows refuses the task, a start-up entry for your user only)
- **Always run as administrator:** a second task, `eGPU-Status-Admin`
- **Apps and GPU:** Windows' per-app graphics preference (your user settings)
- **Game Mode:** Windows Game Mode (current user)
- **Resizable BAR:** the NVIDIA driver's profile setting (**Driver default** undoes it)
- **GPU Power Mode:** the NVIDIA driver's global setting (**Default** undoes it)
- **Link State Power** and **USB Selective Suspend:** the current Windows power plan, and the "visible in Power Options" flag of those two settings
- **FPS counter:** while the overlay is on, one temporary Windows trace session named `eGPUStatusFpsSession`. It saves nothing and is stopped when the overlay is switched off and when the app exits.

The BIOS, the card's firmware and Windows' own files are never changed.

### How to undo everything

1. Right-click the tray icon > Power Management > **Restore Windows defaults** (or More in the Controls panel). It puts back Game Mode, the two power settings, GPU Power Mode and Resizable BAR.
2. In Settings, switch off **Start with Windows** and **Always run as administrator**. That removes the startup tasks.
3. In **Apps and GPU**, set any app you changed back to Auto.
4. Close the app and delete its folder. Nothing else is left behind, apart from harmless "Auto" entries in Windows' graphics list if you used Apps and GPU.

## Files the app creates

Only in the folder where `eGPU-Status.exe` is, so the app works best from a folder you can write to. Short-lived copies in your Windows Temp folder are deleted right away.

| File | What it is |
|---|---|
| `log.txt`, `log.old.txt` | What the app did (see Notes) |
| `linkpower.txt` | The earlier values that **Restore Windows defaults** needs. Keep it next to the exe. |
| `overlay.txt` | Overlay and Controls panel options, including your shortcuts |
| `pollspeed.txt`, `idlepollspeed.txt` | Update speeds picked in Settings |
| `runadmin.txt` | **Always run as administrator** is on |
| `noautoupdate.txt`, `lastupdatecheck.txt` | The daily update check is off; the last check |
| `eGPU-Status.exe.download`, `eGPU-Status.exe.old` | Only while the app updates itself, then removed |
| `NVIDIA Profile Inspector\` | Only if you choose to download it |
| `config.ini` | Optional. You create it yourself; the app only reads it. |

## Notes

- The log is capped at about 200 KB and rotates to `log.old.txt`. It contains your PC model, app names and file paths, so check it before posting it anywhere.
- Windows SmartScreen may warn about an unsigned exe. Each release lists the file's SHA-256 so you can verify your download with `Get-FileHash .\eGPU-Status.exe`.
- Internet use is GitHub only: the daily update check and, if you choose, the update itself (checked against its SHA-256 before it replaces the app) and the Profile Inspector download. No account, no ads, no tracking. The support item opens ko-fi.com in your browser.
- The version number lives in one place, the `AppInfo` class at the top of `eGPU-Status.cs`.

## Credits and disclaimer

- eGPU Status is a free, independent project. It is not made, endorsed or sponsored by NVIDIA, Microsoft, Intel, AMD or any PC or eGPU maker. NVIDIA, GeForce, Windows, Thunderbolt and other names belong to their owners and are used only to say what the app works with.
- [NVIDIA Profile Inspector](https://github.com/Orbmu2k/nvidiaProfileInspector) by Orbmu2k (MIT license) is a separate tool. It is not included; the app only opens it, or downloads it from GitHub after you confirm.
- Readings, Resizable BAR and GPU Power Mode use NVML and NVAPI (`nvml.dll`, `nvapi64.dll`), which come with the NVIDIA driver. No NVIDIA code is included or redistributed.
- The overlay's FPS counting is a C# port of the Windows graphics-event (ETW, DxgKrnl Present) frame counter used by the overlay in [G-Helper](https://github.com/seerge/g-helper) (GPL-3.0). The overlay's other readings come from Windows performance counters and the NVIDIA reader already in the app.
- Icons come from Windows' own Segoe MDL2 Assets font, used from Windows and not included.
- Provided as is, without any warranty. Use it at your own risk, and save your work before ejecting.

## Stable and experimental

This repository is the Stable line. It aims to stay predictable, so changes are kept small and unrelated code is left alone. Features that are still being tried live in a separate experimental build.

## Community and support

Questions, bug reports or ideas? Join the Discord:

[![Discord](https://img.shields.io/badge/Discord-Join%20the%20server-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.gg/DgfnGBkjCu)

You can also open an [issue](https://github.com/lethalchronus/eGPU-Status/issues) on GitHub. If you attach `log.txt`, check it first, since it contains your PC model and file paths.

If the app is useful to you, you can [buy me a coffee](https://ko-fi.com/payaso13th). It is entirely optional.
