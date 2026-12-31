// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using NUnit.Framework;
using System;
using System.Linq;

namespace WinMemoryCleaner.Test
{
    [TestFixture]
    public class AppTests
    {
        [Test]
        public void Assembly_NativeImports_UseSystem32Only()
        {
            // The runtime finds the attribute by its full name, so a type in another namespace would have no effect
            var searchPaths = typeof(App).Assembly.GetCustomAttributesData()
                .Where(attribute => attribute.Constructor.DeclaringType.FullName == "System.Runtime.InteropServices.DefaultDllImportSearchPathsAttribute")
                .Select(attribute => attribute.ConstructorArguments.Single().Value);

            CollectionAssert.AreEqual(new[] { 0x800 }, searchPaths);
        }

        [Test]
        public void StaticConstructor_Always_LimitsDllSearchToSystem32()
        {
            typeof(App).TypeInitializer.Invoke(null, null);

            CollectionAssert.Contains(HostFakes.GetCalls("NativeMethods.SetDefaultDllDirectories"), new object[] { 0x800 });
        }

        [Test]
        public void StaticConstructor_WindowsLacksFunction_DoesNotThrow()
        {
            try
            {
                NativeMethods.SetDefaultDllDirectoriesError = new EntryPointNotFoundException();

                Assert.DoesNotThrow(() => typeof(App).TypeInitializer.Invoke(null, null));
            }
            finally
            {
                NativeMethods.SetDefaultDllDirectoriesError = null;
            }
        }
    }
}
