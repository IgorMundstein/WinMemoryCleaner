// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Reflection;
using System.Resources;
using System.Runtime.InteropServices;
using System.Windows;
using WinMemoryCleaner;

[assembly: AssemblyCompany(Constants.App.Author.Name)]
[assembly: AssemblyCopyright(Constants.App.License)]
[assembly: AssemblyDescription(Constants.App.Title)]
[assembly: AssemblyKeyFile(Constants.App.KeyFile)]
[assembly: AssemblyProduct(Constants.App.Name)]
[assembly: AssemblyTitle(Constants.App.Title)]
[assembly: AssemblyVersion("3.0.9.0")]
[assembly: ComVisible(false)]
[assembly: CLSCompliant(true)]
[assembly: Guid(Constants.App.Id)]
[assembly: NeutralResourcesLanguage(Constants.Win.Locale.Name.English)]
[assembly: ThemeInfo(ResourceDictionaryLocation.None, ResourceDictionaryLocation.None)]
