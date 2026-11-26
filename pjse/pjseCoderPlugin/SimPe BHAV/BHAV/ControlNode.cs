using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace pjse.BHAV
{
    public partial class ControlNode : UserControl
    {
        public class ControlNodeOptions
        {
            public ControlNodeOptions(Color backgroundColor, string text, Color outlineColor, float outlineWidth, Color textColor)
            {
                BackgroundColor = backgroundColor;
                Text = text;
                OutlineColor = outlineColor;
                OutlineWidth = outlineWidth;
                TextColor = textColor;
            }

            public Color BackgroundColor { get; set; } = Color.FromArgb(38, 38, 38);
            public string Text { get; set; } = string.Empty;
            public Color OutlineColor { get; set; } = Color.White;
            public float OutlineWidth { get; set; } = 2.5f;
            public Color TextColor { get; set; } = Color.White;
            public Font Font { get; set; } = new Font("Microsoft Sans Serif", 14f, FontStyle.Regular, GraphicsUnit.Pixel);

            public float EdgesWidth { get; set; } = 0.45f;
        }

        public ControlNode()
        {
            InitializeComponent();
        }

        public static void DrawShape(Graphics g, RectangleF bounds, ControlNodeOptions options)
        {
            if (g == null) throw new ArgumentNullException(nameof(g));
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            var oldSmoothing = g.SmoothingMode;
            var oldTextMode = g.TextRenderingHint;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Inset bounds by half the outline width so the stroke doesn't clip at the edges
            float halfPen = options.OutlineWidth / 2f;
            RectangleF rect = RectangleF.Inflate(bounds, -halfPen, -halfPen);

            float midY = rect.Y + rect.Height / 2f;
            float pointDepth = Math.Min(rect.Height * options.EdgesWidth, rect.Width * 0.4f);

            // 6 vertices for a symmetrical left-and-right pointed badge:
            // Left tip -> Top-left -> Top-right -> Right tip -> Bottom-right -> Bottom-left
            PointF[] points =
            {
            new PointF(rect.Left, midY),
            new PointF(rect.Left + pointDepth, rect.Top),
            new PointF(rect.Right - pointDepth, rect.Top),
            new PointF(rect.Right, midY),
            new PointF(rect.Right - pointDepth, rect.Bottom),
            new PointF(rect.Left + pointDepth, rect.Bottom)
        };

            using (var path = new GraphicsPath())
            {
                path.AddPolygon(points);

                using (var bgBrush = new SolidBrush(options.BackgroundColor))
                {
                    g.FillPath(bgBrush, path);
                }

                if (options.OutlineWidth > 0 && options.OutlineColor != Color.Transparent)
                {
                    using (var pen = new Pen(options.OutlineColor, options.OutlineWidth)
                    {
                        LineJoin = LineJoin.Round,
                        Alignment = PenAlignment.Center
                    })
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }

            if (!string.IsNullOrEmpty(options.Text))
            {
                // Keep text inside the flat top/bottom region so it doesn't collide with the angled tips
                float horizontalPadding = pointDepth * 0.65f + 4f;
                float textWidth = Math.Max(1f, rect.Width - horizontalPadding * 2f);
                RectangleF textBounds = new RectangleF(
                    rect.Left + horizontalPadding,
                    rect.Top,
                    textWidth,
                    rect.Height);

                using (var textBrush = new SolidBrush(options.TextColor))
                using (var sf = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center,
                    Trimming = StringTrimming.EllipsisCharacter,
                    FormatFlags = StringFormatFlags.NoWrap
                })
                {
                    g.DrawString(options.Text, options.Font, textBrush, textBounds, sf);
                }
            }

            g.SmoothingMode = oldSmoothing;
            g.TextRenderingHint = oldTextMode;
        }

        public static void DrawRaw(Graphics g, ref RectangleF Area, Color OutlineColor, BHAVTerminators ControlType, int OutlineThickness = 1)
        {
            ControlNodeOptions options = new ControlNodeOptions(Color.Green, ControlType.ToString().ToUpper(), OutlineColor, OutlineThickness, Color.White);
            bool autosize = Area.Width == 0;
            if (autosize)
                Area.Width = 100;
            if (ControlType == BHAVTerminators.False)
                options.BackgroundColor = Color.Red;
            else if (ControlType == BHAVTerminators.Exception)
            {
                if (autosize)
                    Area.Width = 150;
                options.BackgroundColor = Color.DarkRed;
            }
            DrawShape(g, Area, options);
        }
        public static void DrawRaw(Graphics g, ref RectangleF Area, Color BackColor, Color ForeColor, string Text, Color OutlineColor, int OutlineThickness = 1)
        {
            ControlNodeOptions options = new ControlNodeOptions(BackColor, Text,  OutlineColor, OutlineThickness, ForeColor);
            DrawShape(g, Area, options);
        }
    }
}
