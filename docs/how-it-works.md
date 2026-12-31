# How it works

Dashlight is one small C# program with no libraries beyond what Windows includes.

## Where the numbers come from

| Reading | Source |
| --- | --- |
| Memory | `GlobalMemoryStatusEx` |
| Processor | The `% Processor Utility` performance counter, which Task Manager uses |
| Graphics memory, NVIDIA | NVIDIA's `nvml.dll`, which comes with the driver. It matches `nvidia-smi` |
| Graphics memory, AMD and Intel | The `GPU Adapter Memory` performance counter |
| Memory and processor per program | `NtQuerySystemInformation`, one call for all programs |
| Graphics memory per program | The `GPU Process Memory` performance counters |

Nothing is sent anywhere. The program has no network code.

### Graphics memory per program

Windows has no single number that can be trusted here:

- **Dedicated Usage** sometimes reports far too much for the Windows desktop. On the test PC it claimed 11 GB while the whole card had 7 GB in use.
- **Local Usage** leaves out programs in the background. A browser holding 2.8 GB showed as 21 MB.

A program cannot hold more than it has committed, so the app uses the smaller of **Dedicated Usage** and **Total Committed**. On the test PC that adds up to within about 10% of the card's own total, and the self-test checks that it stays close.

### Processor use per program

The dial takes turbo speed into account and plain per-program times do not. The list is scaled so that it adds up to the dial.

## How it stays out of the way

- The dials are layered windows with per-pixel transparency that ignore the mouse. The app watches the pointer's position to know when to open a panel.
- When another window covers the whole screen, the dials hide, and measuring stops until they are back.
- On a light taskbar, white and gray turn into dark ink. The app notices when Windows switches between light and dark.
- The rings are redrawn only while they are moving to a new value.

## The code

| File | What is in it |
| --- | --- |
| `src/Program.cs` | Starting up, one copy at a time, starting with Windows |
| `src/Monitor.cs` | Placing, showing and refreshing the dials, hover panels, the tray icon |
| `src/Sensors.cs` | All measurements |
| `src/Painter.cs` | Drawing the dials and panels |
| `src/Overlay.cs` | The see-through, click-through window |
| `src/Settings.cs` | Settings, themes and the settings file |
| `src/SettingsWindow.cs` | The Customize window |
| `src/Controls.cs` | The controls, with their design ported from [PCUI](https://github.com/playcanvas/pcui) |
| `src/Native.cs` | Windows functions |
| `src/DevTools.cs` | The self-test and the pictures in these guides |
