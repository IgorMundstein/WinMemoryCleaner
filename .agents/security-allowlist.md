# WinMemoryCleaner (WMC) Security Allowlist

This is the closed list behind rule B6 in `AGENTS.md`. It names every native call, information class, control code, privilege, registry key, web address, and program that the code in `src/` may use. Anything not listed is denied. Change this list first, with the maintainer's approval, and the code second.

The scripts in `.github/scripts/` read the table below. Keep its four columns, one entry per row, and each value in backticks. The scripts skip `src/Test/`.

**Kind**
- `class`: number of a system information class.
- `control-code`: number of a device control code.
- `native`: `library!function` of a `DllImport`.
- `privilege`: name of a Windows privilege.
- `process`: program that WMC starts or ends, without `.exe`.
- `registry`: key path. The scripts compare it without the hive.
- `start-site`: source file that may call `Process.Start`.
- `url`: web address, spelled as in the code.

**State**
- `Allowed`: passes.
- `Remove in Track 1`: passes until Track 1, the updater rebuild, deletes the code and then the row.
- `Staged for Track 1`: fails until Track 1 changes the row to `Allowed`.

**Allowed only for** is for reviewers. If it names a file under `src/` in backticks, the scripts also limit the entry to that file.

| Kind | Value | State | Allowed only for |
|:---|:---|:---|:---|
| class | `21` | Allowed | `SystemFileCacheInformation`: set, to trim the file cache |
| class | `80` | Allowed | `SystemMemoryListInformation`: set, with commands 2 to 5 |
| class | `130` | Allowed | `SystemCombinePhysicalMemoryInformation`: set |
| class | `155` | Allowed | `SystemRegistryReconciliationInformation`: set |
| native | `advapi32!AdjustTokenPrivileges` | Allowed | WMC's own token and the three privileges below |
| native | `advapi32!LookupPrivilegeValue` | Allowed | The three privileges below |
| native | `dwmapi!DwmSetWindowAttribute` | Allowed | WMC's tray menu, attributes 33 and 34 |
| native | `kernel32!AttachConsole` | Allowed | The parent console, for the output of every command-line mode |
| native | `kernel32!CreateFile` | Allowed | `\\.\X:` of fixed drives, to flush them |
| native | `kernel32!FlushFileBuffers` | Allowed | Handles from `CreateFile` |
| native | `kernel32!GetStdHandle` | Allowed | Standard output, -11 |
| native | `kernel32!GlobalMemoryStatusEx` | Allowed | Memory totals |
| native | `kernel32!OpenProcess` | Allowed | Trimming a process, with access `0x1100` (`PROCESS_QUERY_LIMITED_INFORMATION` and `PROCESS_SET_QUOTA`, `winnt.h`). Never `lsass` |
| native | `kernel32!SetDefaultDllDirectories` | Allowed | `0x800` (`LOAD_LIBRARY_SEARCH_SYSTEM32`, `libloaderapi.h`), before anything else at start |
| native | `kernel32!SetSystemFileCacheSize` | Allowed | -1, -1, 0 |
| native | `ntdll!NtSetSystemInformation` | Allowed | The allowed classes above |
| native | `ntdll!RtlNtStatusToDosError` | Allowed | Error text |
| native | `psapi!EmptyWorkingSet` | Allowed | WMC itself, and processes that are not on the exclusion list |
| native | `user32!AllowSetForegroundWindow` | Allowed | A WMC process |
| native | `user32!DestroyIcon` | Allowed | WMC's own icons |
| native | `user32!FindWindow` | Allowed | WMC's window title |
| native | `user32!GetWindowThreadProcessId` | Allowed | WMC's window |
| native | `user32!RegisterHotKey` | Allowed | The user's hotkey |
| native | `user32!SetForegroundWindow` | Allowed | WMC's window |
| native | `user32!ShowWindowAsync` | Allowed | WMC's window, value 9 |
| native | `user32!UnregisterHotKey` | Allowed | The user's hotkey |
| native | `wintrust!WinVerifyTrust` | Allowed | The downloaded update, before it replaces the exe |
| privilege | `SeDebugPrivilege` | Allowed | Trimming processes one by one, when the exclusion list is not empty |
| privilege | `SeIncreaseQuotaPrivilege` | Allowed | Trimming the file cache |
| privilege | `SeProfileSingleProcessPrivilege` | Allowed | Classes 80 and 130 |
| process | `schtasks` | Allowed | The startup task `Windows Memory Cleaner` |
| process | `WinMemoryCleaner` | Allowed | Starting the updated exe, and ending other WMC processes |
| registry | `HKCU\SOFTWARE\WinMemoryCleaner` | Allowed | Read and delete, for migration only |
| registry | `HKCU\SOFTWARE\WinMemoryCleaner\ProcessExclusionList` | Allowed | Read and delete, for migration only |
| registry | `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Run` | Allowed | In the 32-bit view only: delete the value `Windows Memory Cleaner`. Never write |
| registry | `HKLM\SOFTWARE\WinMemoryCleaner` | Allowed | Read and write the values listed below. Read the old value `Path` only to finish an update that 3.0.2 started, and delete it |
| registry | `HKLM\SOFTWARE\WinMemoryCleaner\ProcessExclusionList` | Allowed | Read, write, and delete. Names are process names, and data is empty text |
| start-site | `src/Interop/ProcessRunner.cs` | Allowed | Every process start |
| url | `http://go.microsoft.com/fwlink/?LinkID=322105` | Allowed | Text of a build error. Never opened |
| url | `http://schemas.microsoft.com/developer/msbuild/2003` | Allowed | XML namespace. Never opened |
| url | `http://schemas.microsoft.com/expression/blend/2008` | Allowed | XML namespace. Never opened |
| url | `http://schemas.microsoft.com/SMI/2005/WindowsSettings` | Allowed | XML namespace. Never opened |
| url | `http://schemas.microsoft.com/windows/2004/02/mit/task` | Allowed | XML namespace. Never opened |
| url | `http://schemas.microsoft.com/winfx/2006/xaml` | Allowed | XML namespace. Never opened |
| url | `http://schemas.microsoft.com/winfx/2006/xaml/presentation` | Allowed | XML namespace. Never opened |
| url | `https://api.github.com/repos/IgorMundstein/WinMemoryCleaner` | Allowed | Version check of beta builds only, which reads `/releases?per_page=10` |
| url | `https://api.nuget.org/v3/index.json` | Allowed | Package restore during the build. Never opened by WMC |
| url | `https://github.com/IgorMundstein/WinMemoryCleaner` | Allowed | Browser links to the repository and its README, and the download of `/releases/download/<version>/WinMemoryCleaner.exe` |
| url | `https://github.com/sponsors/IgorMundstein` | Allowed | Browser link |
| url | `https://ko-fi.com/igormundstein` | Allowed | Browser link |
| url | `https://raw.githubusercontent.com/IgorMundstein/WinMemoryCleaner/main` | Allowed | Version check of stable builds, which reads `/src/Properties/AssemblyInfo.cs` |

## Not Checked by the Scripts
- **COM:** `IPersistFile`, `IShellLink`, and `ShellLink`, only for the Start Menu shortcut.
- **Environment:** the variable `WMC_OLD_PROCESS_ID` tells an updated exe which process started it. WMC trusts it only together with its own version as an argument.
- **Files:** WMC may read the file of its own startup task, `%SystemRoot%\System32\Tasks\Windows Memory Cleaner`.
- **Persistence:** the task `Windows Memory Cleaner`, the service `WinMemoryCleaner`, and the shortcut `Windows Memory Cleaner.lnk`. A copy whose name ends with `.new` never creates the task or the shortcut.
- **Programs:** start Windows programs by their full path in `%SystemRoot%\System32`. Open links through the shell. End only other `WinMemoryCleaner` processes. After an update, end only the process that started it, and only if it runs the same exe in the same session, started earlier, and is not in session 0, where services run.
- **Redirects:** HTTPS only, to `api.github.com`, `github.com`, or `*.githubusercontent.com`.
- **Registry keys that Windows writes for WMC,** under `HKLM\SYSTEM\CurrentControlSet\Services`: `EventLog\Application\Windows Memory Cleaner`, `EventLog\Application\WinMemoryCleaner`, and `WinMemoryCleaner`.
- **Registry values** in `HKLM\SOFTWARE\WinMemoryCleaner`: `AlwaysOnTop`, `AutoOptimizationInterval`, `AutoOptimizationMemoryUsage`, `AutoUpdate`, `CloseAfterOptimization`, `CloseToTheNotificationArea`, `CompactMode`, `CreateStartMenuShortcut`, `FontSize`, `Language`, `MemoryAreas`, `OptimizationKey`, `OptimizationModifiers`, `PositionLeft`, `PositionTop`, `RunOnPriority`, `RunOnStartup`, `ShowOptimizationNotifications`, `ShowVirtualMemory`, `StartMinimized`, `TrayIconBackgroundColor`, `TrayIconDangerColor`, `TrayIconDangerLevel`, `TrayIconOptimizeOnMiddleMouseClick`, `TrayIconOptimizingColor`, `TrayIconShowMemoryUsage`, `TrayIconTextColor`, `TrayIconUseTransparentBackground`, `TrayIconWarningColor`, `TrayIconWarningLevel`, and `UseHotkey`.
- **Reset script:** `docs/scripts/WMC-RESET-SETTINGS.reg` deletes `HKCU\SOFTWARE\WinMemoryCleaner` and `HKLM\SOFTWARE\WinMemoryCleaner`, and nothing else.
- **Revocation check:** while WMC checks the signature of a downloaded update, Windows may ask the servers named in the certificates, often over HTTP. WMC sends nothing to them itself.
- **Update files:** only beside the exe, as `<exe>.<version>.new` for the download and `<exe>.<date>-<time>.old` for the old version. WMC deletes both at a later start. It never downloads an update to `%TEMP%` or starts one from there, and it starts a new exe only if it still has the content that was checked.
- **Signer of official releases:** `CN=SignPath Foundation, O=SignPath Foundation, L=Lewes, S=Delaware, C=US`, issued by `GlobalSign GCC R45 CodeSigning CA 2020`. The current thumbprint is `9D201FB199626ABE7DA32FBE47013FC023670F9B`, valid until 2027-09-07.
