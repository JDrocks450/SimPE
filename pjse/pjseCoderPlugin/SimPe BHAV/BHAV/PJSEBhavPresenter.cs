using SimPe.PackedFiles.UserInterface;
using SimPe.PackedFiles.Wrapper;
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
    /// <summary>
    /// Handles which Bhav presenter to display, either <see cref="BhavInstFlowPresenter"/> or <see cref="BhavInstListControl"/>
    /// </summary>
    internal partial class PJSEBhavPresenter : UserControl, IBhavPresenter
    {
        public IBhavPresenter Child { get; private set; }

        public int SelectedIndex
        {
            get => Child?.SelectedIndex ?? -1;
            set
            {
                if (Child != null)
                    Child.SelectedIndex = value;
            }
        }

        public PJSEBhavPresenter()
        {
            InitializeComponent();
        }

        public event EventHandler SelectedInstChanged
        {
            add
            {
                Child.SelectedInstChanged += value;
            }

            remove
            {
                Child.SelectedInstChanged -= value;
            }
        }

        public T Setup<T>(T Presenter) where T : Control,IBhavPresenter
        {
            Child = Presenter;
            this.Controls.Add(Presenter);
            Presenter.Dock = DockStyle.Fill;
            Presenter.SelectedIndex = -1;
            return (T)Child;
        }

        public void UpdateGUI(Bhav Wrapper)
        {
            Child.UpdateGUI(Wrapper);
        }

        public void Sort()
        {
            Child.Sort();
        }

        public void MoveInst(int Index)
        {
            Child.MoveInst(Index);
        }

        public void Add(BhavUIAddType Type)
        {
            Child.Add(Type);
        }

        public void Delete(BhavUIDeleteType Type)
        {
            Child.Delete(Type);
        }

        public void Relink()
        {
            Child.Relink();
        }

        public void Append(FileTable.Entry item)
        {
            Child.Append(item);
        }

        public void DeleteUnlinked()
        {
            Child.DeleteUnlinked();
        }
    }
}
