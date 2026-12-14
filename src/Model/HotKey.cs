// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Linq;
using System.Windows.Input;

namespace WinMemoryCleaner
{
    public class Hotkey
    {
        public Hotkey(ModifierKeys modifiers, Key key)
        {
            Key = key;
            Modifiers = modifiers;
        }

        public Key Key { get; private set; }

        public ModifierKeys Modifiers { get; private set; }

        public bool Equals(Hotkey hotKey)
        {
            if (ReferenceEquals(null, hotKey))
            {
                return false;
            }

            if (ReferenceEquals(this, hotKey))
            {
                return true;
            }

            return Equals(hotKey.Key, Key) && Equals(hotKey.Modifiers, Modifiers);
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj))
            {
                return false;
            }

            if (ReferenceEquals(this, obj))
            {
                return true;
            }

            return obj.GetType() == typeof(Hotkey) && Equals((Hotkey)obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Key.GetHashCode() * 397) ^ Modifiers.GetHashCode();
            }
        }

        public override string ToString()
        {
            var modifiers = Enum.GetValues(typeof(ModifierKeys))
                .Cast<ModifierKeys>()
                .Where(flag => Modifiers.HasFlag(flag) && flag != 0)
                .OrderByDescending(flag => flag.ToString());

            return string.Format(Localizer.Culture, "{0} + {1}", string.Join(" + ", modifiers), Key).ToUpper(Localizer.Culture);
        }
    }
}
