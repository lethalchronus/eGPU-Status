# eGPU-Status

A small Windows tray app that shows the status of an **external NVIDIA eGPU**: name, temperature, fan, load, power and VRAM. It also lets you safely eject the eGPU and choose which apps use it.

**Version:** 1.2.2 (Stable)

## Supported setup
- External NVIDIA GPU over USB4 or Thunderbolt 3, 4 or 5 (OCuLink only if Windows treats the GPU as external).
- Intel and AMD hosts, including handhelds.
- Internal NVIDIA GPUs are ignored on purpose. AMD and Intel eGPUs are not supported.
- If a genuine eGPU is not recognised as external, add `ExternalOnly=false` to `config.ini`.

## Build
Windows 64-bit with .NET Framework 4.x. Put `eGPU-Status.cs`, `build.bat` and `egpu-status.ico` in one folder and run `build.bat`.

## Notes
- Run as administrator for hardware scans and eject.
- The version is set in one place, the `AppInfo` class at the top of `eGPU-Status.cs`.
- Logs go to `log.txt` next to the exe (capped in size).