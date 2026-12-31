# Dashlight

RAM, VRAM and CPU gauges for the Windows taskbar.

![Dashlight on the taskbar, with the graphics memory panel open](./docs/images/taskbar.png)

The gauges stay white while everything is fine. They turn amber when something is getting full, and red when it is nearly out. Point at one to see which programs are using it.

![Three rows of gauges: all white, RAM in amber, then VRAM in red](./docs/images/states.png)

Dashlight is one small program written in C#. It has no dependencies and no network code, and there is no prebuilt file to trust: a script builds it on your PC with the compiler that comes with Windows. Clicks go straight through it, and it hides while a game or video is full screen. On the 8-core PC it was written on, it uses about 50 MB of memory and less than 0.2% of the processor.

## Install

For 64-bit Windows 10 and 11.

1. Click **Code** above, then **Download ZIP**.
2. Right-click the ZIP and choose **Extract All**.
3. Open the extracted folder and double-click `install.cmd`. ([Windows shows a warning?](./docs/setup.md#windows-shows-a-warning))

Or from a terminal:

```powershell
git clone https://github.com/aconbuilds/dashlight.git
cd dashlight
.\install.cmd
```

It starts with Windows from then on. To remove it, run `uninstall.cmd`.

## What is using my PC?

Rest the pointer on a gauge.

![The memory, graphics memory and processor panels](./docs/images/hover-panels.png)

Graphics memory per program is hard to get right on Windows, because the obvious counters are off by gigabytes. [How it works](./docs/how-it-works.md#graphics-memory-per-program) explains what Dashlight does about it.

## Customize

Double-click the gauge icon near the clock, or open Dashlight from the Start menu. Your taskbar changes as you drag.

![The Customize window](./docs/images/customize.png)

There are six themes to start from:

![Dash, Amber, Night, Trio, Ice and Neon](./docs/images/themes.png)

The gauges switch to dark ink on a light taskbar:

![The same gauges on a dark and a light taskbar](./docs/images/light-and-dark.png)

## Documentation

- [Setup](./docs/setup.md): install, update, remove
- [Tutorial](./docs/tutorial.md): a ten-minute tour
- [Customization](./docs/customization.md): every setting, and the settings file
- [Troubleshooting](./docs/troubleshooting.md)
- [How it works](./docs/how-it-works.md): where the numbers come from, and a map of the code

## Limits

- Windows 11 does not let apps add to the taskbar, so the gauges float on top of it. They can blink when you click the taskbar.
- Main display only.
- Tested on Windows 11 with an NVIDIA card. The code for AMD and Intel cards was checked against NVIDIA's own numbers, but not on a PC that has only an AMD or Intel card. Windows 10 should work and is untested. [Reports are welcome.](https://github.com/aconbuilds/dashlight/issues)

## Credits

The interface design comes from [PCUI](https://github.com/playcanvas/pcui), the open source UI library behind the [PlayCanvas](https://playcanvas.com) Editor, © PlayCanvas Ltd., MIT License. PCUI is made for the web, so Dashlight redraws its colors, sizes and controls in Windows Forms. No PCUI code, fonts or icons are included. Dashlight is not affiliated with or endorsed by PlayCanvas.

The full notice is in [THIRD_PARTY_NOTICES.md](./THIRD_PARTY_NOTICES.md).

## License

[MIT](./LICENSE) © 2026 Andrew Conrad / AconBuilds. To contribute, see [CONTRIBUTING.md](./CONTRIBUTING.md).
