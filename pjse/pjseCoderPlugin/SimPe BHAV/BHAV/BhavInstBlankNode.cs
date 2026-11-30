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
    public interface IBhavRenderable
    {
        string NodeTitle { get; set; }
        Color AccentColor { get; set; }
        Color TextColor { get; set; }
        int Width { get; set; }
        int Height { get; set; }

        Bitmap Render();
    }
    public partial class BhavInstBlankNode : UserControl, IBhavRenderable
    {
        public string NodeTitle { get => ContentBox.Text; set => ContentBox.Text = value; }
        public Color AccentColor { get => ContentBox.BackColor; set => ContentBox.BackColor = value; }
        public Color TextColor { get => ContentBox.ForeColor; set => ContentBox.ForeColor = value; }
        public ContentAlignment TextAlign { get => ContentBox.TextAlign; set => ContentBox.TextAlign = value; }
        public BhavInstBlankNode()
        {
            InitializeComponent();
        }
        public Bitmap Render()
        {
            var bmp = new Bitmap(this.Width, this.Height);
            Update();
            ContentBox.Update();
            DrawToBitmap(bmp, new Rectangle(0, 0, this.Width, this.Height));
            return bmp;
        }
    }
}
