// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System.Windows;

namespace WinMemoryCleaner
{
    public partial class MessageDialog : View
    {
        private readonly MessageDialogViewModel _viewModel;

        public MessageDialog(Window owner = null)
            : base(owner, true)
        {
            InitializeComponent();

            _viewModel = DataContext as MessageDialogViewModel;

            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            if (owner != null)
            {
                MaxWidth = owner.ActualWidth * 0.9;
            }
        }

        public MessageDialog(Window owner, string message, Enums.Dialog.Button rightButton, Enums.Dialog.Button leftButton = Enums.Dialog.Button.None)
            : this(owner)
        {
            _viewModel.LeftButton = leftButton.GetKeyValue();
            _viewModel.Message = message;
            _viewModel.RightButton = rightButton.GetKeyValue();

            InitializeComponent();
        }

        private void OnLeftButtonClick(object sender, RoutedEventArgs e)
        {
            DialogResult = _viewModel.LeftButton.Value;

            Close();
        }

        private void OnRightButtonClick(object sender, RoutedEventArgs e)
        {
            DialogResult = _viewModel.RightButton.Value;

            Close();
        }
    }
}
