// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Input;
using System.Windows.Interop;

namespace WinMemoryCleaner
{
    public class HotkeyService : IHotkeyService
    {
        private readonly bool _isSupported = Environment.OSVersion.Version.Major >= 6; // Minimum supported Windows Vista / Server 2003
        private readonly Dictionary<Hotkey, Action> _registered = new Dictionary<Hotkey, Action>();

        public HotkeyService()
        {
            if (!_isSupported)
            {
                return;
            }

            Keys = new List<Key>
            (
                Enum.GetValues(typeof(Key))
                    .Cast<Key>()
                    .Where(key => new Regex("^([A-Z]|F([1-9]|1[0-2]))$", RegexOptions.IgnoreCase) // (A-Z) (F1-F12)
                    .Match(key.ToString().ToUpper(Localizer.Culture)).Success)
            );

            Modifiers = new Dictionary<ModifierKeys, string>
            {
                { ModifierKeys.Control | ModifierKeys.Alt, "CTRL + ALT" },
                { ModifierKeys.Control | ModifierKeys.Shift, "CTRL + SHIFT" },
                { ModifierKeys.Alt | ModifierKeys.Shift, "SHIFT + ALT" }
            };

            ComponentDispatcher.ThreadPreprocessMessage += OnThreadPreprocessMessage;
        }

        /// <summary>Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.</summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>Releases unmanaged and - optionally - managed resources.</summary>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                try
                {
                    var hotKeys = _registered.Keys.ToList();

                    foreach (var hotKey in hotKeys)
                    {
                        try
                        {
                            Unregister(hotKey);
                        }
                        catch
                        {
                        }
                    }
                }
                catch
                {
                }

                try
                {
                    ComponentDispatcher.ThreadPreprocessMessage -= OnThreadPreprocessMessage;
                }
                catch
                {
                }
            }
        }

        public List<Key> Keys { get; private set; }

        public Dictionary<ModifierKeys, string> Modifiers { get; private set; }

        /// <summary>Called when the message pump receives a keyboard message.</summary>
        private void OnThreadPreprocessMessage(ref MSG msg, ref bool handled)
        {
            if (msg.message != Constants.Win.Keyboard.WmHotkey)
            {
                return;
            }

            Action action;
            Hotkey hotKey = null;

            try
            {
                hotKey = new Hotkey
                (
                    key: KeyInterop.KeyFromVirtualKey(((int)msg.lParam >> 16) & 0xFFFF),
                    modifiers: (ModifierKeys)((int)msg.lParam & 0xFFFF)
                );
            }
            catch (Exception e)
            {
                Logger.Debug(e);
            }

            if (hotKey != null && _registered.TryGetValue(hotKey, out action))
            {
                action();
            }
        }

        public bool Register(Hotkey hotkey, Action action)
        {
            var result = false;

            try
            {
                if (!_isSupported || hotkey == null || action == null)
                {
                    return false;
                }

                Unregister(hotkey);

                result = NativeMethods.RegisterHotKey(IntPtr.Zero, hotkey.GetHashCode(), (uint)hotkey.Modifiers, (uint)KeyInterop.VirtualKeyFromKey(hotkey.Key));

                if (result && !_registered.ContainsKey(hotkey))
                {
                    _registered.Add(hotkey, action);
                }
            }
            catch
            {
            }

            return result;
        }

        public bool Unregister(Hotkey hotkey)
        {
            var result = false;

            try
            {
                if (!_isSupported || hotkey == null)
                {
                    return false;
                }

                result = NativeMethods.UnregisterHotKey(IntPtr.Zero, hotkey.GetHashCode());

                _registered.Remove(hotkey);
            }
            catch
            {
            }

            return result;
        }
    }
}
