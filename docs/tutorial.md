# Tutorial

A ten-minute tour. If you have not installed Dashlight yet, start with [setup](./setup.md).

## 1. Read the gauges

![Normal, warning and critical](./images/states.png)

- The number in the ring is what is in use. For memory it is in GB, for the processor in %.
- The small number beside it is the maximum.
- White is fine. Amber means more than 82% is in use. Red means more than 93%.

| Gauge | What it measures | When it matters |
| --- | --- | --- |
| RAM | Your PC's main memory | Many programs or browser tabs open |
| VRAM | The graphics card's own memory | Games, 3D, video editing, AI models |
| CPU | How busy the processor is | Anything that feels slow |

## 2. Find out what is using your PC

Rest the pointer on a gauge.

![Hover panels](./images/hover-panels.png)

Each bar compares a program with the one at the top. The list updates while the panel is open.

It does not add up to the total exactly. Smaller programs are left out, and Windows keeps some memory for itself.

**Try it:** open a few browser tabs with the RAM panel open and watch your browser grow.

## 3. Open the Customize window

Double-click the gauge icon near the clock. It may be behind the **^** arrow. You can also open Dashlight from the Start menu.

![The Customize window](./images/customize.png)

- The strip at the top shows your gauges on a dark and a light taskbar. Your real taskbar changes at the same time.
- Drag a slider, or type in the box beside it and press Enter. The arrow keys move it one step at a time.
- Click a header to fold that section away.
- Changes are saved as you make them.

## 4. Pick a theme

Under **Dials**, open **Theme**.

![Themes](./images/themes.png)

A theme sets the ring colors and style. It leaves your sizes, names and position alone. Change anything afterward and the theme shows as *Custom*.

## 5. Change a color

Click a color block to open the picker.

![The color picker](./images/color-picker.png)

Drag in the square for the shade and in the strip for the hue, or type exact values.

Each gauge has two color blocks. When they differ, the ring blends from the first to the second as it fills.

## 6. Shape the rings

Three recipes to try, all under **Ring**:

| Look | Settings |
| --- | --- |
| Ticks, like a stopwatch | Segments 40, segment length 45 |
| Blocks, like a level meter | Segments 10, segment length 80, thickness 200 |
| Hairline | Thickness 40, shadow 0 |

For numbers and rings only, turn off **Show names** and **Show maximums** under **Text**.

## 7. Move them

- **Taskbar:** *Distance* slides the gauges along the taskbar.
- **Screen:** *Show dials* adds a second, stacked set in a corner of the screen. Turn off the taskbar set if you only want this one.

![The stacked set in a corner](./images/on-screen.png)

## 8. Share your design

**Export** saves your settings as a small text file. Anyone can load it with **Import**. It holds only what is in this window, nothing about your PC.

**Undo changes** goes back to how things were when you opened the window. **Reset** goes back to the original look.
