using SimPe.Interfaces.Plugin;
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
        /// <summary>
        /// Stores the current user selection for the <see cref="IBhavPresenter"/> type
        /// </summary>
        static Type _bhavPresenterType = typeof(BhavInstFlowPresenter);        

        public void SetupPresenter()
        {
            IBhavPresenter presenterInstance = null;
            try
            {
                presenterInstance = Activator.CreateInstance(_bhavPresenterType) as IBhavPresenter;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error has occured when creating the {nameof(IBhavPresenter)}:\n\n{ex}");
            }
            finally
            {
                if (presenterInstance == null)
                    presenterInstance = new BhavInstFlowPresenter();
            }
            Setup(presenterInstance, OnChildSelectedIndexChanged);
        }
        void SwitchPresentationMode()
        {
            int fooSelectedIndex = SelectedIndex;
            _bhavPresenterType = (_bhavPresenterType == typeof(BhavInstFlowPresenter)) ? typeof(BhavInstListControl) : typeof(BhavInstFlowPresenter);
            SetupPresenter();
            RefreshGUI();
            ((Control)Child).Focus();
            if (fooSelectedIndex < _currentWrapper.Count)
                SelectedIndex = fooSelectedIndex;            
            ((Control)Child).Invalidate();
        }

        private Bhav _currentWrapper;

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
        
        public event EventHandler SelectedInstChanged;

        void OnChildSelectedIndexChanged(object sender, EventArgs e) => SelectedInstChanged?.Invoke(sender, e);

        public PJSEBhavPresenter()
        {
            InitializeComponent();
        }        

        private IBhavPresenter Setup(IBhavPresenter Presenter, EventHandler OnSelectedIndexChanged)
        {
            if (!(Presenter is Control))
                throw new ArgumentException(nameof(IBhavPresenter) + " is only valid on Forms Control types.");
            Controls.Clear();
            Child = Presenter;
            Control presenterControl = (Control)Presenter;
            this.Controls.Add(presenterControl);            
            this.Controls.Add(SwitchButton);
            SwitchButton.BringToFront();
            presenterControl.Dock = DockStyle.Fill;
            Presenter.SelectedIndex = -1;
            Presenter.SelectedInstChanged += OnSelectedIndexChanged;            
            return Child;
        }

        public void UpdateGUI(Bhav Wrapper)
        {
            _currentWrapper = Wrapper;
            Child.UpdateGUI(Wrapper);
        }
        public void RefreshGUI() => UpdateGUI(_currentWrapper);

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
        protected override void OnInvalidated(InvalidateEventArgs e)
        {
            base.OnInvalidated(e);
            Child.Invalidate();
        }

        private void SwitchButton_Click(object sender, EventArgs e) => SwitchPresentationMode();
    }
}
