# Setup

## What you need

- 64-bit Windows 10 or 11
- Nothing else. The app is built on your PC by the C# compiler included with Windows (.NET Framework 4).

You do not need administrator rights.

## Install

1. On the [project page](https://github.com/aconbuilds/dashlight), click **Code**, then **Download ZIP**.
2. Right-click the ZIP, choose **Extract All**, and open the extracted folder. Running the installer from inside the ZIP will not work.
3. Double-click **install.cmd**.

A window shows the progress. When it says *Installed*, press any key to close it. The dials appear next to the clock.

The installer:

- builds `Dashlight.exe` from the source code in the folder
- copies it to `%LOCALAPPDATA%\Programs\Dashlight`
- adds **Dashlight** to your Start menu
- sets it to start when you sign in
- starts it

You can delete the downloaded folder afterward.

### Windows shows a warning

Windows warns about scripts downloaded from the internet. Before you go on, you can open `install.ps1` and `build.ps1` in Notepad to read what they do. Both are short.

- **"Windows protected your PC":** click **More info**, then **Run anyway**.
- **"Open File - Security Warning":** click **Run**.

### Options

Run the installer from PowerShell to change what it does:

```powershell
.\install.cmd -NoStartup   # do not start with Windows
.\install.cmd -NoLaunch    # do not start it right away
```

You can also turn **Start with Windows** on or off later, from the icon near the clock.

## Update

Download the new version and run **install.cmd** again. It replaces the app and keeps your settings.

## Remove

Double-click **uninstall.cmd** in the project folder. It closes the app and removes it, its Start menu entry and its startup entry. Your settings are kept in case you come back. To remove those too:

```powershell
.\uninstall.cmd -RemoveSettings
```

No longer have the folder? Exit the app from its icon near the clock, then delete `%LOCALAPPDATA%\Programs\Dashlight`, the Start menu shortcut, and the `Dashlight` entry in **Task Manager > Startup apps**.

Next: the [tutorial](./tutorial.md).
