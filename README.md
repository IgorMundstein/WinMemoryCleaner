# Windows Memory Cleaner

[![](https://img.shields.io/badge/WINDOWS-Vista%20%E2%80%93%2011-blue?style=for-the-badge)](#windows-memory-cleaner) [![](https://img.shields.io/badge/SERVER-2008%20%E2%80%93%202025-blue?style=for-the-badge)](#windows-memory-cleaner) [![](https://img.shields.io/github/license/IgorMundstein/WinMemoryCleaner?color=2ea44f&style=for-the-badge)](/LICENSE) [![](https://img.shields.io/github/downloads/IgorMundstein/WinMemoryCleaner/total?color=orange&style=for-the-badge)](https://github.com/IgorMundstein/WinMemoryCleaner/releases/latest)

WMC is a free, open-source, portable Windows GUI, CLI, and Windows Service interface to native Windows memory management APIs (`EmptyWorkingSet`, `FlushFileBuffers`, `NtSetSystemInformation`, and `SetSystemFileCacheSize`)—an automatable, lightweight open-source counterpart to Microsoft Sysinternals RAMMap's **Empty** menu. It requires no installation, has zero external runtime dependencies, and requires administrator privileges to call privileged kernel memory APIs.

[![](./docs/assets/images/main-window.png)](#windows-memory-cleaner)

## 🔒 Security, Verifiable Builds & Official Sources Only

> **⚠️ Administrator Privilege Warning — Never Rely on Blind Trust:** WinMemoryCleaner runs with **Administrator privileges** to invoke native Windows memory APIs. The maintainer has **zero control** over third-party download portals, mirror sites, repacks, forums, or YouTube links where malicious actors distribute malware or infostealers disguised as `WinMemoryCleaner.exe`.

### Official Distribution Channels Only

Download WinMemoryCleaner **exclusively** from these official sources:

- **GitHub Releases:** [github.com/IgorMundstein/WinMemoryCleaner/releases](https://github.com/IgorMundstein/WinMemoryCleaner/releases)
- **Official Website:** [winmemorycleaner.com](https://winmemorycleaner.com/)
- **WinGet:** `IgorMundstein.WinMemoryCleaner`
- **Chocolatey:** `winmemorycleaner`
- **Scoop:** `extras/winmemorycleaner`

### Verifiable Supply-Chain Provenance

- **Public CI/CD Builds Only:** Official executables are compiled exclusively by public GitHub Actions workflows ([release.yml](/.github/workflows/release.yml)) directly from this auditable open-source repository—never manually compiled and uploaded from a personal machine.
- **SignPath Code Signing:** Every official release since v3.0.0 is digitally signed via [SignPath Foundation](https://about.signpath.io/product/open-source) directly from verified CI artifacts.
- **Published Checksums:** Releases publish SHA-256 checksums (`checksums.txt`) so you can verify file integrity independently.

### How to Verify Your Download

**Non-technical users (Windows Explorer):**
1. Right-click `WinMemoryCleaner.exe` → **Properties** → **Digital Signatures**.
2. Confirm a valid signature from **SignPath Foundation** (click **Details** to verify *"This digital signature is OK"*).

**Power users (PowerShell):**
```powershell
Get-AuthenticodeSignature .\WinMemoryCleaner.exe
Get-FileHash .\WinMemoryCleaner.exe -Algorithm SHA256
```
Compare the SHA-256 hash against the official `checksums.txt` attached to the GitHub Release, and confirm `Status` is `Valid`.

## 🧠 How Windows Memory Works — When You Need This (and When You Don't)

**Be realistic about modern Windows:** On Windows 10 and Windows 11, the OS memory manager already handles RAM effectively for most everyday workloads. Memory listed in the **Standby List** is **Available RAM**—Windows caches recently used files and code there so programs reopen quickly, and the kernel reclaims Standby pages in microseconds without disk I/O whenever an application needs RAM.

- **When you do NOT need this:** Running aggressive or periodic scheduled cleaning on a healthy PC usually *hurts* responsiveness rather than helping. Discarding useful read cache forces soft/hard page faults, CPU spikes, and extra disk reads when applications reload evicted data. **Avoid blind scheduled or startup cleaning unless you have a specific, measured issue.**
- **When WinMemoryCleaner IS practically useful:**
  - **Memory-leaking apps or poorly optimized C++ libraries:** While the real fix belongs to the leaking application and trimming working sets does **not** reduce Windows Commit Charge, on-demand trimming can act as a practical band-aid that buys time before freezes or restarts.
  - **Standby List contention in heavy workloads:** Heavy browser/AI sessions or asset-streaming games that experience Standby List allocation contention.
  - **Older or low-RAM hardware:** Systems worldwide running 4–16 GB of RAM or legacy Windows versions where manual cache control helps recover headroom before launching a demanding task.
  - **Deterministic cold-start I/O diagnostics and benchmarks:** Scriptable CLI/Service cache flushing for repeatable cold-cache storage or application startup measurements.

### Which Memory Areas Should I Select?

- **Safe, balanced defaults (enabled out of the box):** `Combined Page List`, `Registry Cache`, `Standby List (low priority)`, `System File Cache`, and `Working Set` — lower-impact areas that reclaim unused working set and lowest-priority cache while preserving hot Standby cache and avoiding forced disk write flushes.
- **Aggressive / disk-I/O opt-in areas (unchecked by default):**
  - `Modified File Cache` and `Modified Page List` flush dirty buffers/pages to disk, causing synchronous disk write I/O and extra SSD wear—enable only when specifically needed.
  - `Standby List` (full) wipes *all* cached Standby pages, causing hard page faults and slower disk re-reads when apps or files reopen; mutually exclusive with `Standby List (low priority)`.

## 💾 Download

[![](https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fapi.github.com%2Frepos%2FIgorMundstein%2FWinMemoryCleaner%2Freleases%2Flatest&query=%24.tag_name&label=Release&style=for-the-badge)](https://github.com/IgorMundstein/WinMemoryCleaner/releases/latest/download/WinMemoryCleaner.exe)

### 🍫 [Chocolatey](https://community.chocolatey.org/packages/winmemorycleaner)

```cmd
choco install winmemorycleaner
```

### 🍦 [Scoop](https://scoop.sh/#/apps?q=winmemorycleaner&o=true&dm=true&n=true)

```cmd
scoop bucket add extras
```

```cmd
scoop install extras/winmemorycleaner
```

### 📦 [WinGet](https://winstall.app/apps/IgorMundstein.WinMemoryCleaner)

```cmd
winget install IgorMundstein.WinMemoryCleaner
```

## 🚀 Features

| Feature | Description |
|:---|:---|
| **Always&nbsp;on&nbsp;Top** | Pins the main application window so it is always visible above other windows. |
| **Auto&nbsp;Optimization** | Optional scheduled cleaning by interval (`Every X hours`) or free physical RAM threshold (`When free physical memory is below X percent`). Disabled by default. |
| **Auto&nbsp;Update** | Automatically checks for new official GitHub releases every 24 hours. |
| **Close&nbsp;after&nbsp;Optimization** | Automatically closes the application after a memory optimization completes. |
| **Close&nbsp;to&nbsp;Notification&nbsp;Area** | Minimizes the app to the system tray instead of closing when the 'X' button is clicked. |
| **Compact&nbsp;Mode** | Collapses the main window into a minimal view for at-a-glance memory monitoring. |
| **Font&nbsp;Size&nbsp;Adjustment** | Adjusts UI font size for different screen sizes and DPI settings. |
| **Global&nbsp;Hotkey** | Triggers a manual optimization from anywhere with a customizable hotkey (default `CTRL+SHIFT+M`, disabled by default). |
| **Hotkey&nbsp;Toggle** | Enables or disables the global optimization hotkey independently. |
| **Multi-Language&nbsp;Support** | Albanian, Arabic, Bulgarian, Chinese (Simplified), Chinese (Traditional), Dutch, English, French, German, Greek, Hebrew, Hindi, Hungarian, Indonesian, Irish, Italian, Japanese, Korean, Macedonian, Norwegian, Persian, Polish, Portuguese (Brazil), Portuguese (Portugal), Russian, Serbian (Cyrillic), Serbian (Latin), Slovenian, Spanish, Tamil, Thai, Turkish, and Ukrainian. |
| **Process&nbsp;Exclusion&nbsp;List** | Excludes listed processes from **Working Set** trimming (global kernel lists such as Standby List or System File Cache are unaffected). |
| **Run&nbsp;on&nbsp;Low&nbsp;Priority** | Lowers WMC's process priority during optimization to reduce UI/system contention. |
| **Run&nbsp;on&nbsp;Startup** | Optional Windows Task Scheduler integration to launch at logon (disabled by default). |
| **Show&nbsp;Optimization&nbsp;Notifications** | Shows the result of each optimization in the system tray. |
| **Show&nbsp;Virtual&nbsp;Memory** | Displays virtual memory (system commit charge / pagefile limit) usage in the main window and tray tooltip. |
| **Start&nbsp;Menu&nbsp;Shortcut** | Creates a Start Menu shortcut for quick access to the executable. |
| **Start&nbsp;Minimized** | Starts in the system tray. Click the tray icon or launch WMC again to open the window. |
| **Tray&nbsp;Icon&nbsp;Customization** | Customizes tray icon colors (background, text, warning, danger, optimizing), optional live memory percentage icon, thresholds, and middle-click trigger. |

### ↕️ Compact Mode

The Compact Mode feature allows you to collapse the main window into a minimal view for at-a-glance monitoring. By clicking the arrow next to the minimize button, the UI shrinks to show only the most essential memory statistics and controls. This mode is ideal for users who want to keep an eye on their system’s memory usage without occupying much screen space. Toggle Compact Mode on or off at any time to suit your workflow.

[![](./docs/assets/images/main-window-compact.png)](#%EF%B8%8F-compact-mode)

### 🔔 System Tray (Notification Area)

The application provides quick access and information directly from the system tray.

- **Menu**: A right-click menu offers quick access to trigger an optimization or exit the application.

  - Optimize
  - Exit

- **Notification**: If enabled, the notification shows what triggered the optimization and how much available memory changed during the run. A negative value means less memory was available afterward. If WMC could not optimize all selected memory areas, the same details appear with a warning.

  [![](./docs/assets/images/notification.png)](#-system-tray-notification-area)

- **Tray Icon Customization**: The tray icon can be configured to:

  - Customize background, danger, optimizing, text, and warning colors
  - Display real-time physical memory usage instead of the app logo
  - Enable middle mouse click to trigger optimization
  - Set danger and warning level thresholds that automatically change icon colors
  - Use transparent background when showing memory usage
  - Visual rotation effect during optimization

## 🧬 Technical Deep Dive: How It Works

WinMemoryCleaner provides a lightweight interface for native Windows memory management APIs (`EmptyWorkingSet`, `FlushFileBuffers`, `NtSetSystemInformation`, and `SetSystemFileCacheSize`)—similar to Microsoft Sysinternals **RAMMap**'s *Empty* menu, with GUI, CLI, and Windows Service automation. Each memory area has concrete OS support requirements and real trade-offs (hover over any area in the app for localized in-app details):

| Memory Area | Default | Description & Trade-offs | Windows | Server |
| :--- | :---: | :--- | :---: | :---: |
| **Combined&nbsp;Page&nbsp;List** | On | Triggers Windows memory page combining to merge identical physical memory pages. Low impact; may briefly increase CPU usage while Windows scans and merges pages. | 8+ | 2012+ |
| **Modified&nbsp;File&nbsp;Cache** | Off | **Aggressive:** Flushes pending file-system cache buffers to disk across all fixed volumes. Causes synchronous disk write I/O and extra SSD wear; use only when needed. | Vista+ | 2008+ |
| **Modified&nbsp;Page&nbsp;List** | Off | **Aggressive:** Writes dirty RAM pages to disk (pagefile or mapped files) and moves them to the Standby List. Triggers disk write I/O and SSD wear; does not free RAM on its own without clearing Standby. | Vista+ | 2008+ |
| **Registry&nbsp;Cache** | On | Flushes idle registry hive data from memory via Windows registry reconciliation. Low impact; subsequent registry lookups may reload flushed keys from disk. | 8.1+ | 2012 R2+ |
| **Standby&nbsp;List** | Off | **Aggressive:** Discards all cached Standby List pages from RAM. Standby memory is already available cache; clearing it forces hard page faults and slower disk re-reads when apps or files reopen. | Vista+ | 2008+ |
| **Standby&nbsp;List&nbsp;(low&nbsp;priority)** | On | Discards only the lowest-priority cached pages from the Standby List while preserving higher-priority hot cache. Gentler than clearing the full Standby List; evicted data reloads from disk if needed again. | Vista+ | 2008+ |
| **System&nbsp;File&nbsp;Cache** | On | Trims the Windows system file cache working set to reclaim cached RAM. Recently accessed system files may need to be re-read from disk, causing temporary I/O overhead. | Vista+ | 2008+ |
| **Working&nbsp;Set** | On | Trims memory from user-mode and system working sets, moving unused pages to Standby or Modified lists. Respects the Process Exclusion List; does not reduce Commit Charge and triggers soft/hard page faults when apps re-access trimmed pages. | Vista+ | 2008+ |

## 🔎 Observing Native API Execution in Resource Monitor

You can inspect what each Windows API call actually changes using Windows' built-in **Resource Monitor**:

1. Open Resource Monitor (`resmon.exe`) and switch to the **Memory** tab.
2. Observe the blue **Standby** segment (cached files/data already counted as *Available* memory) and the light green **Free** segment (unallocated, empty RAM).
3. In WinMemoryCleaner, select only `Standby List` and click `Optimize`.
4. The blue **Standby** segment drops and shifts into the light green **Free** segment.

> **Important Clarification:** Seeing **Standby** (blue) convert into **Free** (light green) only proves that the native Windows API call executed—it is **not** an automatic performance gain. Free RAM sits idle, whereas Standby RAM is instantly reusable cache that Windows reclaims in microseconds when needed. Use full Standby clearing deliberately (for example, during cold-cache I/O benchmarks or specific Standby contention issues), not blindly on a short timer.

## 🔒 Trust & Integrity

We understand that users are rightfully skeptical of system utilities. This project is built on a foundation of verifiable trust and transparency.

### 🔑 Automated & Secure Builds (CI/CD)

Every official release of WinMemoryCleaner is built, signed, and published automatically by a **CI/CD pipeline using GitHub Actions**. The entire process is defined in the public [release.yml](/.github/workflows/release.yml) workflow file in this repository. This ensures that the distributed executables are compiled directly from the source code hosted on GitHub, eliminating the potential for manual error or intervention.

### 🔑 Verifiable Code Signing

Since version 3.0.0, we have been digitally signing our files through [SignPath.io](https://about.signpath.io/product/open-source) using a free certificate provided under the [SignPath Terms of Use](https://signpath.org/terms). The project received the certificate in recognition of its popularity and public value in the open-source community. This process ensures that we distribute authentic files that have not been tampered with.

A digital signature proves two things:
* **Authenticity:** The publisher of the file is who they say they are.
* **Integrity:** The file has not been altered or tampered with since it was signed.

You can verify the signature by right-clicking the `.exe` -> `Properties` -> `Digital Signatures`

[![](./docs/assets/images/digital-signature.png)](#-trust--integrity)

### 🔑 Microsoft Defender SmartScreen

Even with a valid digital signature, Microsoft Defender SmartScreen may initially flag a new release with a "Windows protected your PC" warning.

[![](./docs/assets/images/microsoft-defender-smart-screen.png)](#-microsoft-defender-smartscreen)

This happens because the application is new and has not yet built a strong reputation with Microsoft. This is a standard, reputation-based security measure. By running the app, you help it build a positive reputation, which will cause this warning to disappear more quickly for other users. We appreciate your trust and understanding.

### 🔑 Independent Security Scans

Each new version is automatically submitted for analysis to leading security platforms, including VirusTotal and Hybrid Analysis, to ensure it is free from threats.

## 💻 Automation & Deployment

You must run these headless operations with administrator privileges.

### 🔳 Console Mode

Run optimizations silently for scripting and automation. Use any combination of the following arguments:

- `/CombinedPageList`
- `/ModifiedFileCache`
- `/ModifiedPageList`
- `/RegistryCache`
- `/StandbyList` or `/StandbyListLowPriority`
- `/SystemFileCache`
- `/WorkingSet`

**> Command-line example:**

```cmd
{path}\WinMemoryCleaner.exe /ModifiedFileCache /StandbyList /WorkingSet
```

#### Exit codes

Since version 3.1.0, an optimization, `/Install`, and `/Uninstall` print their result and return an exit code that scripts can check:

| Exit code | Meaning |
| :---: | :--- |
| `0` | Success. Memory areas that your version of Windows does not have are skipped. |
| `1` | Failure, for example because a memory area was not optimized or an argument is unknown. |

Command Prompt and PowerShell do not wait for a program with a window, such as WMC. To get the exit code, use one of these commands:

**> Command Prompt:**

```cmd
start "" /wait "{path}\WinMemoryCleaner.exe" /SystemFileCache /WorkingSet
echo %ERRORLEVEL%
```

**> PowerShell:**

```powershell
$wmc = Start-Process "{path}\WinMemoryCleaner.exe" "/SystemFileCache /WorkingSet" -Wait -PassThru
$wmc.ExitCode
```

#### Unknown arguments

Since version 3.1.0, an unknown argument, such as a typo, is an error. WMC prints it, writes [event 900](#-view-application-logs), and returns `1` without doing anything else. Earlier versions ignored it and could open the app instead.

This also applies to two names from version 2.x. Replace them in your scripts:

- `/ProcessesWorkingSet` is now `/WorkingSet`
- `/SystemWorkingSet` is now `/SystemFileCache`

### ⚙️ Windows Service Mode

For continuous, hands-off optimization, install the application as a background service. You can still open the application (GUI) and change the settings. The service applies the changes within a minute.

✅ **Install Service:**
```cmd
{path}\WinMemoryCleaner.exe /Install
```

❌ **Uninstall Service:**
```cmd
{path}\WinMemoryCleaner.exe /Uninstall
```

#### Protected folder

The service runs with full system rights. For your security, `/Install` refuses to continue if the `.exe` file or its folder can be changed without administrator rights. This is normal for your `Downloads` folder, and for Scoop and WinGet packages in your user folder.

1. **Copy** `WinMemoryCleaner.exe` to a folder that only administrators can change, such as `C:\Program Files\WinMemoryCleaner`.
2. Run `/Install` from that folder.

Do not move the file, because a moved file keeps its old owner and permissions. If you already moved it, delete it and copy a new download to the folder. Resetting its permissions with `icacls` is not enough, because you would still own the file.

#### What to expect

- `/Install` turns on Auto Optimization every 24 hours and when free physical memory is below 10 percent, unless you have already set other values. It also selects the default memory areas, turns on Run on Low Priority, and turns off Run on Startup and Show Optimization Notifications.
- If the service is already installed, `/Install` and `/Uninstall` also close an open WMC window, but no other program. If another program still uses the old service, the command fails and tells you what to close.
- In scripts, check the [exit code](#exit-codes) instead of the printed text, because the .NET installer also prints its own text.
- The .NET installer writes `WinMemoryCleaner.log` to the current folder and `WinMemoryCleaner.InstallState` next to the `.exe` file.

## 🔧 Troubleshooting

### ⚠️ Application flagged as Malware/Virus:

One of the reasons for this **false alarm** is that the application adds entries to the registry and creates a scheduled task to run at startup. Windows doesn't suggest letting applications with administrator privileges run at startup. I understand that, but this is the required method for this functionality. I apologize, but the application cannot perform a deep memory clean without administrator privileges.

This is a common issue that persists with every new app version. I constantly submit the executable to Microsoft. Usually, it takes up to 72 hours for Microsoft to remove the detection.

**Solutions:**

- **Recommended: Use a Package Manager** — If you frequently encounter false positive detections, auto-update issues, or SmartScreen warnings, we **strongly recommend** installing via [Chocolatey](#-chocolatey), [Scoop](#-scoop), or [WinGet](#-winget). These package managers provide:

  - Automated update mechanisms that bypass Windows security warnings
  - Community-verified distribution channels
  - No manual download/verification steps required
  - Reduced exposure to false positive antivirus flags
  - Simplified version management with single-command updates

  **Example update commands:**

  ```cmd
  choco upgrade winmemorycleaner
  ```

  ```cmd
  scoop update winmemorycleaner
  ```

  ```cmd
  winget upgrade IgorMundstein.WinMemoryCleaner
  ```

- If auto-update fails or you need a verified build, download the latest release from the **Download** section above or the Releases page and manually replace your existing `WinMemoryCleaner.exe`. Run the new file as administrator.
- Report the false positive: [check the digital signature](#how-to-verify-your-download) first, and then [submit the file to Microsoft](https://www.microsoft.com/en-us/wdsi/filesubmission) or to the vendor of your antivirus app. This helps all users, because the vendor corrects the detection.
- Do not add an exclusion to your antivirus app. It would also hide real malware that uses the same file or folder.

#### Verify & replace executable (safe replacement)

If you suspect the binary is corrupted, tampered, or the auto-update fails, follow these safe-replacement steps.

- Simple (non-technical):

  1. Download the latest release from the **Download** section above or the Releases page on GitHub.
  2. Right-click the downloaded file → **Properties** → **Digital Signatures** and verify the signer and timestamp.
  3. Rename your current `WinMemoryCleaner.exe` to `WinMemoryCleaner.exe.bak` (backup).
  4. Copy the new `WinMemoryCleaner.exe` into place (do not move it, because a moved file keeps its old permissions) and run it as administrator.
  5. If the new version works, delete the `.bak`. To roll back, restore the `.bak` file.

- Advanced (recommended best practices):

  1. Export current settings (registry): `reg export "HKLM\Software\WinMemoryCleaner" WinMemoryCleaner-reg-backup.reg`
  2. Download `WinMemoryCleaner.exe` and `checksums.txt` from the official GitHub Release.
  3. Verify the file's SHA-256 hash against the value in `checksums.txt`:

     ```powershell
     Get-FileHash .\WinMemoryCleaner.exe -Algorithm SHA256
     ```

  4. Verify the Authenticode signature:

     ```powershell
     Get-AuthenticodeSignature .\WinMemoryCleaner.exe
     ```

     Confirm `Status` is `Valid` and signer is expected.

  5. Stop running instances (and scheduled task if present) before replacing:

     ```powershell
     Stop-Process -Name WinMemoryCleaner -ErrorAction SilentlyContinue
     ```

  6. Backup and replace safely:

     ```powershell
     Move-Item .\WinMemoryCleaner.exe WinMemoryCleaner.exe.bak
     Copy-Item C:\path\to\downloaded\WinMemoryCleaner.exe .\
     Start-Process .\WinMemoryCleaner.exe -Verb RunAs
     ```

  7. Check Event Viewer (`eventvwr` → Windows Logs → Application) for errors. Roll back by restoring the `.bak` and re-enabling tasks if needed.

### 🔄 Reset to Factory Defaults

**⚠️ Use this to restore factory defaults** - If the app keeps crashing, won't open, or is stuck in a loop, this will terminate frozen windows, disable auto-update, and restore the application to its factory default state.

**What happens when you reset to factory defaults:**

- All your custom settings are reverted to the application's factory defaults (your language choice is preserved)
- Any frozen or stuck app windows will be closed
- Auto-update is turned off and must be re-enabled manually in the application settings
- The app returns to its original state

**Command to run (one-line)**

```cmd
{path}\WinMemoryCleaner.exe /Reset
```

**Step-by-step (guided)**

1. Click **Start**, type `cmd`.
2. Right-click **Command Prompt** → **Run as administrator**.
3. Type (or drag-and-drop) the full path to `WinMemoryCleaner.exe`, then type a space and add `/Reset`.

   Example:

   ```cmd
   "C:\Downloads\WinMemoryCleaner.exe" /Reset
   ```

   > **💡 TIP:** Drag and drop `WinMemoryCleaner.exe` into the Command Prompt — it inserts the full path. If the path contains spaces, enclose it in double quotes before adding ` /Reset`.

4. Press **Enter**.
5. The app will reset and close. Open it normally to use it again.

### 📋 View Application Logs

All optimization activities and essential operations are logged to the Windows Event Viewer for a transparent audit trail.

**Steps to view logs:**
1. Press **Win + R**, type **eventvwr**, and press Enter
2. Navigate to `Windows Logs > Application`
3. Look for events with the source name **Windows Memory Cleaner**

[![](./docs/assets/images/windows-event-log.png)](#-view-application-logs)

Since version 3.1.0, each event is one line of English JSON, and its ID shows the topic, so you can filter the log:

| Event ID | Topic |
| :---: | :--- |
| `100` | Crashes |
| `200` | Hotkey |
| `300` | Languages |
| `400` | Memory monitor, notifications, and tray icon |
| `500` | Optimizations, with the memory areas that were finished and those that failed |
| `600` | Recovery after sleep |
| `700` | Windows service |
| `800` | Settings |
| `900` | Startup, unknown arguments, startup task, and Start Menu shortcut |
| `1000` | Themes |
| `1100` | Updates |

**More details:** add `/Debug` to a command, or start the app with it. The additional technical details never go to the event log. To read them, use [DebugView](https://learn.microsoft.com/en-us/sysinternals/downloads/debugview) from Microsoft Sysinternals. In Console Mode, some of them appear in the console instead.

```cmd
{path}\WinMemoryCleaner.exe /Debug
```

## 🛠️ Complementary Tools

While **Windows Memory Cleaner** excels at efficiently managing and freeing up memory, the following tools can provide even deeper insights into your system's memory usage and help with advanced troubleshooting:

### 🔧 [Process Explorer](https://learn.microsoft.com/en-us/sysinternals/downloads/process-explorer)

An advanced task manager from Microsoft Sysinternals that goes beyond what's available in Windows Task Manager. It provides comprehensive information about processes, including their memory usage, handles, and DLLs. Useful for identifying specific applications or services that might be consuming excessive memory.

### 🔧 [RAMMap](https://learn.microsoft.com/en-us/sysinternals/downloads/rammap)

A powerful physical memory usage analysis utility from Microsoft Sysinternals. RAMMap provides detailed, real-time information about how Windows is allocating physical memory, including how much is in use by processes, drivers, the kernel, and various cached data. **It also contains some cleaning features that address certain memory areas similar to Windows Memory Cleaner.** It's an excellent tool to use alongside WinMemoryCleaner to understand precisely *where* memory is being used before and after an optimization.

## ❓ Frequently Asked Questions (FAQ)

### 💭 Is a memory cleaner still needed on modern Windows, and how is WMC different from 'snake oil'?

**The honest answer:** Most users on healthy Windows 10/11 systems do **not** need a memory cleaner running automatically in the background. Windows already reclaims Standby cache automatically in microseconds without disk I/O, and blindly flushing caches can hurt performance by causing extra page faults and disk reads.

Where WinMemoryCleaner differs from deceptive "RAM boosters" is transparency and control:

* **Open-Source Native Windows APIs:** Every operation maps directly to native Windows APIs (`EmptyWorkingSet`, `FlushFileBuffers`, `NtSetSystemInformation`, `SetSystemFileCacheSize`)—the same mechanisms exposed manually in Microsoft Sysinternals **RAMMap**.
* **Practical Band-Aid & Automation Tool:** Useful when dealing with memory-leaking applications (buying time before restarts, while acknowledging trimming does not lower Commit Charge), Standby List contention in heavy workloads, older or low-RAM hardware worldwide (4–16 GB), or repeatable cold-cache I/O benchmarks via CLI/Service mode.
* **Verifiable Provenance:** Official binaries are built strictly in public GitHub Actions, signed via SignPath Foundation, and accompanied by SHA-256 checksums.

### 💭 What are the project requirements?

- Logging to Windows Event Viewer
- Minimalistic user interface using Windows Presentation Foundation (WPF) and single-page application (SPA) architecture
- Model-View-ViewModel (MVVM) design pattern
- No third-party dependencies
- Portable (Single executable file)
- Right-to-left language support and bidirectional text
- Use of S.O.L.I.D. principles in object-oriented programming (limited due to the legacy .NET 4.0 framework)
- Use of Windows API methods for memory management
- Windows retro-compatibility (Windows Vista, Server 2008, and later)

### 💭 Where does the app save the settings?

They are saved in the Windows registry path `Computer\HKEY_LOCAL_MACHINE\Software\WinMemoryCleaner`

### 💭 Why has the app been flagged as Malware/Virus and blocked by Windows Defender, SmartScreen, or Antivirus?

One of the reasons for this **false alarm** is that the application adds entries to the registry and creates a scheduled task to run at startup. Windows doesn't suggest letting applications with administrator privileges run at startup. I understand that, but this is the required method for this functionality. I apologize, but the application cannot perform a deep memory clean without administrator privileges.

That's a common issue that persists with every new app version. I constantly submit the executable to Microsoft. Usually, it takes up to 72 hours for Microsoft to remove the detection.
It helps if more users [submit the app for malware analysis](https://www.microsoft.com/en-us/wdsi/filesubmission)

Please [check the digital signature](#how-to-verify-your-download) first, and do not add an exclusion while you wait. It would also hide real malware that uses the same file or folder.

## 🌐 Translation

If you're a native speaker of a language other than English, you can contribute by translating the [English.json](/src/Resources/Localization/English.json) file.

**Please note:** Translated texts should be provided in **lowercase**. The application will automatically handle capitalization as needed for the user interface. The memory area tooltips (keys ending in `Description`) are the exception: use normal sentence case and keep exactly two paragraphs separated by `\n\n`.

### 🔬 How to Test Your Translation

You can test any translation by creating a file alongside the executable:

1. Visit [https://ss64.com/locale.html](https://ss64.com/locale.html) to get the **locale description** for your language.
2. Save your translation as **{locale-description}.json** using **UTF-8** character encoding.
3. Launch the application. If successful, the new language and your changes will be visible.
4. Once tested, please either submit a pull request or submit the file via the **[Translation Request](https://github.com/IgorMundstein/WinMemoryCleaner/issues/new?template=translation_request.yml)** issue template.

### 👨‍💻 For Developers

If you are a software developer, you can integrate the new file directly into the project:

1. Add the new file to the `Resources\Localization` folder.
2. Change the file's **Build Action** property to `Embedded Resource`.
3. Rebuild and run the `WinMemoryCleaner` project (`.github\scripts\invoke-build-and-test.ps1` on Windows with MSBuild and `vstest.console.exe`; pass `-SkipRestore` only if `src\packages` is already populated).

When new versions require translation updates, we may use AI tools to provide a baseline. We always value and encourage contributions from native speakers to refine and perfect these translations.

| Language | Contributor(s) | Language | Contributor(s) |
|:---|:---|:---|:---|
| 🇦🇱&nbsp;Albanian | [Omer Rustemi](https://github.com/omerrustemicode) | 🇯🇵&nbsp;Japanese | [dai](https://github.com/dai) |
| 🇸🇦&nbsp;Arabic | [Abderraouf FELLAHI](https://github.com/flh-raouf), [Abdulmajeed Al-Rajhi](https://github.com/Abdulmajeed-Alrajhi) | 🇰🇷&nbsp;Korean | [VenusGirl](https://github.com/VenusGirl) |
| 🇧🇬&nbsp;Bulgarian | [Konstantin](https://github.com/rollrkostr) | 🇲🇰&nbsp;Macedonian | [Dimitrij Gjorgji](https://github.com/Cathadox) |
| 🇨🇳&nbsp;Chinese&nbsp;(Simplified) | [KaiHuaDou](https://github.com/KaiHuaDou), [Kun Zhao](https://github.com/kzhdev), [Rayden](https://github.com/raydenake22) | 🇳🇴&nbsp;Norwegian | [Dan](https://github.com/danorse) |
| 🇨🇳&nbsp;Chinese&nbsp;(Traditional) | [Rayden](https://github.com/raydenake22), [rtyrtyrtyqw](https://github.com/rtyrtyrtyqw) | 🇮🇷&nbsp;Persian | [Kavian](https://github.com/KavianK) |
| 🇳🇱&nbsp;Dutch | [Jesse](https://github.com/dragonhuntermc), [hax4dazy](https://github.com/hax4dazy) | 🇵🇱&nbsp;Polish | [Patryk](https://github.com/Fresta56) |
| 🇫🇷&nbsp;French | [William VINCENT](https://github.com/wixaw) | 🇵🇹&nbsp;Portuguese&nbsp;(Portugal) | AI |
| 🇩🇪&nbsp;German | [Calvin](https://github.com/Slluxx), [Niklas Englmeier](https://github.com/iamniklas), [Steve](https://github.com/uDEV2019) | 🇷🇺&nbsp;Russian | [Ruslan](https://github.com/ruslooob) |
| 🇬🇷&nbsp;Greek | [Theodoros Katsageorgis](https://github.com/tkatsageorgis) | 🇷🇸&nbsp;Serbian&nbsp;(Cyrillic&nbsp;&amp;&nbsp;Latin) | [Dragoš Milošević](https://github.com/DragorMilos), [Radoš Milićev](https://github.com/rammba) |
| 🇮🇱&nbsp;Hebrew | [Eliezer Bloy](https://github.com/eliezerbloy) | 🇸🇮&nbsp;Slovenian | [Jadran Rudec](https://github.com/JadranR), [Andrew Poženel](https://github.com/anderlli0053) |
| 🇮🇳&nbsp;Hindi | [Parth](https://github.com/ParthProLegend) | 🇪🇸&nbsp;Spanish | [Ajneb Al Revés](https://github.com/AjnebAlReves), [Fran](https://github.com/FrannDzs) |
| 🇭🇺&nbsp;Hungarian | [gycsisz](https://github.com/gycsisz) | 🇮🇳&nbsp;Tamil | [Deepak Kumar Vasudevan](https://github.com/lavanyadeepak) |
| 🇮🇩&nbsp;Indonesian | Mochammad Misbahus Surur, [Minids](https://github.com/tdnphantom) | 🇹🇭&nbsp;Thai | [nongice](https://github.com/yotsakxnn) |
| 🇮🇪&nbsp;Irish | [Happygolucky254](https://github.com/Happygolucky254) | 🇹🇷&nbsp;Turkish | [Rıza Emet](https://github.com/rizaemet), Viollje |
| 🇮🇹&nbsp;Italian | [Michele](https://github.com/wintrymichi) | 🇺🇦&nbsp;Ukrainian | [Riebi](https://github.com/RieBi), [Oleksandr](https://github.com/Mariachi1231) |

## 🤖 AI-Assisted Development

Since version 3.1.0, WinMemoryCleaner has adopted versioned AI governance ([AGENTS.md](/AGENTS.md) and [.agents/skills/](/.agents/skills/)) to standardize maintenance, issue triage, and community contributions.

AI coding tools are now part of modern software engineering, and it is rarely practical to tell whether a contribution was written manually or with AI assistance. Rather than ignoring this reality, WMC defines explicit, tool-agnostic guardrails directly in the repository so both humans and AI agents follow the same engineering standards.

- **Contributor Agent Support:** Contributors are welcome to use AI coding assistants (GitHub Copilot, Claude Code, Codex, Cursor, Gemini CLI, or local models) as long as changes comply with repository rules, zero-dependency constraints, and automated NUnit test coverage (`.github\scripts\invoke-build-and-test.ps1`).
- **Human Ownership:** All architectural decisions, Win32/NTAPI changes, security reviews, and merges remain strictly human-verified by the maintainer.
- **Standardized Guardrails:** Repository instructions enforce official Microsoft documentation standards, compiler analyzer rules (`.editorconfig`), GPL-3.0-only licensing, and strict Git boundaries.
- **Verifiable Releases:** Official executables are never built manually from local AI sessions—every release is compiled from public source code, tested, scanned, and digitally signed via SignPath as detailed in [Trust & Integrity](#-trust--integrity).

## ❤️ Contribute to the Project

In the past, I faced challenges with the proper hardware and software needed to fully enjoy technology and gaming. It was a constant battle to squeeze every last drop of performance out of a limited machine.

Although I may not rely on this tool as much as I once did, I continue to maintain it in my free time for a simple reason: to assist others who still encounter similar challenges. This project is a contribution to the field of technology and a tribute to the wonderful open-source community that supports us all.

If you find this app helpful, please consider tipping. Your contribution helps keep the project alive, optimized, and free for everyone.

| 💰 Support |
| :--- |
| [Sponsor on GitHub](https://github.com/sponsors/IgorMundstein) |
| [Buy me a coffee](https://ko-fi.com/igormundstein) |
