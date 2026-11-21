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
    public partial class CommentDialog : Form
    {
        public string UserComment => CommentContent.Text;
        public CommentDialog()
        {
            InitializeComponent();
        }
        public CommentDialog(string Text) : this()
        {
            CommentContent.Text = Text;
        }
    }
}
