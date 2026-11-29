# Bidoof

A lightweight, windowless Windows system tray app that plays a 3-second chime when an Antigravity or GitHub Copilot agent finishes a task and is ready for you to review.

## Features

- **No window / background-only**: Lives exclusively in the Windows system tray (bottom-right `^` hidden icons area).
- **Simple tray menu**:
  - **Turn On / Turn Off** (also toggles on double-click of the tray icon)
  - **Test Sound (3s)**
  - **Start with Windows**
  - **Close App**
- **3-second built-in chime**: Synthesized in memory (no external audio files needed). Optionally drop a custom `sound.wav` next to `Bidoof.exe` to use your own sound.
- **Automatic Antigravity hook integration**: Registers a global `Stop` hook in `~/.gemini/config/hooks.json`.
- **Automatic GitHub Copilot hook integration**: Registers a personal `agentStop` hook in `%USERPROFILE%\.copilot\hooks\bidoof-notify.json` (or `%COPILOT_HOME%\hooks\bidoof-notify.json` if `COPILOT_HOME` is set). This works with GitHub Copilot agent sessions in VS Code when the session target is **Copilot**. Restart VS Code after starting Bidoof so the hook is loaded.
- **Visual Studio**: GitHub Copilot hooks are not currently documented as supported in Visual Studio, so Bidoof cannot automatically detect when a Visual Studio agent turn finishes.

## Build & Run

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows\Bidoof.exe
```

## Windows Installer

The GitHub Actions workflow builds a self-contained x64 installer whenever code is pushed to `main`. Download `Bidoof-Setup.exe` from the **Artifacts** section of the successful workflow run. The installer is per-user and does not require administrator privileges.

The executable includes descriptive file properties (product, company, description, and version). These are not a digital signature and do not establish a verified publisher. Smart App Control requires a trusted code-signing certificate; without one, Windows may continue to block the installer or executable.

Pushing a version tag such as `v1.0.1` also creates a GitHub Release with the installer attached.

To build the installer locally, publish the app and compile `installer.iss` with Inno Setup 6:

```powershell
dotnet publish .\Bidoof.csproj -c Release -r win-x64 --self-contained true -o publish /p:PublishSingleFile=true
iscc .\installer.iss
```

The installer starts Bidoof after setup. Antigravity hook notifications require Node.js to be installed; VS Code Copilot notifications use the built-in Windows PowerShell.
