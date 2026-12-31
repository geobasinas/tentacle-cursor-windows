# Tentacle Cursor for Windows

[![Windows CI](https://github.com/geobasinas/tentacle-cursor-windows/actions/workflows/ci.yml/badge.svg)](https://github.com/geobasinas/tentacle-cursor-windows/actions/workflows/ci.yml)

A lightweight Windows desktop utility built with **.NET 8 WPF** and **Windows UI Automation** that projects organic tentacle lines from your mouse cursor to nearby clickable buttons, hyperlinks, tabs, checkboxes, and menu items in the active window. Glide your cursor a short distance along a tentacle line to trigger the click automatically without pressing the mouse button.

## How It Works
1. **Windows UI Automation Scanner** (`UiAutomationScanner.cs`): Runs on a throttled background thread to discover visible, enabled interactive controls in the foreground window without blocking the UI.
2. **Click-Through Transparent Overlay** (`OverlayWindow.xaml.cs`): A full-screen borderless WPF window configured with `WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE` so it never steals focus or intercepts mouse input.
3. **Tentacle Engine** (`TentacleCursor.Core`): Selects up to 5 nearby targets with angular deduplication and tracks your movement vector along each tentacle line. Crossing the trigger gate activates the target via UI Automation (`InvokePattern` / `TogglePattern` / `SelectionItemPattern`, with `SendInput` fallback).
4. **System Tray & Global Hotkey**: Press `Ctrl+Alt+T` anytime to toggle active/inactive, or right-click the system tray icon to toggle Glide-to-Click or exit.

## Download
Download the prebuilt `TentacleCursor.exe` (`tentacle-cursor-windows-x64`) from the latest passing run in the [GitHub Actions](https://github.com/geobasinas/tentacle-cursor-windows/actions) tab (requires the .NET 8 Desktop Runtime on Windows).

## Build & Test Locally (Windows)
```powershell
dotnet restore TentacleCursor.sln
dotnet build TentacleCursor.sln -c Release --no-restore -m
dotnet test TentacleCursor.sln -c Release --no-build -m
```

## Project Structure
```text
├── TentacleCursor.sln
├── Directory.Build.props
├── src/
│   ├── TentacleCursor.Core/          # Cross-platform geometry & glide-to-click engine
│   └── TentacleCursor.App/           # WPF click-through overlay, Win32 P/Invoke & UI Automation
├── tests/
│   ├── TentacleCursor.Core.Tests/    # xUnit tests for TentacleCursor.Core
│   └── TentacleCursor.Windows.Tests/ # Real Windows STA UI Automation integration tests
└── .github/workflows/ci.yml          # Optimized Windows CI using official GitHub Actions
```

## Companion Extension
Looking for a browser-only Chrome extension? See [tentacle-cursor-chrome](https://github.com/geobasinas/tentacle-cursor-chrome).
