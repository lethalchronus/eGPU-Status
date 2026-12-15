# Third-party notices

eGPU Status's own code is released under the [MIT License](LICENSE).
That license covers the code in this repository only. It does not cover the
third-party material, services and trademarks listed below.

## Code and libraries

eGPU Status does not bundle or redistribute any third-party libraries.
It is written in C# and uses only what ships with Windows and the
.NET Framework 4.x (Windows Forms and other Windows APIs). It is built with the
`csc.exe` compiler that ships with Windows.

## NVIDIA driver libraries (NVML and NVAPI)

Readings (temperature, fan, load, power, VRAM) and the Resizable BAR switch use
NVML and NVAPI (`nvml.dll` and `nvapi64.dll`), which come with the NVIDIA
driver on your PC.

- No NVIDIA code is included in this repository or in the release downloads,
  and nothing from NVIDIA is copied or redistributed.
- eGPU Status is not affiliated with, endorsed by or sponsored by NVIDIA. Please
  follow NVIDIA's own terms for the driver.
- The Resizable BAR item changes only the `rBAR - Enable` setting in the
  NVIDIA driver's profiles. It never changes the BIOS or the card, and
  **Driver default** puts NVIDIA's own setting back.

## NVIDIA Profile Inspector (optional)

[NVIDIA Profile Inspector](https://github.com/Orbmu2k/nvidiaProfileInspector)
by Orbmu2k is released under the MIT license. It is a separate program.

- eGPU Status does not include, copy, modify or redistribute it. The app only
  opens it if you already have it, or downloads it from GitHub after you
  confirm.
- It is optional, and eGPU Status is not affiliated with or endorsed by its
  author. Please follow its own license and terms.

## Windows settings

eGPU Status changes only settings that Windows already provides, and only when
you choose to: the per-app graphics preference (Settings > System > Display >
Graphics) and Windows Game Mode for the current user. Both can be changed back
at any time, in the app or in Windows Settings.

## Trademarks

NVIDIA, GeForce, RTX, Windows, Microsoft, Intel, AMD, Thunderbolt, USB4,
OCuLink, ASUS, ROG, Xbox, GitHub, Ko-fi and any other product or company names
mentioned in this project are trademarks or registered trademarks of their
respective owners. They are used only to say what eGPU Status works with.
eGPU Status is an independent hobby project and is not affiliated with or
endorsed by any of them.

## Fonts and icons

The interface icons come from Segoe MDL2 Assets, a font that is already
installed with Windows. It is not included in or distributed with eGPU Status.

## Network connections

eGPU Status connects to the internet only to:

- `api.github.com` and `github.com` to check for a newer release (once a day,
  and you can turn this off), and to download one only if you choose to update.
  The download's checksum is checked first;
- `github.com`, to download NVIDIA Profile Inspector, only if you choose to.

The optional support item opens `ko-fi.com` in your browser only when you click
it. Nothing else is sent anywhere. Everything the app saves (`config.ini`,
`log.txt`, `log.old.txt`, `pollspeed.txt` and `idlepollspeed.txt`) stays in the
folder next to the exe, except for the options you choose yourself:

- **Apps and GPU:** Windows' per-app graphics preference.
- **Game Mode:** Windows Game Mode for the current user.
- **Resizable BAR:** the NVIDIA driver's `rBAR - Enable` profile setting.
- **Start with Windows and Always run as administrator:** a startup task.

These options send nothing over the network. The BIOS and the card are never
changed.
