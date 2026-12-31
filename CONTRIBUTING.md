# Contributing

Thank you for helping. Bug reports, ideas and pull requests are all welcome.

## Reporting a bug

[Open an issue](https://github.com/aconbuilds/dashlight/issues) with your Windows version, your graphics card, and what you expected to happen. A screenshot helps. Check first that it does not show anything private.

Reports from PCs with an AMD or Intel graphics card, or with Windows 10, are especially useful.

## Making a change

You need only Windows and a text editor.

```powershell
.\build.ps1    # builds bin\Dashlight.exe
.\test.ps1     # builds, then runs the self-test
```

If PowerShell says that running scripts is disabled, use `powershell -ExecutionPolicy Bypass -File .\test.ps1`.

Please keep to these:

- **C# 5 only.** The compiler included with Windows does not know newer features such as `$"..."` or `?.`.
- **No dependencies.** The app must build on a new Windows PC with nothing downloaded.
- **Light.** Avoid work while nothing is changing or the dials are hidden.
- **Keep to the PCUI look** in the interface: its colors are in `Ui` in `src/Controls.cs`. No gradients or rounded cards.
- Add a check to `src/DevTools.cs` when you fix a bug that a test could catch.

## Adding a setting

1. Add a public field with its default to `Settings` in `src/Settings.cs`. It is saved and loaded by itself.
2. Limit its range in `Clamp()`.
3. Use it, usually in `src/Painter.cs`.
4. Add a row to a section in `src/SettingsWindow.cs`.
5. Describe it in `docs/customization.md`.

## Updating the pictures

```powershell
Start-Process .\bin\Dashlight.exe -ArgumentList '--pictures', "$PWD\docs\images" -Wait
```

They are drawn from made-up readings, so they never show what is on your PC.
