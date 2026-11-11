# Little Menace

A customizable companion for **MSTU 5013 — Designing for Feeling**. The project explores companionship, surprise, playful frustration, and relief through combined inputs.

## Current status

**The Windows desktop companion is intentionally disabled.** Its running process and the temporary photo backdrop were stopped, and its Desktop shortcut was removed. No startup entry was found.

The tracked `desktop/desktop-disabled.flag` keeps the current Windows executable from opening a window. The downloadable Windows package includes this flag too. Cloning, downloading, or building the project does not start the companion.

## What is saved here

| Location | Contents |
| --- | --- |
| `dist/` | Browser playground, live interaction map, build guide, and source viewer |
| `desktop/` | Native Windows companion source, build script, instructions, and disabled flag |
| `downloads/little-menace-windows.zip` | Compiled Windows app and source, disabled by default |
| `prototype-photos/04-interaction-map.jpg` | Interaction-map screenshot for the class check-in |
| `prototype-photos/PhotoBackdrop.cs` | Source for the temporary screenshot presentation background |

## Browser demo

Open `dist/index.html` in a browser. This version runs inside its webpage and is independent of the disabled desktop companion.

The three views are **Playground**, **Interaction map**, and **Build it**. Characters include a cat, a vampire, and a ghost, with an option to use your own picture. The source viewer and six-step guide explain the implementation.

## How the triggers combine

- Eight seconds without a tap + mischief of at least 60 + quiet mode off → a prank.
- Eight seconds without a tap + mischief below 60 → a gentle request for attention.
- Quiet mode → quiet company, with pranks and sound suppressed.
- A tap → a reaction, a random 5–10 second break, and a return.
- Three quick taps → a more dramatic reaction.
- Pause → stopped movement and behavior timers.

The browser version simulates tab stealing. The native version uses movement, speech bubbles, and dismissible meme cards. It does not close other applications, modify user files, open YouTube, or change system volume.

## Desktop source and build

The Windows app uses C# and WPF with the Windows .NET Framework. Its three source files separate the rules (`Behavior.cs`), artwork (`BuddyArt.cs`), and window/event behavior (`LittleMenace.cs`).

From PowerShell in the project folder:

```powershell
& .\desktop\build.ps1
```

Building does not launch the app. Keep `desktop-disabled.flag` beside the executable to keep it disabled.

Run `./package-desktop.ps1` in PowerShell to rebuild the disabled Windows download.

If you later decide to use the desktop companion again, remove the flag beside the executable, then open `LittleMenace.exe` manually. There is no automatic startup registration. Right-click the buddy or its tray icon to quit.

## Validation

Browser behavior checks:

```powershell
node --test test-logic.cjs
```

Desktop checks run without opening the companion:

```powershell
Start-Process .\desktop\LittleMenace.exe -ArgumentList '--self-test' -WindowStyle Hidden -Wait
Get-Content .\desktop\self-test.txt
```

To refresh the browser source viewer after editing, run `node prepare.cjs`. The browser ZIP can be refreshed with `python package.py` when Python is available.

The local `verification/` folder, temporary logs, loose executables, and deployment archives are excluded from Git. The app source and the disabled Windows download are preserved in the repository.
