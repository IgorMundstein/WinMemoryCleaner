// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Collections.Generic;
using System.Windows.Input;

namespace WinMemoryCleaner
{
    public interface IHotkeyService : IDisposable
    {
        List<Key> Keys { get; }

        Dictionary<ModifierKeys, string> Modifiers { get; }

        /// <summary>Registers a hotkey for the calling thread. Only this thread gets the key presses, and only it can release the hotkey.</summary>
        /// <returns>The Win32 error code, or 0 for success.</returns>
        int Register(Hotkey hotkey, Action action);

        /// <summary>Releases a hotkey. If Windows refuses, for example because another thread registered it, the action stays.</summary>
        /// <returns><c>true</c> if Windows released the hotkey.</returns>
        bool Unregister(Hotkey hotkey);
    }
}
