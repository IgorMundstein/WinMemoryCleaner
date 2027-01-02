// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;

namespace WinMemoryCleaner
{
    public class ViewModelLocator : IDisposable
    {
        public ViewModelLocator()
        {
            IHotkeyService hotkeyService = null;
            IMemoryService memoryService = null;
            INotificationService notificationService = null;
            IOperatingSystem operatingSystemService = null;

            if (!App.IsInDesignMode)
            {
                hotkeyService = DependencyInjection.Resolve<IHotkeyService>();
                memoryService = DependencyInjection.Resolve<IMemoryService>();
                notificationService = DependencyInjection.Resolve<INotificationService>();
                operatingSystemService = DependencyInjection.Resolve<IOperatingSystem>();
            }

            MainViewModel = new MainViewModel(hotkeyService, memoryService, notificationService, operatingSystemService);
            MessageDialogViewModel = new MessageDialogViewModel(notificationService, operatingSystemService);
            SupportViewModel = new SupportViewModel(notificationService, operatingSystemService);
        }

        public MainViewModel MainViewModel
        {
            get
            {
                return DependencyInjection.Resolve<MainViewModel>();
            }
            private set
            {
                DependencyInjection.RegisterInstance(value);
            }
        }

        public MessageDialogViewModel MessageDialogViewModel
        {
            get
            {
                return DependencyInjection.Resolve<MessageDialogViewModel>();
            }
            private set
            {
                DependencyInjection.RegisterInstance(value);
            }
        }

        public SupportViewModel SupportViewModel
        {
            get
            {
                return DependencyInjection.Resolve<SupportViewModel>();
            }
            private set
            {
                DependencyInjection.RegisterInstance(value);
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                try
                {
                    if (MainViewModel != null)
                    {
                        MainViewModel.Dispose();
                    }
                }
                catch
                {
                }
            }
        }
    }
}
