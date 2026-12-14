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
            IHotkeyService hotKeyService = null;
            IMemoryService memoryService = null;
            INotificationService notificationService = null;
            IOperatingSystem operatingSystemService = null;

            if (!App.IsInDesignMode)
            {
                hotKeyService = DependencyInjection.Resolve<IHotkeyService>();
                memoryService = DependencyInjection.Resolve<IMemoryService>();
                notificationService = DependencyInjection.Resolve<INotificationService>();
                operatingSystemService = DependencyInjection.Resolve<IOperatingSystem>();
            }

            MainViewModel = new MainViewModel(hotKeyService, memoryService, notificationService, operatingSystemService);
            MessageDialogViewModel = new MessageDialogViewModel(notificationService, operatingSystemService);
            SupportViewModel = new SupportViewModel(notificationService, operatingSystemService);
        }

        /// <summary>Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.</summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>Releases unmanaged and - optionally - managed resources.</summary>
        /// <param name="disposing"><c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only unmanaged resources.</param>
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
    }
}
