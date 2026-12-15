# About eGPU Status

## License

eGPU Status is free software released under the [MIT License](LICENSE). You are
free to use, copy, modify and share it. See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)
for tool, trademark and service notices.

## About this project

eGPU Status started as a small personal app that I made for my own setup, an
ROG Xbox Ally X with an RTX 5050 over USB4, and I shared it so it can get
better with other people's feedback.

It was **built with AI assistance**. I guided the design, tested it and decided
what stays. If you find anything sloppy, unsafe or wrong, please open an issue
or tell me on [Discord](https://discord.gg/tTUCbmvF8a).

## Good to know

- **Tested on one setup:** I developed and tested it on an ROG Xbox Ally X with
  an RTX 5050 over USB4. Other laptops, handhelds, cards and connections may
  behave differently.
- **NVIDIA only:** it reads the card through the NVIDIA driver. NVIDIA GPUs
  built into the PC are ignored on purpose, and AMD and Intel eGPUs are not
  supported.
- **Trademarks:** NVIDIA, GeForce, RTX, Windows, Thunderbolt, USB4, OCuLink,
  ASUS, ROG, Xbox and other names belong to their owners. This project is not
  affiliated with or endorsed by them.
- **Unsigned exe:** Windows SmartScreen may warn you. Each release lists the
  file's SHA-256, so you can check your download with
  `Get-FileHash .\eGPU-Status.exe`, or build it yourself from source with
  `build.bat`.
- **Optional tools:** NVIDIA Profile Inspector is a separate program by its own
  author. This project does not make, bundle or endorse it. The app only opens
  it, or downloads it from GitHub after you confirm.
- **No warranty:** the software is provided "as is" (see the license). Use it
  at your own risk, and save your work before ejecting.
- **Privacy:** the app only contacts GitHub (update check, and the optional
  Profile Inspector download). The support item opens ko-fi.com in your browser
  only when you click it. Everything the app saves stays next to the exe,
  except for the options you choose yourself (the per-app graphics preference,
  Game Mode, Resizable BAR and Start with Windows). **What it changes on your
  PC** in the README lists exactly what they write, and the BIOS and the card
  are never changed.

## Contributing

Ideas and fixes are welcome. Please read [CONTRIBUTING.md](CONTRIBUTING.md) and
ask first for anything big.
