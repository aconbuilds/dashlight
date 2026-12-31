# Troubleshooting

## I cannot see the dials

- **Something is full screen.** The taskbar gauges hide on purpose. They come back when you leave full screen.
- **The taskbar hides itself.** The dials show only while the taskbar is showing.
- **They are switched off.** Right-click the gauge icon near the clock and check **Show on taskbar**. In the Customize window, check that at least one tick box under **Dials** is on.
- **They moved too far.** In the Customize window, under **Taskbar**, set **Measure from** to *Right* and **Distance** to 10.
- **The app is not running.** Open **Dashlight** from the Start menu.

## I cannot find the icon near the clock

Windows may have put it behind the **^** arrow. Drag it next to the clock to keep it in view. Opening **Dashlight** from the Start menu also brings up the Customize window.

## The dials cover my app icons

In the Customize window, change **Distance** under **Taskbar**, or **Size** under **Ring**.

## The dials blink when I click the taskbar

Windows brings the taskbar to the front when you click it, and the dials then go back on top. Windows 11 does not offer apps a way to be part of the taskbar.

## The VRAM dial shows "--"

No graphics card with its own memory was found, or its driver does not report it. You can hide it with its tick box under **Dials** in the Customize window. If your PC does have a graphics card, please [open an issue](https://github.com/aconbuilds/dashlight/issues) with its name.

## The numbers differ from Task Manager

Small differences are normal, because the two are read at different moments. The processor dial shows the average since the last update, so a very short spike looks smaller.

For graphics memory, Task Manager can show far too much for *Desktop Window Manager*. [How it works](./how-it-works.md#graphics-memory-per-program) explains what this app does instead.

## The processor keeps jumping

Rest the pointer on the CPU dial while it happens. The panel shows what was busy during the last update.

## The installer fails

- **"The .NET Framework 4 compiler was not found":** the installer needs 64-bit Windows 10 or 11 with .NET Framework 4, which is normally included.
- **Nothing happens, or files are missing:** extract the ZIP first. The installer cannot run from inside it.
- **Your antivirus steps in:** the app is not digitally signed, and it is newly built on your PC, so some antivirus programs are wary of it. The full source is here to check. Please report it if it happens.

## Is it safe to use with games?

The app does not read from, change or attach to games. It asks Windows for a list of running programs, as Task Manager does, and it hides during full-screen games unless you choose otherwise. No one can promise how every anti-cheat system behaves, so if you are unsure, exit the app before you play.

## Something else

[Open an issue](https://github.com/aconbuilds/dashlight/issues) and include your Windows version, your graphics card and what you saw.
