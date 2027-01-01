// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Net;

namespace WinMemoryCleaner
{
    public static class Constants
    {
        public static class App
        {
            public const int AutoOptimizationMemoryUsageInterval = 5; // Minute
            public const int AutoUpdateInterval = 24; // Hour
            public const int AutoUpdateRetryInterval = 1; // Hour
            public const string EmbeddedResourcePath = "WinMemoryCleaner.Resources.";
            public const string EmbeddedResourcePathExtension = ".json";
            public const string Id = "C7F29A45-8B3E-4D2F-9A1C-5E7B2D4F8C6A";
            public const string KeyFile = "WinMemoryCleaner.snk";
            public const string License = "GPL-3.0";
            public const string LocalizationResourcePath = EmbeddedResourcePath + "Localization.";
            public const int MaxWindowErrors = 3; // Per minute
            public const string Name = "WinMemoryCleaner";
            public const int ProcessTimeout = 30; // Second
            public const string Shortcut = "Windows Memory Cleaner.lnk";
            public const string Signer = "SignPath Foundation";
            public const string ThemesResourcePath = EmbeddedResourcePath + "Themes.";
            public const string Title = "Windows Memory Cleaner";
            public const string VersionFormat = "{0}.{1}.{2}";

            public static class Author
            {
                public const string Name = "Igor Mundstein";
            }

            public static class CommandLineArgument
            {
                public const string Debug = "Debug";
                public const string Install = "Install";
                public const string Reset = "Reset";
                public const string Service = "Service";
                public const string Uninstall = "Uninstall";
            }

            /// <summary>One ID per operation. In the log, the name of the constant is the name of the operation.</summary>
            public static class EventId
            {
                public const int Crash = 100;
                public const int Hotkey = 200;
                public const int Localization = 300;
                public const int Monitor = 400;
                public const int Optimize = 500;
                public const int Resume = 600;
                public const int Service = 700;
                public const int Settings = 800;
                public const int Startup = 900;
                public const int Theme = 1000;
                public const int Update = 1100;
            }

            public static class ExitCode
            {
                public const int Failure = 1;
                public const int Success = 0;
            }

            public static class Log
            {
                public const int MaxEventLength = 30000; // Characters. Windows allows 31,839
                public const int MaxFailures = 64;
                public const int MaxListItems = 20;
                public const int MaxTextLength = 4000; // Characters
                public const int RepeatInterval = 1; // Hour
            }

            public static class Mode
            {
                public const string App = "App";
                public const string CommandLine = "CommandLine";
                public const string Service = "Service";
            }

            public static class Registry
            {
                public static class Key
                {
                    public const string ProcessExclusionList = @"SOFTWARE\WinMemoryCleaner\ProcessExclusionList";
                    public const string Settings = @"SOFTWARE\WinMemoryCleaner";
                }
            }

            public static class Repository
            {
                private const string GitHub = "https://github.com/IgorMundstein/WinMemoryCleaner";
                private const string GitHubApi = "https://api.github.com/repos/IgorMundstein/WinMemoryCleaner";
                private const string GitHubRaw = "https://raw.githubusercontent.com/IgorMundstein/WinMemoryCleaner/main";

                public static readonly Uri AboutUri = new Uri(GitHub + "?tab=readme-ov-file#windows-memory-cleaner");
                public static readonly Uri AssemblyInfoUri = new Uri(GitHubRaw + "/src/Properties/AssemblyInfo.cs");
                public static readonly Uri DownloadUri = new Uri(GitHub + "?tab=readme-ov-file#-download");
                public const string ReleaseExeFormat = GitHub + "/releases/download/{0}/WinMemoryCleaner.exe";
                public static readonly Uri ReleasesUri = new Uri(GitHubApi + "/releases?per_page=10");
                public static readonly Uri Uri = new Uri(GitHub);
            }
            public static class Support
            {
                public static readonly Uri GitHubSponsorUri = new Uri("https://github.com/sponsors/IgorMundstein");
                public static readonly Uri KofiUri = new Uri("https://ko-fi.com/igormundstein");
            }
        }

        public static class Win
        {
            public static class Account
            {
                public const string TrustedInstaller = "S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464"; // SECURITY_SERVICE_ID_BASE_RID, SECURITY_TRUSTED_INSTALLER_RID1 to RID5 (winnt.h)
            }

            public static class Console
            {
                public const int AttachParentProcess = -1; // ATTACH_PARENT_PROCESS
                public const int StdOutputHandle = -11; // STD_OUTPUT_HANDLE
            }

            public static class DesktopWindowManager
            {
                public static class Attribute
                {
                    public const int BorderColor = 34;
                    public const int WindowCornerPreference = 33;
                }

                public static class Value
                {
                    public const int WindowCornerPreferenceRound = 2;
                }
            }

            public static class EventLog
            {
                public const string Application = "Application";
            }

            public static class File
            {
                public const int FlagsNoBuffering = 536870912; // 0x20000000 - FILE_FLAG_NO_BUFFERING
                public const int GenericWrite = 1073741824; // 0x40000000 - GENERIC_WRITE (winnt.h)
            }

            public static class Keyboard
            {
                public const int ModNoRepeat = 16384; // 0x4000 - MOD_NOREPEAT (winuser.h)
                public const int WmHotkey = 786; // 0x312
            }

            public static class Library
            {
                public const int SearchSystem32 = 2048; // 0x00000800 - LOAD_LIBRARY_SEARCH_SYSTEM32 (libloaderapi.h)
            }

            public static class Locale
            {
                public static class Name
                {
                    public const string BrazilianPortuguese = "pt-BR";
                    public const string English = "en";
                    public const string EuropeanPortuguese = "pt-PT";
                    public const string Serbian = "sr";
                    public const string SerbianCyrillic = "sr-Cyrl";
                    public const string SerbianLatin = "sr-Latn";
                    public const string SimplifiedChinese = "zh-Hans";
                    public const string TraditionalChinese = "zh-Hant";
                }
            }

            public static class Privilege
            {
                public const string SeDebugName = "SeDebugPrivilege"; // Required to debug and adjust the memory of a process owned by another account. User Right: Debug programs.
                public const string SeIncreaseQuotaName = "SeIncreaseQuotaPrivilege"; // Required to increase the quota assigned to a process. User Right: Adjust memory quotas for a process.
                public const string SeProfSingleProcessName = "SeProfileSingleProcessPrivilege"; // Required to gather profiling information for a single process. User Right: Profile single process.
            }

            public static class PrivilegeAttribute
            {
                public const int Enabled = 2;
            }

            public static class Process
            {
                public const string LocalSecurityAuthority = "lsass";
                public const int QueryLimitedInformation = 4096; // 0x1000 - PROCESS_QUERY_LIMITED_INFORMATION (winnt.h)
                public const int SetQuota = 256; // 0x0100 - PROCESS_SET_QUOTA (winnt.h)
            }

            public static class Protocol
            {
                public const SecurityProtocolType Tls12 = (SecurityProtocolType)3072; // 0xC00 - TLS 1.2
            }

            public static class ShowWindow
            {
                public const int Restore = 9; // SW_RESTORE
            }

            public static class SystemErrorCode
            {
                public const int ErrorAccessDenied = 5; // (ERROR_ACCESS_DENIED) Access is denied
                public const int ErrorInvalidParameter = 87; // (ERROR_INVALID_PARAMETER, winerror.h) The parameter is incorrect
                public const int ErrorSuccess = 0; // (ERROR_SUCCESS) The operation completed successfully
            }

            public static class SystemInformationClass
            {
                public const int SystemCombinePhysicalMemoryInformation = 130; // 0x82
                public const int SystemFileCacheInformation = 21; // 0x15
                public const int SystemMemoryListInformation = 80; // 0x50
                public const int SystemRegistryReconciliationInformation = 155; // 0x9B
            }

            public static class SystemMemoryListCommand
            {
                public const int MemoryEmptyWorkingSets = 2;
                public const int MemoryFlushModifiedList = 3;
                public const int MemoryPurgeLowPriorityStandbyList = 5;
                public const int MemoryPurgeStandbyList = 4;
            }

            public static class Trust
            {
                public static readonly Guid ActionGenericVerifyV2 = new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE"); // WINTRUST_ACTION_GENERIC_VERIFY_V2 (SoftPub.h)
                public const int ChoiceFile = 1; // WTD_CHOICE_FILE (WinTrust.h)
                public const int RevokeWholeChain = 1; // WTD_REVOKE_WHOLECHAIN (WinTrust.h)
                public const int StateActionClose = 2; // WTD_STATEACTION_CLOSE (WinTrust.h)
                public const int StateActionVerify = 1; // WTD_STATEACTION_VERIFY (WinTrust.h)
                public const int UINone = 2; // WTD_UI_NONE (WinTrust.h)
            }
        }
    }
}

