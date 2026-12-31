# Tentacle Cursor for Windows

[![Windows CI](https://github.com/geobasinas/tentacle-cursor-windows/actions/workflows/ci.yml/badge.svg)](https://github.com/geobasinas/tentacle-cursor-windows/actions/workflows/ci.yml)

A lightweight Windows desktop utility built with **.NET 8 WPF** and **Windows UI Automation** that projects organic tentacle lines from your mouse cursor to nearby clickable buttons, hyperlinks, tabs, checkboxes, and menu items in the active window. Glide your cursor a short distance along a tentacle line to trigger the click automatically without pressing the mouse button.

## Download & Run
Download **`TentacleCursor-win-x64.exe`** from the [Releases](https://github.com/geobasinas/tentacle-cursor-windows/releases) page and double-click it — it is a **self-contained single-file executable** (no .NET runtime install needed).

> **SmartScreen note:** Because the binary is unsigned, Windows may show *"Windows protected your PC"* on first launch. Click **More info → Run anyway** (you can verify the file against `SHA256SUMS.txt`).

## Controls & High-DPI System Tray
- **Left-click tray icon** or press **`Ctrl+Alt+T`**: Toggle Active / Paused (tray icon switches between cyan and slate).
- **Right-click tray icon**: Toggle Active, toggle Glide-to-Click, or **Quit**.
- **Per-Monitor V2 High-DPI**: Crisp overlay and tray icon rendering on 100%–250% / 4K displays.

## How It Works
1. **Windows UI Automation Scanner** (`UiAutomationScanner.cs`): Runs on a throttled background thread to discover visible, enabled interactive controls in the foreground window without blocking the UI.
2. **Click-Through Transparent Overlay** (`OverlayWindow.xaml.cs`): A full-screen borderless WPF window configured with `WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE` so it never steals focus or intercepts mouse input.
3. **Tentacle Engine** (`TentacleCursor.Core`): Selects up to 5 nearby targets with angular deduplication and tracks your movement vector along each tentacle line. Crossing the trigger gate activates the target via UI Automation (`InvokePattern` / `TogglePattern` / `SelectionItemPattern`, with `SendInput` fallback).

## Build & Test Locally (Windows)
```powershell
dotnet restore TentacleCursor.sln
dotnet build TentacleCursor.sln -c Release --no-restore -m
dotnet test TentacleCursor.sln -c Release --no-build -m
```

## Cutting a Release
Push a semantic version tag (e.g. `git tag v1.0.0 && git push origin v1.0.0`) or trigger **Release Windows Single-File EXE** manually from the Actions tab.

## Companion Extension
Looking for a browser-only Chrome extension? See [tentacle-cursor-chrome](https://github.com/geobasinas/tentacle-cursor-chrome).
