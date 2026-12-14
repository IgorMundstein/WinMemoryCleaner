// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

namespace WinMemoryCleaner
{
    public class SupportViewModel : ViewModel
    {
        public SupportViewModel(INotificationService notificationService, IOperatingSystem operatingSystemService)
            : base(notificationService, operatingSystemService)
        {
        }
    }
}
