# AGENTS.md

Guidelines for AI coding agents working in `tentacle-cursor-windows`.

## Mandatory: Always Search Online for Latest Stable Versions
- **Never guess or rely on memorized version numbers.** Before adding, updating, or referencing any NuGet package, .NET SDK, or GitHub Action, **search online (or query official release APIs/registries)** to confirm the **latest stable version**.
- **GitHub Actions CI (`.github/workflows/*.yml`)**:
  - Use **only official `actions/*` actions** (e.g., `actions/checkout`, `actions/setup-dotnet`, `actions/cache`, `actions/upload-artifact`). Do not introduce third-party actions unless explicitly requested.
  - Always check the latest stable major release of each `actions/*` action online before editing workflows.
  - Keep Windows CI optimizations intact: `concurrency` cancellation, `fetch-depth: 1`, NuGet caching via `actions/cache`, Windows Defender workspace/NuGet exclusions, `DOTNET_CLI_TELEMETRY_OPTOUT=1`, parallel MSBuild (`-m`), `--no-restore`/`--no-build`, and parallel xUnit (`xunit.runner.json`).

## Architecture & Conventions
- Keep `TentacleCursor.Core` strictly cross-platform (`net8.0`, no Win32/WPF dependencies) so unit tests run fast on any OS.
- Keep all Win32 P/Invoke and UI Automation calls isolated in `TentacleCursor.App`.
- Always run UI Automation scans off the WPF render thread to maintain 60 FPS overlay rendering.
- Disambiguate `System.Windows.Media.*` vs `System.Drawing.*` types when both `UseWPF` and `UseWindowsForms` are enabled.

## Verification
- On Linux/macOS: `dotnet test tests/TentacleCursor.Core.Tests/TentacleCursor.Core.Tests.csproj -c Release`
- On Windows / GitHub CI (`windows-latest`): `dotnet build TentacleCursor.sln -c Release -m && dotnet test TentacleCursor.sln -c Release --no-build -m`
