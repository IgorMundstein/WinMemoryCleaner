// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace WinMemoryCleaner
{
    public static class Helper
    {
        /// <summary>The exact version of this build if it is a pre-release, such as 3.1.0-beta.1, or null if it is stable.</summary>
        internal static string PreReleaseVersion = GetPreReleaseVersion(GetInformationalVersion(Assembly.GetExecutingAssembly()));

        /// <summary>Creates a file that only Administrators and SYSTEM can open. Nobody can delete or rename it until the returned stream is closed.</summary>
        internal static FileStream CreateProtectedFile(string path, string text, Encoding encoding)
        {
            var bytes = encoding.GetPreamble().Concat(encoding.GetBytes(text)).ToArray();
            var security = new FileSecurity();

            // Owner: Administrators. Full access for Administrators and SYSTEM, and nothing inherited from the folder
            security.SetSecurityDescriptorSddlForm("O:BAD:P(A;;FA;;;BA)(A;;FA;;;SY)");

            using (var writer = new FileStream(path, FileMode.CreateNew, FileSystemRights.Write, FileShare.Read, 4096, FileOptions.None, security))
            {
                writer.Write(bytes, 0, bytes.Length);
                writer.Flush();

                // Opened before the writer closes, so that the file is never unlocked. Programs such as schtasks cannot read a file that is open for writing
                return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            }
        }

        /// <summary>Deletes a file at the specified path if it exists.</summary>
        /// <returns>True if the file was successfully deleted; false if deletion failed or did not exist.</returns>
        public static bool DeleteFile(string path, bool throwOnException = false)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                    return true;
                }
            }
            catch (Exception e)
            {
                Logger.Debug(e, "Failed to delete file: " + path);

                if (throwOnException)
                {
                    throw;
                }
            }

            return false;
        }

        /// <summary>Converts the specified JSON string to an object of type T</summary>
        public static T Deserialize<T>(string obj)
        {
            return new JavaScriptSerializer().Deserialize<T>(obj);
        }

        /// <summary>Formats a minified JSON string into a pretty-printed format with proper indentation and line breaks.</summary>
        /// <returns>A formatted JSON string with indentation and line breaks.</returns>
        public static string FormatJson(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(json.Length * 2);
            var indent = "  ";
            var level = 0;
            var inString = false;
            var escapeNext = false;

            for (var i = 0; i < json.Length; i++)
            {
                var c = json[i];

                if (escapeNext)
                {
                    sb.Append(c);
                    escapeNext = false;
                    continue;
                }

                if (c == '\\')
                {
                    sb.Append(c);
                    escapeNext = true;
                    continue;
                }

                if (c == '"')
                {
                    sb.Append(c);
                    inString = !inString;
                    continue;
                }

                if (inString)
                {
                    sb.Append(c);
                    continue;
                }

                switch (c)
                {
                    case '{':
                    case '[':
                        sb.Append(c);
                        sb.Append(Environment.NewLine);
                        level++;

                        for (var j = 0; j < level; j++)
                        {
                            sb.Append(indent);
                        }

                        break;

                    case '}':
                    case ']':
                        sb.Append(Environment.NewLine);
                        level--;

                        for (var j = 0; j < level; j++)
                        {
                            sb.Append(indent);
                        }

                        sb.Append(c);
                        break;

                    case ',':
                        sb.Append(c);
                        sb.Append(Environment.NewLine);

                        for (var j = 0; j < level; j++)
                        {
                            sb.Append(indent);
                        }

                        break;

                    case ':':
                        sb.Append(c);
                        sb.Append(' ');
                        break;

                    case ' ':
                    case '\t':
                    case '\r':
                    case '\n':
                        // Skip whitespace outside strings
                        break;

                    default:
                        sb.Append(c);
                        break;
                }
            }

            return sb.ToString();
        }

        public static string GetExecutablePath()
        {
            try
            {
                var path = Process.GetCurrentProcess().MainModule.FileName;

                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    return path;
                }
            }
            catch
            {
            }

            try
            {
                var entry = Assembly.GetEntryAssembly();

                if (entry != null && !string.IsNullOrEmpty(entry.Location))
                {
                    return entry.Location;
                }
            }
            catch
            {
            }

            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, AppDomain.CurrentDomain.FriendlyName);
        }

        /// <summary>Returns the exact pre-release version of this build, or the first three parts of the given version if this build is stable.</summary>
        internal static string GetDisplayVersion(Version version)
        {
            return PreReleaseVersion ?? string.Format(CultureInfo.InvariantCulture, Constants.App.VersionFormat, version.Major, version.Minor, version.Build);
        }

        /// <summary>Returns the version tag that the beta workflow adds to an assembly, or null if it has none. Stable builds have none.</summary>
        internal static string GetInformationalVersion(Assembly assembly)
        {
            if (assembly == null)
            {
                return null;
            }

            try
            {
                var attributes = assembly.GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false);

                if (attributes != null && attributes.Length > 0)
                {
                    var attribute = attributes[0] as AssemblyInformationalVersionAttribute;

                    if (attribute != null)
                    {
                        return attribute.InformationalVersion;
                    }
                }
            }
            catch (Exception e)
            {
                Logger.Debug(e);
            }

            return null;
        }

        /// <summary>Returns the pre-release version in a version tag, without the build metadata after the plus sign, or null if the tag is not a pre-release.</summary>
        internal static string GetPreReleaseVersion(string informationalVersion)
        {
            var match = Regex.Match(informationalVersion ?? string.Empty, @"\A\s*([0-9]+\.[0-9]+\.[0-9]+-[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*)(?:\+.*)?\s*\z");

            return match.Success ? match.Groups[1].Value : null;
        }

        public static Version GetVersion()
        {
            try
            {
                return (Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly()).GetName().Version ?? new Version(0, 0, 0, 0);
            }
            catch
            {
                return new Version(0, 0, 0, 0);
            }
        }

        private static bool IsTrustedAccount(IdentityReference account)
        {
            var sid = account as SecurityIdentifier;

            return sid != null && (sid.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid) || sid.IsWellKnown(WellKnownSidType.LocalSystemSid) || sid.Value == Constants.Win.Account.TrustedInstaller);
        }

        /// <summary>Checks if anyone except Administrators, SYSTEM, and TrustedInstaller can change a file or its folder. Such a file must not run with administrator rights.</summary>
        /// <returns>Also true if the permissions cannot be read.</returns>
        public static bool IsUserWritable(string path)
        {
            try
            {
                return IsUserWritable(File.GetAccessControl(path)) || IsUserWritable(Directory.GetAccessControl(Path.GetDirectoryName(path)));
            }
            catch (Exception e)
            {
                Logger.Debug(e, "Failed to read permissions: " + path);

                return true;
            }
        }

        internal static bool IsUserWritable(FileSystemSecurity security)
        {
            const FileSystemRights writeRights = FileSystemRights.ChangePermissions | FileSystemRights.Delete | FileSystemRights.DeleteSubdirectoriesAndFiles | FileSystemRights.TakeOwnership | FileSystemRights.Write;

            // An owner can always change the permissions
            if (!IsTrustedAccount(security.GetOwner(typeof(SecurityIdentifier))))
            {
                return true;
            }

            // Inherit-only entries, such as CREATOR OWNER in Program Files, give no rights to the folder itself
            return security.GetAccessRules(true, true, typeof(SecurityIdentifier))
                .Cast<FileSystemAccessRule>()
                .Any(rule => rule.AccessControlType == AccessControlType.Allow
                    && (rule.FileSystemRights & writeRights) != 0
                    && (rule.PropagationFlags & PropagationFlags.InheritOnly) == 0
                    && !IsTrustedAccount(rule.IdentityReference));
        }

        public static string NameOf<T>(Expression<Func<T>> expression)
        {
            if (expression == null)
            {
                throw new ArgumentNullException("expression");
            }

            var memberExpression = expression.Body as MemberExpression;

            if (memberExpression == null)
            {
                throw new ArgumentException("Expression must be a simple member access (e.g., () => myObject.MyProperty).");
            }

            return memberExpression.Member.Name;
        }

        public static T ReadEmbeddedResource<T>(string name)
        {
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using (var reader = new StreamReader(stream))
            {
                return Deserialize<T>(reader.ReadToEnd());
            }
        }

        /// <summary>Converts the specified object to a JSON string</summary>
        public static string Serialize(IJsonSerializable obj, bool minified = false)
        {
            if (obj == null)
            {
                throw new ArgumentNullException("obj");
            }

            var json = new JavaScriptSerializer().Serialize(obj.ToJson());

            return minified ? json : FormatJson(json);
        }

        /// <summary>Creates or deletes the Start Menu shortcut based on the specified flag.</summary>
        public static void StartMenuShortcut(bool create)
        {
            // Windows or a cleanup program can delete a temporary copy at any time
            if (create && UpdateInstaller.IsTemporaryCopy(App.Path))
            {
                return;
            }

            try
            {
                var shortcutPath = Path.Combine(ShellInterop.ShortcutFolder, Constants.App.Shortcut);

                if (create)
                {
                    var link = (ShellInterop.IShellLink)new ShellInterop.ShellLink();

                    try
                    {
                        link.SetDescription(Constants.App.Title);
                        link.SetPath(App.Path);
                        link.SetWorkingDirectory(Path.GetDirectoryName(App.Path));

                        var file = (IPersistFile)link;

                        file.Save(shortcutPath, false);
                    }
                    finally
                    {
                        if (Marshal.IsComObject(link))
                        {
                            Marshal.FinalReleaseComObject(link);
                        }
                    }
                }
                else
                {
                    DeleteFile(shortcutPath, throwOnException: true);
                }
            }
            catch (Exception e)
            {
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Startup, create ? "Start Menu shortcut not created" : "Start Menu shortcut not deleted", new LogData { Stage = "Shortcut" }, e);
            }
        }

        public static string ToHexCode(byte red, byte green, byte blue, byte? alpha = null)
        {
            if (alpha != null)
            {
                return string.Format(Localizer.Culture, "#{0:X2}{1:X2}{2:X2}{3:X2}", alpha, red, green, blue);
            }

            return string.Format(Localizer.Culture, "#{0:X2}{1:X2}{2:X2}", red, green, blue);
        }
    }
}
