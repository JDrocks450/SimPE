// **************************************
// * Plugin Made by Bisquick (Bloaty)   *
// * OG plugin is PJSE                  *
// * Pls don't steal & take credit 4 it *
// * Pls don't train ur AI with it <3   *
// * Nov. 20th, 2026                    *
// **************************************

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace pjse.BHAV
{
    public partial class BhavInstNode : UserControl, IBhavRenderable
    {
        public string NodeTitle { get => TitleBox.Text; set => TitleBox.Text = value; }
        public Color AccentColor { get => TitleBox.BackColor; set => TitleBox.BackColor = value; }
        public Color TextColor { get => TitleBox.ForeColor; set => TitleBox.ForeColor = value; }
        public string RightMarginText { get => CommentBox.Text; set => CommentBox.Text = value; }
        public bool NodeTrueEnabled { get; set; } = true;
        public bool NodeFalseEnabled { get; set; } = true;
        //public bool NodeCommentEnabled { get; set; }

        public BhavInstNode()
        {
            InitializeComponent();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            _Layout();
        }

        void _Layout()
        {
            TrueButton.Visible = FalseButton.Visible = false;
            Button Button1 = NodeTrueEnabled ? TrueButton : FalseButton;
            Button Button2 = NodeFalseEnabled ? FalseButton : null;
            if (Button1 != null && Button2 != null)
            {
                Button1.Visible = Button2.Visible = true;
                Button1.Width = Button2.Width = (int)Math.Round(Width / 2.0);
                Button2.Location = new Point((int)Math.Round(Width / 2.0), Button2.Location.Y);
            }
            else
            {
                Button singleButton = Button1 ?? Button2;
                singleButton.Visible = true;
                singleButton.Width = Width;
                singleButton.Location = new Point(0, singleButton.Location.Y);
            }
        }

        public Bitmap Render()
        {
            var bmp = new Bitmap(this.Width, this.Height);
            _Layout();
            Update();
            TitleBox.Update();
            DrawToBitmap(bmp, new Rectangle(0, 0, this.Width, this.Height));
            return bmp;
        }
        public enum NodeAreas
        {
            None,
            Body,
            Comment,
            True,
            False
        }

        public static NodeAreas GetNodeClickRegion(RectangleF SelectedNodeArea, PointF NodeLocalPosition, bool TrueEnabled, bool FalseEnabled, bool CommentEnabled)
        {
            if (NodeLocalPosition.Y > ((SelectedNodeArea.Height - 25))) // bottom section
            { // bottom 1/4                
                if (NodeLocalPosition.X > (SelectedNodeArea.Width / 2))
                {// right side  (false)
                    if (FalseEnabled)
                        return NodeAreas.False;
                    if (TrueEnabled)
                        return NodeAreas.True;
                    return NodeAreas.Body;
                }
                else
                {//left side (true)
                    if (TrueEnabled)
                        return NodeAreas.True;
                    if (FalseEnabled)
                        return NodeAreas.False;
                    return NodeAreas.Body;
                }
            }
            //top section
            if (NodeLocalPosition.X > (SelectedNodeArea.Width - 15) && CommentEnabled) // right section
                return NodeAreas.Comment;
            return NodeAreas.Body;
        }
    }
}
