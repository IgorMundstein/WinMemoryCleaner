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

            var windowCorner = Constants.Win.DesktopWindowManager.Value.WindowCornerPreferenceRound;
            var windowCornerResult = NativeMethods.DwmSetWindowAttribute(Handle, Constants.Win.DesktopWindowManager.Attribute.WindowCornerPreference, ref windowCorner, sizeof(int));

            var borderColor = ColorTranslator.ToWin32(GetBorderColor());
            var borderColorResult = NativeMethods.DwmSetWindowAttribute(Handle, Constants.Win.DesktopWindowManager.Attribute.BorderColor, ref borderColor, sizeof(int));
        }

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
                public override Color MenuBorder
                {
                    get { return GetBorderColor(); }
                }

                public override Color MenuItemPressedGradientBegin
                {
                    get { return Color.Transparent; }
                }

                public override Color MenuItemPressedGradientEnd
                {
                    get { return Color.Transparent; }
                }

                public override Color MenuItemSelected
                {
                    get { return Color.Transparent; }
                }

                public override Color MenuItemSelectedGradientBegin
                {
                    get { return Color.Transparent; }
                }

                public override Color MenuItemSelectedGradientEnd
                {
                    get { return Color.Transparent; }
                }
            }
        }
    }
}
