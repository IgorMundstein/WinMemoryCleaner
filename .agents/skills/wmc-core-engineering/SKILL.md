---
name: wmc-core-engineering
description: Enforces WinMemoryCleaner (WMC) Microsoft C#/.NET engineering standards, WPF MVVM architecture, Win32/NTAPI P/Invoke discipline, anti-AV false-positive hygiene, headless Windows Service isolation, localization/RTL, updater safety, and minimum test coverage under src/. Use when implementing features, fixing bugs, or reviewing code in src/. Trigger with "implement", "fix", "p/invoke", "updater", "tray icon", "mvvm", "localization", "windows service", "coverage", or "test".
license: GPL-3.0-only
metadata:
  author: IgorMundstein
  version: "2.3"
---

# WinMemoryCleaner (WMC) Core Engineering

Deliver minimal, deterministic C#/.NET changes aligned with official Microsoft standards, zero runtime dependencies, and strict test coverage.

`Protected Surfaces` in `AGENTS.md` overrides this skill. Pass it, and the origin of the request, to any skill or agent you call.

## Mandatory Procedure
1. Read `src/WinMemoryCleaner.csproj` and `.editorconfig` first to confirm `<TargetFrameworkVersion>`, `<LangVersion>`, `<TreatWarningsAsErrors>`, `file_header_template`, active `CAxxxx`/`IDE00xx` warnings, and item includes.
2. Verify all C# language features, BCL APIs, WPF behaviors, and OS support rules against official Microsoft documentation for the active target framework (never introduce syntax unsupported by `<LangVersion>`—including expression-bodied properties/accessors/indexers while `LangVersion` is `4`).
3. Enforce clean layering, formatting, and Microsoft design patterns:
   - Centralize constants in `src/Core/Constants.cs` (zero magic strings) and isolate OS checks behind `IOperatingSystem` and `OperatingSystemService.cs`.
   - Include the standard `.editorconfig` SPDX header on every `.cs` file and never leave blank lines immediately after `{`, immediately before `}`, or consecutive blank lines.
   - Keep `src/Core/`, `src/Interop/`, `src/Model/`, and `src/Service/` (`HotkeyService.cs`, `MemoryService.cs`, `NotificationService.cs`, `OperatingSystemService.cs`) decoupled from WPF `View` types so `src/WindowsService/WinService.cs` and tests run headlessly.
   - Prefer early returns, single responsibility, explicit accessibility modifiers (except `interface` members under `LangVersion` < 8), and DI registration via `src/Core/DependencyInjection.cs` and `src/Interfaces/`.
4. Protect critical subsystems:
   - Localization and UI (`src/View/`, `src/ViewModel/`, `src/Core/Themer.cs`, `src/Resources/Localization/`, `src/Model/Localization.cs`): Keep all 32 localization JSON files strict UTF-8 without BOM or mojibake markers, alphabetically ordered keys, verified RTL languages (`Arabic.json`, `Hebrew.json`, `Persian.json`), clean `NotifyIcon` disposal so hiding the tray icon never orphans a running window, paired Views/ViewModels (`MainWindow`, `MessageDialog`, `SupportWindow`), and alphabetical `<Compile>`/`<Page>`/`<EmbeddedResource>` entries in `src/WinMemoryCleaner.csproj`.
   - Self-Updater and Startup (`src/Core/Updater.cs`, `src/Core/UpdateInstaller.cs`, `src/Core/Migrator.cs`, `src/Core/Settings.cs`): Download only from official GitHub Releases HTTPS URLs, and only to a file beside the exe, never to `%TEMP%`. Check the download before the swap, and start the locked exe only if it still has the content that was checked. Never read the version of the exe after the swap, because Windows still returns the version of the running one. Swap with renames inside WMC, never with `cmd`, `ping`, `taskkill`, `timeout`, or another program, and bring the old exe back if a step fails. After an update, end only the old window process that `IsOldProcess` confirms, never the service. Never create the Scheduled Task or the shortcut from a `.new` copy.
5. Check whether the change affects `README.md`, `CHANGELOG.md`, `docs/`, or `.github/` templates/workflows, and flag or update synchronized layers if requested.
6. Execute the Quality and Testing Gate before finishing.

## Quality and Testing Gate
- Add or update deterministic NUnit 2.6.4 unit tests in `src/Test/` (reusing `Mocker.cs`) covering happy paths, boundary conditions, failure paths, and regressions, always restoring Registry/global settings in `try`/`finally` blocks.
- Build `src/WinMemoryCleaner.sln` in `Debug`, `Release`, and `Test` (mind `CS3001`/`CS3003` differences and Administrator shell requirement for `CheckAdministrator`) with zero warnings and zero errors.
- Enforce at least 80% line and branch code coverage on all new or modified testable code (`Command`, `Converters`, `Core`, `Model`, `Service`, `ViewModel`), and never lower existing coverage.
- Give every new native call, process start, and .NET member that reaches the PC its fake in `src/Test/Fakes/` in the same commit. A fake only calls `HostFakes.Record` and returns a fixed result, and tests read the calls with `HostFakes.GetCalls`. Add a new .NET type to the list in `src/Test/HostIsolationTests.cs` too.
- Keep `LocalizationTests.cs` and `ReflectionCoverageTests.cs` passing whenever localization keys, models (`ProcessResult.cs`, `Theme.cs`), services, or ViewModels change.
- Run the entire NUnit suite with `.github/scripts/invoke-build-and-test.ps1` (only the `Test` configuration contains it) and report exact pass/fail counts and coverage gaps if any code path cannot be unit-tested (e.g., direct kernel P/Invoke).

## Security and P/Invoke Safety
- Avoid patterns that trigger antivirus heuristics (dynamic assembly emission, obfuscation, executing dropped binaries from `%TEMP%`, or hidden PowerShell/cmd invocations).
- Capture `Marshal.GetLastWin32Error()` immediately after failing Win32 calls marked `SetLastError = true` in `src/Interop/NativeMethods.cs` and `src/Interop/ShellInterop.cs`.
- Guard version-specific Win32/NTAPI entry points cleanly via `IOperatingSystem` / `OperatingSystemService` to prevent `EntryPointNotFoundException` across supported OS versions.
- Log structured diagnostics via `src/Core/Logger.cs`; never silently swallow native or security exceptions.
- Release unmanaged handles and memory deterministically (`try`/`finally` or `IDisposable`, complying with `CA1001`, `CA2000`, `CA2215`).
- Validate all CLI arguments, registry values, file paths, and external responses to prevent path traversal or privilege abuse (`CA1062`, `CA5350`, `CA5351`).
