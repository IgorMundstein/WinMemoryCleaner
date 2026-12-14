// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WinMemoryCleaner
{
    public abstract class View : Window
    {
        protected View(Window owner = null, bool isDialog = false)
            : base()
        {
            Closed += OnWindowClosed;
            Loaded += OnWindowLoaded;

            IsDialog = isDialog;
            Owner = owner;

            if (IsDialog && Owner != null)
            {
                WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }

            // If you need custom centering, use dispatcher (no need for Visibility.Hidden)
            Dispatcher.BeginInvoke(new Action(CenterOverOwner), DispatcherPriority.Loaded);
        }

        public bool IsDialog { get; private set; }

        protected void CenterOverOwner()
        {
            if (Owner != null)
            {
                Left = Owner.Left + (Owner.Width - Width) / 2;
                Top = Owner.Top + (Owner.Height - Height) / 2;
            }
        }

        protected void OnWindowClosed(object sender, EventArgs e)
        {
            if (Owner != null)
            {
                Owner.IsEnabled = true;
            }
        }

        protected void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            if (Owner != null)
            {
                Owner.IsEnabled = false;
            }
        }

        protected void Refresh()
        {
            // Refresh main window
            InvalidateVisual();
            InvalidateArrange();
            InvalidateMeasure();
            UpdateLayout();

            // Refresh owned windows (non-dialogs)
            foreach (var window in OwnedWindows.Cast<View>().Where(w => w != null && !w.IsDialog))
            {
                window.InvalidateVisual();
                window.InvalidateArrange();
                window.InvalidateMeasure();
                window.UpdateLayout();
            }

            // Reopen context menus if needed
            var helpButton = FindName("HelpButton") as Button;

            if (helpButton != null)
            {
                var contextMenu = helpButton.Resources["HelpContextMenu"] as ContextMenu;

                if (contextMenu != null && contextMenu.IsOpen)
                {
                    contextMenu.IsOpen = false;
                    contextMenu.IsOpen = true;
                }
            }
        }
    }
}
