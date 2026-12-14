// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading;

namespace WinMemoryCleaner.Test
{
    /// <summary>Smoke test: Attempts to invoke public members of core types to catch catastrophic failures. Not a substitute for real unit tests. Marked [Explicit] to avoid slowing down normal test runs.</summary>
    [TestFixture]
    public class ReflectionCoverageTests
    {
        private const int MethodTimeoutMs = 500;

        [Test, Explicit("Runs expensive reflection coverage. Only run manually.")]
        public void ExecutePublicMembers_SafelyInvokesManyMembers()
        {
            Type[] allTypes;
            var assembly = typeof(Constants).Assembly;

            try
            {
                allTypes = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                allTypes = ex.Types.Where(t => t != null).ToArray();
            }

            var types = allTypes.Where(t => t.IsClass &&
                                            t.Namespace != null &&
                                            t.Namespace.StartsWith("WinMemoryCleaner", StringComparison.Ordinal) &&
                                            !t.Namespace.StartsWith("WinMemoryCleaner.Test", StringComparison.Ordinal) &&
                                            !t.FullName.Equals("WinMemoryCleaner.App", StringComparison.Ordinal))
                                .OrderBy(t => t.FullName, StringComparer.Ordinal)
                                .ToArray();

            var failures = new List<string>();

            foreach (var type in types)
            {
                try
                {
                    Logger.Debug("ReflectionCoverageTests: Testing type: " + type.FullName);

                    InvokeStaticMembers(type, failures);

                    object instance = null;
                    var ctor = type.GetConstructor(Type.EmptyTypes);

                    if (ctor != null)
                    {
                        try { instance = Activator.CreateInstance(type); } catch { }
                    }

                    if (instance != null)
                    {
                        InvokeInstanceMembers(type, instance, failures);
                    }
                }
                catch (Exception ex)
                {
                    failures.Add(string.Format(CultureInfo.InvariantCulture, "{0}: {1} - {2}", type.FullName, ex.GetType().Name, ex.Message));
                }
            }

            if (failures.Count > 0)
            {
                Assert.Fail("Reflection smoke test failures:\n" + string.Join("\n", failures));
            }
        }

        private static void InvokeInstanceMembers(Type type, object instance, List<string> failures)
        {
            var instanceProperties = type
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead)
                .OrderBy(p => p.Name, StringComparer.Ordinal)
                .ToArray();

            foreach (var prop in instanceProperties)
            {
                try
                {
                    if (ReflectionCoverageSkipLists.ShouldSkipProperty(type, prop))
                    {
                        continue;
                    }

                    var getter = prop.GetGetMethod();

                    if (getter != null && getter.GetParameters().Length == 0)
                    {
                        RunWithTimeout(() => getter.Invoke(instance, null));
                    }
                }
                catch (Exception ex)
                {
                    failures.Add(string.Format(CultureInfo.InvariantCulture, "{0}.{1}: {2} - {3}", type.FullName, prop.Name, ex.GetType().Name, ex.Message));
                }
            }

            var instanceMethods = type
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => !m.IsSpecialName && !m.IsConstructor)
                .OrderBy(m => m.Name, StringComparer.Ordinal)
                .ToArray();

            foreach (var method in instanceMethods)
            {
                try
                {
                    if (method.Name.Equals("Run", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (ReflectionCoverageSkipLists.ShouldSkip(type, method))
                    {
                        continue;
                    }

                    var parameters = CreateDefaultParameters(method.GetParameters());

                    RunWithTimeout(() => method.Invoke(instance, parameters));
                }
                catch { }
            }
        }

        private static void InvokeStaticMembers(Type type, List<string> failures)
        {
            var staticProperties = type
                .GetProperties(BindingFlags.Public | BindingFlags.Static)
                .OrderBy(p => p.Name, StringComparer.Ordinal)
                .ToArray();

            foreach (var prop in staticProperties)
            {
                try
                {
                    if (ReflectionCoverageSkipLists.ShouldSkipProperty(type, prop))
                    {
                        continue;
                    }

                    var getter = prop.GetGetMethod();

                    if (getter != null && getter.GetParameters().Length == 0)
                    {
                        RunWithTimeout(() => getter.Invoke(null, null));
                    }
                }
                catch (Exception ex)
                {
                    failures.Add(string.Format(CultureInfo.InvariantCulture, "{0}.{1}: {2} - {3}", type.FullName, prop.Name, ex.GetType().Name, ex.Message));
                }
            }

            var staticMethods = type
                .GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(m => !m.IsSpecialName)
                .OrderBy(m => m.Name, StringComparer.Ordinal)
                .ToArray();

            foreach (var method in staticMethods)
            {
                try
                {
                    if (ReflectionCoverageSkipLists.ShouldSkip(type, method))
                    {
                        continue;
                    }

                    var parameters = CreateDefaultParameters(method.GetParameters());

                    RunWithTimeout(() => method.Invoke(null, parameters));
                }
                catch { }
            }
        }

        private static object[] CreateDefaultParameters(ParameterInfo[] parameters)
        {
            if (parameters == null || parameters.Length == 0)
            {
                return null;
            }

            var args = new object[parameters.Length];

            for (int i = 0; i < parameters.Length; i++)
            {
                args[i] = GetDefaultValue(parameters[i].ParameterType);
            }

            return args;
        }

        private static object GetDefaultValue(Type type)
        {
            try
            {
                if (type == typeof(string))
                {
                    return string.Empty;
                }

                if (type.IsByRef)
                {
                    type = type.GetElementType();
                }

                if (type.IsEnum)
                {
                    return Enum.GetValues(type).GetValue(0);
                }

                if (type.IsValueType)
                {
                    return Activator.CreateInstance(type);
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        private static void RunWithTimeout(Action action)
        {
            Exception captured = null;

            var thread = new Thread(() =>
            {
                try { action(); }
                catch (Exception ex) { captured = ex; }
            });

            thread.Start();

            if (!thread.Join(MethodTimeoutMs))
            {
                thread.Abort();
                throw new TimeoutException("Method timed out.");
            }

            if (captured != null)
            {
                throw captured;
            }
        }
    }

    public static class ReflectionCoverageSkipLists
    {
        public static readonly string[] SkipMethodNames = new[]
        {
            "ConvertBack", "Register", "Resolve", "DefaultValue", "GetHex", "ToColor",
            "Deserialize", "Serialize", "Install", "Uninstall", "OverflowButton", "Text", "AccessibilityObject"
        };

        public static readonly string[] SkipPropertyNames = new[]
        {
            "AccessibilityObject", "OverflowButton", "Text"
        };

        public static readonly string[] SkipTypeNames = new[]
        {
            "WinMemoryCleaner.BrushToHexConverter",
            "WinMemoryCleaner.NullToVisibilityConverter",
            "WinMemoryCleaner.PercentageToWidthConverter",
            "WinMemoryCleaner.StringFormatConverter",
            "WinMemoryCleaner.SumNumericConverter",
            "WinMemoryCleaner.DependencyInjection+Container",
            "WinMemoryCleaner.ExtensionMethods",
            "WinMemoryCleaner.Helper",
            "WinMemoryCleaner.WinServiceInstaller",
            "WinMemoryCleaner.TrayIconContextMenuControl"
        };

        public static bool ShouldSkip(Type type, MethodInfo method)
        {
            if (type == null)
            {
                throw new ArgumentNullException("type");
            }

            if (method == null)
            {
                throw new ArgumentNullException("method");
            }

            if (SkipTypeNames.Contains(type.FullName))
            {
                return true;
            }

            if (SkipMethodNames.Contains(method.Name))
            {
                return true;
            }

            if (method.ContainsGenericParameters)
            {
                return true;
            }

            return false;
        }

        public static bool ShouldSkipProperty(Type type, PropertyInfo property)
        {
            if (type == null)
            {
                throw new ArgumentNullException("type");
            }

            if (property == null)
            {
                throw new ArgumentNullException("property");
            }

            if (SkipTypeNames.Contains(type.FullName))
            {
                return true;
            }

            if (SkipPropertyNames.Contains(property.Name))
            {
                return true;
            }

            return false;
        }
    }
}
