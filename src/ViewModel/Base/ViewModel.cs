// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Diagnostics;
using System.Windows.Input;

namespace WinMemoryCleaner
{
    public abstract class ViewModel : ObservableObject
    {
        private bool _isBusy;

        protected ViewModel(INotificationService notificationService, IOperatingSystem operatingSystemService)
        {
            // Services
            NotificationService = notificationService;
            OperatingSystemService = operatingSystemService;

            // Commands
            NavigateUriCommand = new RelayCommand<Uri>(Navigate);
        }

        public bool IsBusy
        {
            get
            {
                return _isBusy;
            }
            set
            {
                try
                {
                    NotificationService.Loading(value);
                }
                catch
                {
                }

                _isBusy = value;

                RaisePropertyChanged();
            }
        }

        protected IOperatingSystem OperatingSystemService { get; private set; }

        protected INotificationService NotificationService { get; private set; }

        public ICommand NavigateUriCommand { get; private set; }

        public event Action OnNavigateUriCommandCompleted;

        /// <summary>Opens a link without waiting for the browser.</summary>
        protected void Navigate(Uri uri)
        {
            if (uri == null)
            {
                return;
            }

            try
            {
                OperatingSystemService.Start(new ProcessStartInfo
                {
                    FileName = uri.AbsoluteUri,
                    UseShellExecute = true
                });
            }
            catch (Exception e)
            {
                Logger.Debug(e);
                Notify(e.GetMessage());

                return;
            }

            if (OnNavigateUriCommandCompleted != null)
            {
                System.Windows.Application.Current.Dispatcher.Invoke((Action)delegate
                {
                    OnNavigateUriCommandCompleted();
                });
            }
        }

        protected void Notify(string message, string title = null, int timeout = 5, Enums.Icon.Notification icon = Enums.Icon.Notification.None)
        {
            NotificationService.Notify(message, title, timeout, icon);
        }
    }
}
