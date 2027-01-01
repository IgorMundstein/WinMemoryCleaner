// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace WinMemoryCleaner.Test
{
    /// <summary>Checks that the Test build uses the fakes in Test/Fakes, and not the types and native calls that reach the PC.</summary>
    [TestFixture]
    public class HostIsolationTests
    {
        // Text, because typeof would add the very references that this check looks for
        private static readonly string[] _hostReferences =
        {
            "Microsoft.Win32.Registry",
            "Microsoft.Win32.RegistryKey",
            "Microsoft.Win32.SystemEvents",
            "System.Configuration.Install.ManagedInstallerClass",
            "System.Diagnostics.EventLog",
            "System.Diagnostics.EventLogTraceListener",
            "System.Diagnostics.Process.Start",
            "System.Net.WebClient",
            "System.Security.Cryptography.X509Certificates.X509Certificate",
            "System.Security.Cryptography.X509Certificates.X509Certificate2",
            "System.Security.Cryptography.X509Certificates.X509Chain",
            "System.ServiceProcess.ServiceController",
            "System.Windows.Forms.NotifyIcon"
        };

        [Test]
        public void TestBuild_HasNoHostReferences()
        {
            CollectionAssert.IsEmpty(FindHostReferences());
        }

        /// <summary>Finds every DllImport in this assembly, and every type or member from the list above that the compiled code refers to. TestCleanup calls it before any test runs.</summary>
        internal static string[] FindHostReferences()
        {
            const BindingFlags allMethods = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;

            var module = typeof(HostIsolationTests).Module;

            var nativeImports = module.GetTypes()
                .SelectMany(type => type.GetMethods(allMethods))
                .Where(method => method.Attributes.HasFlag(MethodAttributes.PinvokeImpl))
                .Select(method => method.DeclaringType + "." + method.Name);

            // First tokens of the TypeRef and MemberRef tables (ECMA-335, II.22)
            var types = Resolve(module.ResolveType, 0x01000001).Cast<Type>().Select(type => type.FullName);
            var members = Resolve(module.ResolveMember, 0x0A000001).Select(member => member.DeclaringType + "." + member.Name);

            return types.Concat(members).Intersect(_hostReferences).Concat(nativeImports).ToArray();
        }

        private static IEnumerable<MemberInfo> Resolve(Func<int, MemberInfo> resolve, int token)
        {
            while (true)
            {
                MemberInfo member;

                try
                {
                    member = resolve(token++);
                }
                catch (ArgumentOutOfRangeException)
                {
                    // End of the table
                    yield break;
                }
                catch (ArgumentException)
                {
                    // Some members of generic types cannot be resolved without context. No type in the list is generic
                    continue;
                }

                yield return member;
            }
        }
    }
}
