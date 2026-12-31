# Customization

Open the Customize window by double-clicking the gauge icon near the clock. Changes apply right away and are saved for you.

## Dials

| Setting | What it does |
| --- | --- |
| Theme | Sets the ring colors and style of all three gauges |
| Tick box | Shows or hides a gauge |
| Name | The text beside the ring, up to 12 characters |
| Two color blocks | The ring blends from the first to the second as it fills. Use the same color twice for a plain ring |
| Arrows | Change the order |

## Text

| Setting | Range | What it does |
| --- | --- | --- |
| Font | | Any installed font |
| Number size | 60 to 130% | The number in the ring. It shrinks by itself if it would touch the ring |
| Name size | 60 to 150% | The name and the maximum |
| Show names, Show maximums | | |
| Number, Maximum and Name color | | White and gray are swapped for dark ink on a light taskbar |
| Match ring color | | Tints each name to match its ring |

## Ring

| Setting | Range | What it does |
| --- | --- | --- |
| Size | 60 to 133% | Size on the taskbar. The largest fills its height |
| Space between | 0 to 60 | Between one gauge and the next |
| Space to name | 0 to 20 | Between a ring and its name, on the taskbar |
| Thickness | 30 to 220% | |
| Segments | 6 to 60 | How many pieces the ring has |
| Segment length | 20 to 100% | 100% makes one solid ring |
| Glow | 0 to 250% | Light around the filled part |
| Shadow | 0 to 170% | Keeps the gauges readable on busy backgrounds |
| Opacity | 20 to 100% | |

## Alerts

| Setting | What it does |
| --- | --- |
| Use alerts | Turns the warning colors on or off |
| Warning above, Critical above | How full a gauge must be |
| Warning color, Critical color | |

## General

| Setting | Range |
| --- | --- |
| Refresh every | 1 to 10 s |
| Start with Windows | |

## Taskbar

| Setting | What it does |
| --- | --- |
| Show dials | |
| Measure from | *Right* counts from the tray icons and follows them. *Left* counts from the edge of the screen |
| Distance | How far from there |

## Screen

A second, stacked set in a corner of the screen.

| Setting | What it does |
| --- | --- |
| Show dials | |
| Corner, Size, From the side, From the edge | Where it goes and how big it is |
| Stay on top | Off leaves it on the desktop, behind your windows |
| Over full screen | Shows it over games and videos. This can lower the frame rate in some games |

## Hover panel

| Setting | Range | What it does |
| --- | --- | --- |
| Show on hover | | |
| Delay | 0 to 2000 ms | How long to wait before it opens |
| Programs listed | 3 to 12 | |
| Opacity | 40 to 100% | |

## The settings file

Settings are kept in `%APPDATA%\Dashlight\settings.ini`, one per line:

```ini
Ram.Label = RAM
Ram.Start = #E6EBEC
Ram.End = #E6EBEC
Order = ram,vram,cpu
WarnAt = 82
```

To edit it by hand, exit Dashlight first, or it may overwrite your changes. Lines it does not understand are ignored, and numbers outside the range are moved to the nearest allowed value. Delete the file to start over.
