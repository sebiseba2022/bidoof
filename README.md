# Bidoof

A lightweight, windowless Windows system tray app that plays a 3-second chime whenever your AI agent (Antigravity IDE, Antigravity CLI, or any agent session using Antigravity hooks) finishes a task and is ready for you to review.

## Features

- **No window / background-only**: Lives exclusively in the Windows system tray (bottom-right `^` hidden icons area).
- **Simple tray menu**:
  - **Turn On / Turn Off** (also toggles on double-click of the tray icon)
  - **Test Sound (3s)**
  - **Start with Windows**
  - **Close App**
- **3-second built-in chime**: Synthesized in memory (no external audio files needed). Optionally drop a custom `sound.wav` next to `Bidoof.exe` to use your own sound.
- **Automatic Antigravity hook integration**: On startup, registers a global `Stop` hook in `~/.gemini/config/hooks.json` so every Antigravity chat/conversation notifies Bidoof when the agent finishes (ignoring manual cancellations and non-idle background waits).

## Build & Run

```powershell
dotnet build -c Release
.\bin\Release\net10.0-windows\Bidoof.exe
```
