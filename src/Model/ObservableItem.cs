// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;

namespace WinMemoryCleaner
{
    public class ObservableItem<T> : ObservableObject
    {
        private bool _isEnabled;

        public ObservableItem(string name, Func<T> getter, Action<T> setter, bool isEnabled = true, string toolTip = null)
        {
            Getter = getter;
            _isEnabled = isEnabled;
            Name = name;
            Setter = setter;
            ToolTip = toolTip;
        }

        public Func<T> Getter { get; private set; }

        public bool IsEnabled
        {
            get { return _isEnabled; }
            set
            {
                if (_isEnabled != value)
                {
                    _isEnabled = value;
                    RaisePropertyChanged();
                }
            }
        }

        public string Name { get; private set; }

        public Action<T> Setter { get; private set; }

        public string ToolTip { get; private set; }

        public T Value
        {
            get { return Getter != null ? Getter() : default(T); }
            set
            {
                if (Setter != null)
                {
                    Setter(value);
                    RaisePropertyChanged();
                }
            }
        }
    }
}
