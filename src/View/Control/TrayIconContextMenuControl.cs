// Copyright (c) Igor Mundstein.
// SPDX-License-Identifier: GPL-3.0-only
// Source: https://github.com/IgorMundstein/WinMemoryCleaner

using System;
using System.Drawing;
using System.Windows.Forms;

namespace WinMemoryCleaner
{
    public sealed class TrayIconContextMenuControl : ContextMenuStrip
    {
        public TrayIconContextMenuControl()
        {
            BackColor = Themer.PrimaryBackgroundColor;
            ForeColor = Themer.SecondaryForegroundColor;
            Padding = new Padding(4);
            Renderer = new ToolStripRenderer();
            ShowCheckMargin = false;
            ShowImageMargin = false;

            // Rounded border
            var windowCorner = Constants.Win.DesktopWindowManager.Value.WindowCornerPreferenceRound;
            var windowCornerResult = NativeMethods.DwmSetWindowAttribute(Handle, Constants.Win.DesktopWindowManager.Attribute.WindowCornerPreference, ref windowCorner, sizeof(int));

            // Border color
            var borderColor = ColorTranslator.ToWin32(GetBorderColor());
            var borderColorResult = NativeMethods.DwmSetWindowAttribute(Handle, Constants.Win.DesktopWindowManager.Attribute.BorderColor, ref borderColor, sizeof(int));
        }

        /// <summary>Gets the border color matching the main window theme.</summary>
        /// <returns>Border color for consistency with main window</returns>
        private static Color GetBorderColor()
        {
            return Themer.PrimaryBorderColor;
        }

        public class ToolStripRenderer : ToolStripProfessionalRenderer
        {
            public ToolStripRenderer()
                : base(new ToolStripColorTable())
            {
                RoundedEdges = true;
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                if (e == null)
                {
                    throw new ArgumentNullException("e");
                }

                base.OnRenderItemText(e);

                e.Item.ForeColor = e.Item.Selected ? Themer.AccentColor : Themer.SecondaryForegroundColor;
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                if (e == null)
                {
                    throw new ArgumentNullException("e");
                }

                var toolStripSeparator = e.Item as ToolStripSeparator;

                if (toolStripSeparator == null)
                {
                    base.OnRenderSeparator(e);
                    return;
                }

                using (var pen = new Pen(GetBorderColor(), 2))
                {
                    var y = toolStripSeparator.Height / 2;
                    e.Graphics.DrawLine(pen, 0, y, toolStripSeparator.Width, y);
                }
            }

            public class ToolStripColorTable : ProfessionalColorTable
            {
                /// <summary>Gets the color that is the border color to use on a <see cref="MenuStrip"/>.</summary>
                public override Color MenuBorder
                {
                    get { return GetBorderColor(); }
                }

                /// <summary>Gets the starting color of the gradient used when a top-level ToolStripMenuItem is pressed down.</summary>
                public override Color MenuItemPressedGradientBegin
                {
                    get { return Color.Transparent; }
                }

                /// <summary>Gets the end color of the gradient used when a top-level ToolStripMenuItem is pressed down.</summary>
                public override Color MenuItemPressedGradientEnd
                {
                    get { return Color.Transparent; }
                }

                /// <summary>Gets the solid color to use when the menu item is selected.</summary>
                public override Color MenuItemSelected
                {
                    get { return Color.Transparent; }
                }

                /// <summary>Gets the starting color of the gradient used when the ToolStripMenuItem is selected.</summary>
                public override Color MenuItemSelectedGradientBegin
                {
                    get { return Color.Transparent; }
                }

                /// <summary>Gets the end color of the gradient used when the ToolStripMenuItem is selected.</summary>
                public override Color MenuItemSelectedGradientEnd
                {
                    get { return Color.Transparent; }
                }
            }
        }
    }
}
