// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System.Windows;

namespace WinMemoryCleaner
{
    public partial class SupportWindow : View
    {
        public SupportWindow(Window owner, bool showInTaskbar = false, WindowStartupLocation windowStartupLocation = WindowStartupLocation.CenterOwner)
            : base(owner, true)
        {
            InitializeComponent();

            ShowInTaskbar = showInTaskbar;
            WindowStartupLocation = windowStartupLocation;
        }

        private void OnCloseButtonClick(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
