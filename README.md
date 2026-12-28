# AutoCODE — C# code editor for AutoCAD 2024

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![AutoCAD 2024](https://img.shields.io/badge/AutoCAD-2024-red)](https://www.autodesk.com/products/autocad/)
[![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-purple)](https://dotnet.microsoft.com/)

AutoCODE lets you write C# against the AutoCAD API and run it straight away inside AutoCAD: no Visual Studio, no add-in to build, no NETLOAD, no restart. Scripts you want to keep go into a gallery you can open from the ribbon. It is the AutoCAD counterpart of [RevCode](https://github.com/irfanirw/ExyteArchi) for Revit, with the same editor, gallery, reload and installer.

![AutoCODE ribbon tab and editor](docs/mockups/01-autocad-ribbon-and-editor.png)

*(Mockups of the UI, made from the plugin's actual layout and colours.)*

---

## 🚀 Installation

**One line:** close AutoCAD, then run **one** of these.

In a **PowerShell** window (Windows Terminal → *Windows PowerShell* tab, or Start → *Windows PowerShell*):

```powershell
& ([scriptblock]::Create((irm 'https://raw.githubusercontent.com/irfanirw/AutoCODE/main/Install-AutoCODE-Remote.ps1')))
```

In **Command Prompt** (`cmd`):

```bat
powershell -ExecutionPolicy Bypass -Command "& ([scriptblock]::Create((irm 'https://raw.githubusercontent.com/irfanirw/AutoCODE/main/Install-AutoCODE-Remote.ps1')))"
```

To uninstall the same way, add ` -Uninstall` after the last `)` of the PowerShell line (inside the quotes for Command Prompt).

**From the package:** download the repository, open `AutoCODE_v1.0.0`, right-click `Install-AutoCODE.ps1` → **Run with PowerShell**, or:

```powershell
powershell -ExecutionPolicy Bypass -File Install-AutoCODE.ps1            # install
powershell -ExecutionPolicy Bypass -File Install-AutoCODE.ps1 -Silent    # no prompts
powershell -ExecutionPolicy Bypass -File Install-AutoCODE.ps1 -Uninstall # remove
```

The installer needs no admin rights. It:

1. Waits until AutoCAD (`acad.exe`) is closed, because AutoCAD locks the add-in's files.
2. Builds the bundle in `AutoCODE.bundle.new`, unblocks the downloaded DLLs, signs `AutoCODE.dll` if you have a matching code-signing certificate, and swaps it in only when it is complete.
3. Installs it as an **AutoCAD Autoloader bundle**, AutoCAD's counterpart of Revit's `.addin` manifest:
   ```
   %APPDATA%\Autodesk\ApplicationPlugins\AutoCODE.bundle\
       PackageContents.xml        ← manifest (R24.3 = AutoCAD 2024 and its verticals)
       Contents\AutoCODE.dll
       Contents\libs\             ← Roslyn, AvalonEdit and their dependencies
       Contents\DefaultScripts\
   ```
4. Adds the bundle to `TRUSTEDPATHS` in every AutoCAD 2024 profile, so SECURELOAD doesn't ask at every start. If AutoCAD 2024 has never been started, the profiles don't exist yet: choose **Always Load** the first time AutoCAD asks.
5. Registers `AutoCODE.dll` in AutoCAD's own startup list, `HKCU\Software\Autodesk\AutoCAD\R24.3\ACAD-xxxx:xxx\Applications\AutoCODE` (`LOADCTRLS` = 2, `MANAGED` = 1), for every AutoCAD 2024 product on the machine. AutoCAD then loads AutoCODE at startup even where the Autoloader skips the bundle (for example when `APPAUTOLOAD` is changed). Loading through both is harmless. Like step 4, this needs AutoCAD 2024 to have been started once: otherwise start and close AutoCAD, then run the installer again.
6. Copies the sample scripts to `%APPDATA%\AutoCODE\Scripts`, without overwriting yours.

Uninstalling removes the bundle, the trusted path and the startup entry, and keeps your scripts. See [`AutoCODE_v1.0.0/INSTALL.txt`](AutoCODE_v1.0.0/INSTALL.txt) for troubleshooting.

---

## 🧭 Ribbon Layout

| Panel | Icon | Button | Command | What it does |
|---|:---:|---|---|---|
| **Code Editor** | <img src="src/AutoCODE/Resources/codeeditor32.png" width="32" alt=""> | AutoCODE | `AUTOCODE` | Shows or hides the editor palette |
| **AutoCODE Scripts Gallery** | | Scripts dropdown | | Loads the chosen saved script into the editor |
| | <img src="src/AutoCODE/Resources/newscript16.png" width="16" alt=""> | New Script | `AUTOCODENEW` | Opens the editor with a blank script |
| | <img src="src/AutoCODE/Resources/reloadscripts16.png" width="16" alt=""> | Reload Scripts | `AUTOCODERELOAD` | Refreshes the dropdown from the scripts folder |
| | <img src="src/AutoCODE/Resources/managegallery16.png" width="16" alt=""> | Manage Gallery | `AUTOCODEGALLERY` | Opens the Scripts Gallery to run, load or delete scripts |

Command-line extras: `AUTOCODEFOLDER` chooses the folder the gallery loads from, `AUTOCODERUN` runs a gallery script by name (`?` lists them), and `AUTOCODESLOT00` – `AUTOCODESLOT11` run the 12 newest scripts, for aliases, macros and tool palettes. The tab comes back by itself after a workspace switch.

---

## ✨ The editor

Click **AutoCODE**. The editor opens as a palette docked on the right (first time). Drag it to dock it elsewhere or float it; AutoCAD remembers where. Click **AutoCODE** again to hide it.

| Button | What it does |
|---|---|
| **▶ Run (F5)** | Compile and run the code on the active drawing |
| **📋 Paste** | Replace everything in the code area with the clipboard text |
| **⭐ Gallery** | Save the code as a script in the gallery (it appears in the dropdown at once) |
| **Clear Out** | Empty the output |
| **Clear Code** | Put back the blank template and empty the output |
| **💾 Save** | Save the code to a `.cs` file anywhere |
| **📂 Load** | Open a `.cs` file into the code area |
| **↵ Wrap** | Turn word wrap on or off |

Below the code area (C# colouring, line numbers, Tab = 4 spaces) is the **Output**: each run adds a timed line, ✅ with the script's result or ❌ with the error. The status bar shows *Ready*, *Executing…* or the outcome, and the cursor's line and column.

### Writing a script

The blank template is a working script:

```csharp
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;

public static class GeneratedCommand
{
    public static string Execute(Document doc)
    {
        Database db = doc.Database;
        Editor ed = doc.Editor;

        // Write your code here

        return "Done.";
    }
}
```

- **Entry point.** AutoCODE runs the first it finds: `GeneratedCommand.Execute(Document)`, then any `public static Execute(Document)`, then any `public static Run(Document)`. A `[CommandMethod]` class can't be run; the error shows how to rewrite it.
- **What you get back.** The returned value is written to the output. `Console.WriteLine` output is shown too.
- **`using` lines.** If your code has none, AutoCODE adds the template's namespaces plus `Autodesk.AutoCAD.Colors`. Error line numbers still match the editor. If you list any `using` lines, nothing is added.
- **Changing the drawing.** Use your own transaction; each committed transaction is one Undo step:
  ```csharp
  using (Transaction tr = db.TransactionManager.StartTransaction())
  {
      var space = (BlockTableRecord)tr.GetObject(db.CurrentSpaceId, OpenMode.ForWrite);
      // change the drawing here
      tr.Commit();
  }
  ```
- **Prompts work.** The script runs in AutoCAD's command context (`ExecuteInCommandContextAsync`), so `ed.GetPoint`, `ed.GetSelection`, `ed.GetEntity` and so on work from the editor. The document is locked for you.
- **References.** .NET Framework 4.8 (including WPF and WinForms), the AutoCAD API and every assembly AutoCAD has loaded.

---

## ⭐ Scripts Gallery

Saved scripts are plain `.cs` files, so you can copy them in or out with File Explorer or share them with colleagues. By default they're in `%APPDATA%\AutoCODE\Scripts`.

**Choosing the gallery folder:** in Manage Gallery, click **🗁 Folder ▾** → **Choose Gallery Folder...** and pick any folder, such as a project folder, OneDrive or a team share. The dropdown, the gallery, Save to Gallery, `AUTOCODERUN` and the slot commands then all use that folder, and AutoCODE remembers it for the next sessions. **Use Default Folder** switches back, and **Open in File Explorer** opens the current one. The folder in use is shown under the gallery's title. On the command line, `AUTOCODEFOLDER` does the same: type a path, or `.` for the default. Sample scripts are only ever added to the default folder, never to a folder you chose.

- **Scripts dropdown:** pick a script to load it into the editor (newest first).
- **Reload Scripts:** re-reads the folder and says how many scripts there are. Unlike Revit, AutoCAD's ribbon can remove items, so deleted and renamed scripts disappear straight away.
- **Manage Gallery:** search by name; **▶ Run** closes the gallery and runs the script, then shows what it returned (scripts that ask you to pick in the drawing work too); **✏ Load** puts it in the editor; **🗑** deletes it after asking. **New Script**, **Folder** and **Refresh** are at the top.

<img src="docs/mockups/02-scripts-gallery.png" width="420" alt="Scripts gallery"> <img src="docs/mockups/03-run-result.png" width="420" alt="Run result">

### Sample scripts

The installer puts these in the gallery, and AutoCODE adds any that are missing when AutoCAD starts. Your copies are never overwritten; delete one to get the original back.

| Area | Scripts |
|---|---|
| Getting started | `01_Selection_GetSelectedEntities`, `02_Basic_GetDrawingInfo`, `06_Properties_ListEntityProperties`, `08_Drawing_AuditErrors` |
| Layers | `03_Layers_ListLayers`, `04_Selection_SelectByLayer`, `13_Layers_CreateStandardLayers` |
| Blocks | `05_Blocks_ListBlockReferences`, `11_Blocks_ListAttributes`, `16_Export_BlockAttributesToCsv` |
| Drawing and geometry | `10_Geometry_TotalLengthAndArea`, `12_Draw_CirclesAtPickedPoints` |
| Layouts and xrefs | `07_Layouts_ListLayouts`, `14_XRefs_ListExternalReferences` |
| Text and cleanup | `15_Text_FindAndReplace`, `09_Cleanup_PurgeUnused` |

Read a sample before running it on a real drawing: some of them change it.

### Writing scripts with an AI assistant

[`autocode-generator-skill/SKILL.md`](autocode-generator-skill/SKILL.md) is a skill that makes Claude write AutoCODE-ready scripts (the `GeneratedCommand` format, AutoCAD 2024 API, safe transactions).

---

## ⚙️ How it works

- Code is compiled with **Roslyn** into an in-memory assembly. .NET Framework can't unload a single assembly, so each run's small assembly stays loaded until AutoCAD closes.
- It runs in AutoCAD's command context, the supported way for a palette to use the drawing (AutoCAD's counterpart of Revit's `ExternalEvent`).
- The editor (AvalonEdit) is created only the first time the palette opens. Roslyn, AvalonEdit and their `System.*` libraries sit in `Contents\libs` and are resolved on demand, reusing copies other plug-ins (e.g. Civil 3D) already loaded, so they don't clash.

## 🛠️ Building

```powershell
cd src\AutoCODE
dotnet build -c Release      # output: bin\Release (AutoCODE.dll, libs\, DefaultScripts\)
```

The AutoCAD 2024 API comes from the `AutoCAD.NET` 24.3 NuGet package, so AutoCAD doesn't need to be installed to build. Then run `Install-AutoCODE.ps1` from the repository root to install the fresh build.

### Building the release zip

```powershell
pwsh ./packaging/Build-Package.ps1     # → dist\AutoCODE_v<version>\ and dist\AutoCODE_v<version>.zip (+ .sha256)
```

The script builds AutoCODE and assembles the package: the installer pointed at `bin\`, `PackageContents.xml`, `INSTALL.txt` and the Release build. The version comes from `<Version>` in `AutoCODE.csproj`, and `AppVersion` in `PackageContents.xml` must match it.

The **Build release package** GitHub Actions workflow ([`.github/workflows/release-package.yml`](.github/workflows/release-package.yml)) runs that script on Windows, then installs and uninstalls the package in a throwaway profile to check it:

- On every push to `main`, every pull request and on demand (**Actions → Build release package → Run workflow**), the zip is kept as a downloadable artifact of the run.
- When a `v<version>` tag is pushed, the zip is attached to the GitHub release for that tag. The release is created with the notes from [`packaging/RELEASE_NOTES.md`](packaging/RELEASE_NOTES.md) if it doesn't exist yet. The tag must match the project version, so release a new version like this:

```bash
# 1. set <Version> in src/AutoCODE/AutoCODE.csproj and AppVersion in src/AutoCODE/PackageContents.xml
# 2. commit, merge to main, then:
git tag -a v1.1.0 -m "AutoCODE v1.1.0"
git push origin v1.1.0
```

## 🗂️ Project Structure

```
├── Install-AutoCODE.ps1          # Local installer / uninstaller (uses src/AutoCODE/bin/Release)
├── Install-AutoCODE-Remote.ps1   # Remote installer (downloads this repo, runs the packaged installer)
├── AutoCODE_v1.0.0/              # Ready-to-install package (binaries + installer)
├── packaging/                    # Build-Package.ps1, INSTALL.txt and release-notes templates
├── .github/workflows/            # Build release package workflow
├── autocode-generator-skill/     # AI skill for generating AutoCODE scripts
├── docs/mockups/                 # UI mockups
└── src/AutoCODE/
    ├── AutoCODE.csproj           # .NET Framework 4.8, x64, Roslyn, AvalonEdit
    ├── PackageContents.xml       # AutoCAD bundle manifest
    ├── App.cs                    # IExtensionApplication: startup, libs resolver, gallery data
    ├── Ribbon/                   # AutoCODE tab and its panels
    ├── Commands/                 # AUTOCODE* commands and shared gallery actions
    ├── Core/                     # Command-context execution handler
    ├── Services/                 # Roslyn code compiler
    ├── UI/                       # Editor palette, scripts gallery, result dialog
    ├── Resources/                # Ribbon icons
    └── DefaultScripts/           # Sample scripts copied to %APPDATA%\AutoCODE\Scripts
```
