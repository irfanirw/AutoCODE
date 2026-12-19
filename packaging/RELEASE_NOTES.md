**AutoCODE {{VERSION}}**: a C# code editor for **AutoCAD 2024** automation, ported from RevCode.

## Install

1. Close AutoCAD.
2. Download **AutoCODE_v{{VERSION}}.zip** below. Right-click it → **Properties** → **Unblock**, then extract it.
3. Right-click `AutoCODE_v{{VERSION}}\Install-AutoCODE.ps1` → **Run with PowerShell**, or run:
   ```powershell
   powershell -ExecutionPolicy Bypass -File Install-AutoCODE.ps1
   ```
4. Start AutoCAD 2024 and open the **AutoCODE** ribbon tab, or type `AUTOCODE`.

Or install in one line. In a **PowerShell** window:
```powershell
& ([scriptblock]::Create((irm 'https://raw.githubusercontent.com/irfanirw/AutoCODE/main/Install-AutoCODE-Remote.ps1')))
```
In **Command Prompt**:
```bat
powershell -ExecutionPolicy Bypass -Command "& ([scriptblock]::Create((irm 'https://raw.githubusercontent.com/irfanirw/AutoCODE/main/Install-AutoCODE-Remote.ps1')))"
```

Options: `-Silent` installs without prompts; `-Uninstall` removes AutoCODE and keeps your scripts. See `INSTALL.txt` in the zip for troubleshooting.

## What's in it
- **Ribbon tab "AutoCODE"**: *Code Editor* (show or hide the editor) and *AutoCODE Scripts Gallery* (scripts dropdown, New Script, Reload Scripts, Manage Gallery).
- **Dockable C# editor**: ▶ Run (F5), Paste, ⭐ Gallery, Clear Out, Clear Code, Save, Load, Wrap, with an output panel and status bar.
- **Scripts** follow the `GeneratedCommand.Execute(Document doc)` pattern. They are compiled with Roslyn and run in AutoCAD's command context, so they can prompt for points and objects.
- **Scripts Gallery** in `%APPDATA%\AutoCODE\Scripts`: search, Run, Load, Delete. Ships with 16 sample scripts.
- **Commands**: `AUTOCODE`, `AUTOCODENEW`, `AUTOCODERELOAD`, `AUTOCODEGALLERY`, `AUTOCODERUN`, `AUTOCODESLOT00`–`11`.
- **Install location**: an Autoloader bundle in `%APPDATA%\Autodesk\ApplicationPlugins\AutoCODE.bundle`. No admin rights are needed.

## Requirements
AutoCAD 2024, or a 2024 vertical such as Civil 3D 2024 or Map 3D 2024 (all release R24.3). 64-bit Windows 10 or 11.

## Known limitations
- **Not signed:** `AutoCODE.dll` has no code signature. If AutoCAD asks whether to load it, choose **Always Load**. That happens when AutoCAD 2024 had never been started before installing; otherwise the installer adds the bundle to the trusted paths.
- **Memory:** each script you run stays loaded in memory until AutoCAD closes. .NET Framework 4.8 can't unload it.

**SHA-256** of `AutoCODE_v{{VERSION}}.zip`: `{{SHA256}}`

Built by GitHub Actions from commit {{COMMIT}}.
