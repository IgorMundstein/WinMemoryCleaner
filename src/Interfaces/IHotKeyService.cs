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

        bool Register(Hotkey hotkey, Action action);

        bool Unregister(Hotkey hotkey);
    }
}
