// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System.Collections.Generic;

namespace WinMemoryCleaner
{
    public class MessageDialogViewModel : ViewModel
    {
        private KeyValuePair<string, bool?> _leftButton;
        private string _message;
        private KeyValuePair<string, bool?> _rightButton;

        public MessageDialogViewModel(INotificationService notificationService, IOperatingSystem operatingSystemService)
            : base(notificationService, operatingSystemService)
        {
            LeftButton = new KeyValuePair<string, bool?>("Left", false);
            RightButton = new KeyValuePair<string, bool?>("Right", true);
            Message = "Message";
        }

        public KeyValuePair<string, bool?> LeftButton
        {
            get { return _leftButton; }
            set
            {
                _leftButton = value;
                RaisePropertyChanged();
            }
        }

        public string Message
        {
            get { return _message; }
            set
            {
                _message = value;
                RaisePropertyChanged();
            }
        }

        public KeyValuePair<string, bool?> RightButton
        {
            get { return _rightButton; }
            set
            {
                _rightButton = value;
                RaisePropertyChanged();
            }
        }
    }
}
