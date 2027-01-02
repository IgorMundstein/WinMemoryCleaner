// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Input;
using System.Windows.Interop;

namespace WinMemoryCleaner
{
    public class HotkeyService : IHotkeyService
    {
        private readonly IOperatingSystem _operatingSystemService;
        private readonly Dictionary<Hotkey, Action> _registered = new Dictionary<Hotkey, Action>();

        public HotkeyService(IOperatingSystem operatingSystemService)
        {
            _operatingSystemService = operatingSystemService;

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
                    var hotkeys = _registered.Keys.ToList();

                    foreach (var hotkey in hotkeys)
                    {
                        try
                        {
                            Unregister(hotkey);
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
            Hotkey hotkey = null;

            try
            {
                hotkey = new Hotkey
                (
                    key: KeyInterop.KeyFromVirtualKey(((int)msg.lParam >> 16) & 0xFFFF),
                    modifiers: (ModifierKeys)((int)msg.lParam & 0xF) // Only the modifier keys. With MOD_NOREPEAT, the lookup would fail
                );
            }
            catch (Exception e)
            {
                Logger.Debug(e);
            }

            if (hotkey != null && _registered.TryGetValue(hotkey, out action))
            {
                action();
            }
        }

        public int Register(Hotkey hotkey, Action action)
        {
            if (hotkey == null || action == null)
            {
                return Constants.Win.SystemErrorCode.ErrorInvalidParameter;
            }

            Unregister(hotkey);

            var modifiers = (uint)hotkey.Modifiers;

            if (_operatingSystemService.OperatingSystem.IsWindows7OrGreater)
            {
                modifiers |= Constants.Win.Keyboard.ModNoRepeat;
            }

            if (!NativeMethods.RegisterHotKey(IntPtr.Zero, hotkey.GetHashCode(), modifiers, (uint)KeyInterop.VirtualKeyFromKey(hotkey.Key)))
            {
                return Marshal.GetLastWin32Error();
            }

            _registered[hotkey] = action;

            return Constants.Win.SystemErrorCode.ErrorSuccess;
        }

        public bool Unregister(Hotkey hotkey)
        {
            if (hotkey == null || !NativeMethods.UnregisterHotKey(IntPtr.Zero, hotkey.GetHashCode()))
            {
                return false;
            }

            _registered.Remove(hotkey);

            return true;
        }
    }
}
