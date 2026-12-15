# Contributing to eGPU Status

Thank you for being interested! eGPU Status started as a small personal app,
and it only gets better when other people try it and help out. You are free to
use it, and your ideas and fixes are welcome.

## Please ask first

Before you start on a new feature or a big change, please **ask first**, so we
can agree that it fits and does not break something that already works.

- Open a [GitHub issue](https://github.com/lethalchronus/eGPU-Status/issues), or
- Message me on Discord: https://discord.gg/tTUCbmvF8a

Small fixes (typos, wording, an obvious bug) can go straight to a pull request.

## Reporting a bug

A good report helps a lot. Please include:

- your eGPU Status version (Settings > Help > About eGPU Status);
- your Windows version and NVIDIA driver version;
- your eGPU model, your laptop or handheld, and how they connect (USB4,
  Thunderbolt 3, 4 or 5, or OCuLink);
- what you did, what you expected and what happened;
- the relevant lines of `log.txt`. Each start begins with a self-check of your
  setup, so including that part helps a lot. If your eGPU was not recognised,
  say whether `ExternalOnly=false` made a difference.

`log.txt` contains your PC model and file paths. Please remove personal
information from it before posting.

## Code guidelines

- **Keep it C# 5 compatible** (no `?.`, no `$""`, no `nameof`, no
  expression-bodied members, no `out var`). `build.bat` uses the `csc.exe` that
  ships with Windows.
- **Keep it portable.** Everything the app reads or writes must stay next to
  the exe. No installer and no third-party dependencies. The only things that
  may leave the folder are the options you choose yourself (the per-app
  graphics preference, Game Mode, Resizable BAR and Start with Windows). If a
  feature starts changing anything else on the PC, add it to the **What it
  changes on your PC** section in `README.md` and to the About page.
- **Do not bundle NVIDIA code.** Readings and Resizable BAR use `nvml.dll` and
  `nvapi64.dll` from the installed NVIDIA driver. Do not copy or redistribute
  them, and do not include NVIDIA Profile Inspector.
- **Do not break existing behaviour**: `config.ini` keys, the eject flow,
  the per-app graphics preference, the saved update speeds and the log must
  keep working.
- **Never force-close an app**, and **never change the BIOS or the card.**
  Eject must keep listing the apps that use the card and leave the choice to
  the person. Resizable BAR may only change the `rBAR - Enable` driver profile
  setting, and **Driver default** must put NVIDIA's own value back.
- **Keep internet use to GitHub.** The update check and the optional Profile
  Inspector download are the only network connections. The support item only
  opens a link in the browser.
- **Version:** if your change is accepted, the version is bumped in the
  `AppInfo` class at the top of `eGPU-Status.cs`. I can do this for you.
- Please build with `build.bat` and try your change before opening a pull
  request, and say what you tested and on what hardware, because eGPU behaviour
  depends on it. A change that was not compiled or not run on Windows should
  say so.

## AI-assisted contributions

This project was built with AI assistance, so AI-assisted pull requests are
fine. Please say so in the description, and make sure you have read, built and
tested the change yourself.

## License of contributions

By submitting a contribution you agree that it is released under the project's
[MIT License](LICENSE) and that you have the right to submit it. Do not include
code or other material that you do not have the right to share.

## Be kind

This is a hobby project. Please keep feedback friendly and patient, and I will
do the same.
