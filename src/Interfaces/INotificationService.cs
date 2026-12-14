// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;

namespace WinMemoryCleaner
{
    public interface INotificationService : IDisposable
    {
        void Initialize();

        void Loading(bool running);

        void Notify(string message, string title = null, int timeout = 5, Enums.Icon.Notification icon = Enums.Icon.Notification.None);

        void Update(Memory memory, bool isOptimizing = false);
    }
}
