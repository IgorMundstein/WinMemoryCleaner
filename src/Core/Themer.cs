// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using WinFormsColor = System.Drawing.Color;
using WpfApplication = System.Windows.Application;
using WpfBrush = System.Windows.Media.SolidColorBrush;
using WpfColor = System.Windows.Media.Color;
using WpfResourceDictionary = System.Windows.ResourceDictionary;

namespace WinMemoryCleaner
{
    /// <summary>Centralized theme manager that provides all theme resources with enhanced security</summary>
    public static class Themer
    {
        private const Enums.Theme DEFAULT_THEME = Enums.Theme.Dark;
        private const int MAX_BRUSHES_COUNT = 500;
        private const int MAX_RESOURCE_KEY_LENGTH = 100;
        private const int MAX_RESOURCE_PATH_LENGTH = 260;
        private const int MAX_HEX_COLOR_LENGTH = 9;
        private const int INITIALIZATION_TIMEOUT_MS = 30000;

        private static readonly Regex _hexColorPattern = new Regex(@"^#([A-Fa-f0-9]{3}|[A-Fa-f0-9]{6}|[A-Fa-f0-9]{8})$", RegexOptions.Compiled);
        private static readonly Regex _resourceKeyPattern = new Regex(@"^[a-zA-Z0-9_.]+$", RegexOptions.Compiled);

        private static readonly object _lockObject = new object();
        private static readonly object _initializationLock = new object();
        private static volatile bool _isInitialized;
        private static volatile bool _isInitializing;
        private static volatile bool _isThemeApplied;
        private static volatile Theme _activeTheme;
        private static readonly Timer _initializationTimer = InitializeTimer();

        private static Enums.Theme _theme = DEFAULT_THEME;
        private static List<WpfBrush> _brushes;
        private static List<Enums.Theme> _themes;
        private static readonly Dictionary<string, WinFormsColor> _colorCache = new Dictionary<string, WinFormsColor>(StringComparer.Ordinal);
        private static DateTime _lastInitializationAttempt = DateTime.MinValue;

        private static Timer InitializeTimer()
        {
            try
            {
                return new Timer(OnInitializationTimeout, null, Timeout.Infinite, Timeout.Infinite);
            }
            catch
            {
                return null;
            }
        }

        private static void OnInitializationTimeout(object state)
        {
            Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Theme, "Theme initialization timed out", new LogData { Stage = "Timeout" });

            lock (_initializationLock)
            {
                if (_isInitializing)
                {
                    _isInitializing = false;
                    InitializeMinimalDefaults();
                    _isInitialized = true;
                }
            }
        }

        private static void InitializeMinimalDefaults()
        {
            _themes = new List<Enums.Theme> { Enums.Theme.Dark, Enums.Theme.Light };
            _brushes = new List<WpfBrush>();
            _theme = DEFAULT_THEME;
            _isThemeApplied = false;
        }

        private static void EnsureInitialized()
        {
            if (_isInitialized)
            {
                return;
            }

            var timeSinceLastAttempt = DateTime.UtcNow - _lastInitializationAttempt;
            if (timeSinceLastAttempt.TotalSeconds < 1 && _lastInitializationAttempt != DateTime.MinValue)
            {
                Thread.Sleep(100);
                if (_isInitialized)
                {
                    return;
                }
            }

            lock (_initializationLock)
            {
                if (_isInitialized)
                {
                    return;
                }

                if (_isInitializing)
                {
                    Monitor.Wait(_initializationLock, 5000);
                    return;
                }

                _isInitializing = true;
                _lastInitializationAttempt = DateTime.UtcNow;

                try
                {
                    if (_initializationTimer != null)
                    {
                        _initializationTimer.Change(INITIALIZATION_TIMEOUT_MS, Timeout.Infinite);
                    }

                    InitializeThemes();
                    InitializeBrushes();
                    _theme = Load(DEFAULT_THEME);

                    _isInitialized = true;
                    _isInitializing = false;

                    if (_initializationTimer != null)
                    {
                        _initializationTimer.Change(Timeout.Infinite, Timeout.Infinite);
                    }

                    Monitor.PulseAll(_initializationLock);
                }
                catch (Exception e)
                {
                    Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Theme, "No theme applied", new LogData { Stage = "Initialize" }, e);

                    InitializeMinimalDefaults();
                    _isInitialized = true;
                    _isInitializing = false;

                    Monitor.PulseAll(_initializationLock);
                }
            }
        }

        private static bool IsValidResourceKey(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            if (key.Length > MAX_RESOURCE_KEY_LENGTH)
            {
                return false;
            }

            try
            {
                return _resourceKeyPattern.IsMatch(key);
            }
            catch
            {
                return false;
            }
        }

        private static bool IsValidTheme(Enums.Theme theme)
        {
            try
            {
                return Enum.IsDefined(typeof(Enums.Theme), theme);
            }
            catch
            {
                return false;
            }
        }

        private static void InitializeThemes()
        {
            try
            {
                var enumValues = Enum.GetValues(typeof(Enums.Theme));
                if (enumValues == null || enumValues.Length == 0)
                {
                    _themes = new List<Enums.Theme> { Enums.Theme.Dark };
                    return;
                }

                _themes = new List<Enums.Theme>();

                foreach (Enums.Theme theme in enumValues)
                {
                    if (IsValidTheme(theme))
                    {
                        _themes.Add(theme);
                    }
                }

                if (_themes.Count == 0)
                {
                    _themes.Add(Enums.Theme.Dark);
                }
            }
            catch (Exception e)
            {
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Theme, "Themes not listed, only Dark offered", new LogData { Stage = "Themes" }, e);
                _themes = new List<Enums.Theme> { Enums.Theme.Dark };
            }
        }

        private static void InitializeBrushes()
        {
            try
            {
                var colorType = typeof(WinFormsColor);
                if (colorType == null)
                {
                    _brushes = new List<WpfBrush>();
                    return;
                }

                var colorProperties = colorType.GetProperties(BindingFlags.Public | BindingFlags.Static);
                if (colorProperties == null || colorProperties.Length == 0)
                {
                    _brushes = new List<WpfBrush>();
                    return;
                }

                _brushes = new List<WpfBrush>();
                var processedCount = 0;

                foreach (var property in colorProperties)
                {
                    try
                    {
                        if (processedCount >= MAX_BRUSHES_COUNT)
                        {
                            Logger.Write(Enums.Log.Levels.Debug, Constants.App.EventId.Theme, "Brush limit reached", new LogData { Stage = "Brushes" });
                            break;
                        }

                        if (property == null || property.PropertyType != typeof(WinFormsColor))
                        {
                            continue;
                        }

                        var color = (WinFormsColor)property.GetValue(null, null);

                        if (color.A == 255)
                        {
                            var wpfColor = WpfColor.FromArgb(color.A, color.R, color.G, color.B);
                            _brushes.Add(new WpfBrush(wpfColor));
                            processedCount++;
                        }
                    }
                    catch (Exception e)
                    {
                        Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Theme, "Brush not listed", new LogData { Stage = "Brush" }, e);
                    }
                }

                try
                {
                    _brushes = _brushes
                        .OrderBy(GetColorHueSafe)
                        .ThenBy(GetColorSaturationSafe)
                        .ThenBy(GetColorBrightnessSafe)
                        .ToList();
                }
                catch (Exception e)
                {
                    Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Theme, "Brushes not sorted", new LogData { Stage = "SortBrushes" }, e);
                }
            }
            catch (Exception e)
            {
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Theme, "Brushes not listed", new LogData { Stage = "Brushes" }, e);
                _brushes = new List<WpfBrush>();
            }
        }

        private static float GetColorHueSafe(WpfBrush brush)
        {
            try
            {
                if (brush == null)
                {
                    return 0f;
                }

                var color = brush.Color;
                var winFormsColor = WinFormsColor.FromArgb(color.A, color.R, color.G, color.B);
                var hue = winFormsColor.GetHue();

                if (float.IsNaN(hue) || float.IsInfinity(hue))
                {
                    return 0f;
                }

                return Math.Max(0f, Math.Min(360f, hue));
            }
            catch
            {
                return 0f;
            }
        }

        private static float GetColorSaturationSafe(WpfBrush brush)
        {
            try
            {
                if (brush == null)
                {
                    return 0f;
                }

                var color = brush.Color;
                var winFormsColor = WinFormsColor.FromArgb(color.A, color.R, color.G, color.B);
                var saturation = winFormsColor.GetSaturation();

                if (float.IsNaN(saturation) || float.IsInfinity(saturation))
                {
                    return 0f;
                }

                return Math.Max(0f, Math.Min(1f, saturation));
            }
            catch
            {
                return 0f;
            }
        }

        private static float GetColorBrightnessSafe(WpfBrush brush)
        {
            try
            {
                if (brush == null)
                {
                    return 0f;
                }

                var color = brush.Color;
                var winFormsColor = WinFormsColor.FromArgb(color.A, color.R, color.G, color.B);
                var brightness = winFormsColor.GetBrightness();

                if (float.IsNaN(brightness) || float.IsInfinity(brightness))
                {
                    return 0f;
                }

                return Math.Max(0f, Math.Min(1f, brightness));
            }
            catch
            {
                return 0f;
            }
        }

        /// <summary>Gets the accent color for Windows Forms controls.</summary>
        public static WinFormsColor AccentColor
        {
            get { return GetColorSafe(Helper.NameOf(() => AccentColor).Replace("Color", string.Empty), WinFormsColor.DeepSkyBlue); }
        }

        /// <summary>Gets the primary background color for Windows Forms controls.</summary>
        public static WinFormsColor PrimaryBackgroundColor
        {
            get { return GetColorSafe(Helper.NameOf(() => PrimaryBackgroundColor).Replace("Color", string.Empty), WinFormsColor.FromArgb(32, 32, 32)); }
        }

        /// <summary>Gets the primary border color for Windows Forms controls.</summary>
        public static WinFormsColor PrimaryBorderColor
        {
            get { return GetColorSafe(Helper.NameOf(() => PrimaryBorderColor).Replace("Color", string.Empty), WinFormsColor.FromArgb(48, 48, 48)); }
        }

        /// <summary>Gets the secondary border color for Windows Forms controls.</summary>
        public static WinFormsColor SecondaryBorderColor
        {
            get { return GetColorSafe(Helper.NameOf(() => SecondaryBorderColor).Replace("Color", string.Empty), WinFormsColor.DimGray); }
        }

        /// <summary>Gets the secondary foreground color for Windows Forms controls.</summary>
        public static WinFormsColor SecondaryForegroundColor
        {
            get { return GetColorSafe(Helper.NameOf(() => SecondaryForegroundColor).Replace("Color", string.Empty), WinFormsColor.White); }
        }

        private static WinFormsColor GetColorSafe(string resourceKey, WinFormsColor fallback)
        {
            if (!IsValidResourceKey(resourceKey))
            {
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Theme, "Color name not valid, fallback used", new LogData { Stage = "Color" });
                return fallback;
            }

            try
            {
                lock (_colorCache)
                {
                    WinFormsColor cachedColor;
                    if (_colorCache.TryGetValue(resourceKey, out cachedColor))
                    {
                        return cachedColor;
                    }
                }

                EnsureInitialized();

                var app = WpfApplication.Current;
                if (app != null && app.Resources != null)
                {
                    var resource = app.Resources[resourceKey] as WpfBrush;
                    if (resource != null)
                    {
                        var color = resource.Color;
                        var appResult = WinFormsColor.FromArgb(color.A, color.R, color.G, color.B);

                        lock (_colorCache)
                        {
                            if (!_colorCache.ContainsKey(resourceKey))
                            {
                                _colorCache[resourceKey] = appResult;
                            }
                        }

                        return appResult;
                    }
                }

                var themeColor = GetColorFromTheme(_activeTheme, resourceKey);
                if (themeColor.HasValue)
                {
                    lock (_colorCache)
                    {
                        if (!_colorCache.ContainsKey(resourceKey))
                        {
                            _colorCache[resourceKey] = themeColor.Value;
                        }
                    }

                    return themeColor.Value;
                }

                return fallback;
            }
            catch (Exception e)
            {
                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Theme, "Color not read, fallback used", new LogData { Stage = "Color" }, e);
                return fallback;
            }
        }

        public static List<WpfBrush> Brushes
        {
            get
            {
                EnsureInitialized();
                lock (_lockObject)
                {
                    var brushes = _brushes;
                    if (brushes == null || brushes.Count == 0)
                    {
                        return new List<WpfBrush>();
                    }

                    return new List<WpfBrush>(brushes);
                }
            }
        }

        /// <summary>Gets or sets the theme with enhanced validation and error handling.</summary>
        public static Enums.Theme Theme
        {
            get
            {
                EnsureInitialized();
                lock (_lockObject)
                {
                    return _theme;
                }
            }
            set
            {
                if (!IsValidTheme(value))
                {
                    throw new ArgumentException("Invalid theme value: " + value, "value");
                }

                EnsureInitialized();

                var themeChanged = false;

                lock (_lockObject)
                {
                    if (_theme == value && _isThemeApplied)
                    {
                        return;
                    }

                    var oldTheme = _theme;

                    try
                    {
                        var effectiveTheme = Load(value);
                        _theme = effectiveTheme;
                        themeChanged = _theme != oldTheme;

                        lock (_colorCache)
                        {
                            _colorCache.Clear();
                        }
                    }
                    catch
                    {
                        _theme = oldTheme;
                        throw;
                    }
                }

                if (themeChanged)
                {
                    App.ReleaseMemory();
                }
            }
        }

        public static List<Enums.Theme> Themes
        {
            get
            {
                EnsureInitialized();
                lock (_lockObject)
                {
                    var themes = _themes;
                    if (themes == null || themes.Count == 0)
                    {
                        return new List<Enums.Theme> { Enums.Theme.Dark };
                    }

                    return new List<Enums.Theme>(themes);
                }
            }
        }

        private static bool IsValidHexColor(string hex)
        {
            if (string.IsNullOrEmpty(hex))
            {
                return false;
            }

            if (hex.Length > MAX_HEX_COLOR_LENGTH)
            {
                return false;
            }

            try
            {
                return _hexColorPattern.IsMatch(hex);
            }
            catch
            {
                return false;
            }
        }

        internal static WinFormsColor? GetColorFromTheme(Theme theme, string resourceKey)
        {
            if (theme == null || !IsValidResourceKey(resourceKey))
            {
                return null;
            }

            var property = typeof(Theme).GetProperty(resourceKey, BindingFlags.Public | BindingFlags.Instance);
            if (property == null || property.PropertyType != typeof(string))
            {
                return null;
            }

            var hex = property.GetValue(theme, null) as string;
            if (!IsValidHexColor(hex))
            {
                return null;
            }

            var wpfColor = ParseHexColor(hex);
            return WinFormsColor.FromArgb(wpfColor.A, wpfColor.R, wpfColor.G, wpfColor.B);
        }

        internal static string GetThemeResourcePath(Enums.Theme theme)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0}{1}Theme{2}",
                Constants.App.ThemesResourcePath,
                theme,
                Constants.App.EmbeddedResourcePathExtension);
        }

        /// <summary>Reads a theme, which needs every color. A missing one would keep the color of the theme before.</summary>
        internal static Theme DeserializeTheme(string json)
        {
            var theme = Helper.Deserialize<Theme>(json);

            var invalidColors = typeof(Theme)
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(property => theme == null || !IsValidHexColor(property.GetValue(theme, null) as string))
                .Select(property => property.Name)
                .ToList();

            if (invalidColors.Any())
            {
                throw new InvalidDataException("Missing or invalid theme colors: " + string.Join(", ", invalidColors));
            }

            return theme;
        }

        internal static Theme LoadThemeFromResource(string resourcePath)
        {
            if (string.IsNullOrWhiteSpace(resourcePath) || resourcePath.Contains("..") || resourcePath.Length > MAX_RESOURCE_PATH_LENGTH)
            {
                return null;
            }

            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourcePath))
            {
                if (stream == null)
                {
                    return null;
                }

                using (var reader = new StreamReader(stream))
                {
                    return DeserializeTheme(reader.ReadToEnd());
                }
            }
        }

        internal static Theme ResolveTheme(Enums.Theme theme, out Enums.Theme resolvedTheme)
        {
            return ResolveTheme(theme, LoadThemeResource, out resolvedTheme);
        }

        internal static Theme ResolveTheme(Enums.Theme theme, Func<Enums.Theme, Theme> loader, out Enums.Theme resolvedTheme)
        {
            resolvedTheme = IsValidTheme(theme) ? theme : DEFAULT_THEME;

            try
            {
                var resource = loader != null ? loader(resolvedTheme) : null;

                if (resource == null)
                {
                    throw new FileNotFoundException("Theme resource not found.");
                }

                return resource;
            }
            catch (Exception e)
            {
                // With the same stage, the logger would only count the failure of the second theme
                var data = new LogData { Stage = "Load" + resolvedTheme };

                if (resolvedTheme == DEFAULT_THEME)
                {
                    Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Theme, "No theme applied", data, e);
                    return null;
                }

                Logger.Write(Enums.Log.Levels.Warning, Constants.App.EventId.Theme, "Theme not loaded, Dark used", data, e);
            }

            return ResolveTheme(DEFAULT_THEME, loader, out resolvedTheme);
        }

        private static Theme LoadThemeResource(Enums.Theme theme)
        {
            var resourcePath = GetThemeResourcePath(theme);
            return LoadThemeFromResource(resourcePath);
        }

        internal static bool ApplyTheme(Theme resource, WpfResourceDictionary targetResources)
        {
            if (resource == null || targetResources == null)
            {
                return false;
            }

            try
            {
                var appliedAny = false;

                foreach (var property in typeof(Theme).GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    var hex = property.GetValue(resource, null) as string;

                    if (!IsValidHexColor(hex))
                    {
                        continue;
                    }

                    var color = ParseHexColor(hex);
                    targetResources[property.Name] = new WpfBrush(color);
                    appliedAny = true;
                }

                return appliedAny;
            }
            catch (Exception e)
            {
                Logger.Write(Enums.Log.Levels.Error, Constants.App.EventId.Theme, "No theme applied", new LogData { Stage = "Apply" }, e);
                return false;
            }
        }

        private static Enums.Theme Load(Enums.Theme theme)
        {
            Enums.Theme resolvedTheme;
            var resource = ResolveTheme(theme, out resolvedTheme);

            if (resource == null)
            {
                _isThemeApplied = false;
                return resolvedTheme;
            }

            _activeTheme = resource;

            var app = WpfApplication.Current;
            if (app == null || app.Resources == null)
            {
                Logger.Write(Enums.Log.Levels.Debug, Constants.App.EventId.Theme, "No application to apply the theme to", new LogData { Stage = "Apply" });
                _isThemeApplied = false;
                return resolvedTheme;
            }

            _isThemeApplied = ApplyTheme(resource, app.Resources);
            return resolvedTheme;
        }

        private static WpfColor ParseHexColor(string hexColor)
        {
            if (string.IsNullOrEmpty(hexColor))
            {
                throw new ArgumentException("Hex color cannot be null or empty", "hexColor");
            }

            if (!IsValidHexColor(hexColor))
            {
                throw new ArgumentException("Invalid hex color format: " + hexColor, "hexColor");
            }

            try
            {
                var color = System.Drawing.ColorTranslator.FromHtml(hexColor);
                return WpfColor.FromArgb(color.A, color.R, color.G, color.B);
            }
            catch (Exception e)
            {
                throw new ArgumentException("Invalid hex color format: " + hexColor, "hexColor", e);
            }
        }

        public static void Cleanup()
        {
            lock (_initializationLock)
            {
                if (_initializationTimer != null)
                {
                    _initializationTimer.Dispose();
                }
            }

            lock (_colorCache)
            {
                _colorCache.Clear();
            }
        }
    }
}
