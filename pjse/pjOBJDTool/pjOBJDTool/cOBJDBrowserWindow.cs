using Classless.Hasher;
using pjse;
using pjse.BhavOperandWizards;
using SimPe.Interfaces;
using SimPe.Interfaces.Files;
using SimPe.Interfaces.Plugin;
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
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace pjOBJDTool
{
    public partial class cOBJDBrowserWindow : Form, ITool
    {
        private class pfOBJDResult
        {
            public pfOBJDResult(IPackedFileDescriptor pFD, IPackageFile package, uint gUID, string Name, bool IsLead)
            {
                PFD = pFD;
                Package = package;
                GUID = gUID;
                this.Name = Name;
                this.IsLead = IsLead;
            }

            IPackedFileDescriptor PFD { get; }            
            IPackageFile Package { get; }
            public uint GUID { get; }
            public string Name { get; }
            public bool IsLead { get; }

            public pfOBJD Make()
            {
                pfOBJD pfo = new pfOBJD(GUID);
                pfo.ProcessData(PFD, Package);
                return pfo;
            }
        }

        private bool initialized => toolPage.Initialized;
        private bool changed => toolPage.Changed;

        private pjse.FileTable.Entry[] availableFiles;
        private Dictionary<int, pfOBJD> itemsCache = new Dictionary<int, pfOBJD>();

        public cOBJDBrowserWindow()
        {
            InitializeComponent();             
        }        

        private void InitializeForm()
        {            
            toolPage.InitializeForm();
            lbItems.Columns[0].Width = lbItems.Width;
        }

        private pfOBJD GetByIndex(int ItemIndex)
        {
            if (ItemIndex > availableFiles.Length)
                return null;

            uint guid = 0;
            if (!itemsCache.TryGetValue(ItemIndex, out pfOBJD objD))
            {
                FileTable.Entry item = availableFiles[ItemIndex];
                ExtObjd wrapper = item.Wrapper as SimPe.PackedFiles.Wrapper.ExtObjd;

                if (wrapper != null)
                { // attempt to speed it up using already present data
                    guid = wrapper?.Guid ?? 0;
                }

                objD = new pfOBJD(guid);
                objD.ProcessData(item.PFD, item.Package);
                itemsCache.Add(ItemIndex, objD);
                return objD;
            }
            else return objD;
        }
        bool autoSelect = true;
        private void SupplyOBJDEntry(object sender, RetrieveVirtualItemEventArgs e)
        {
            bool IsLead(pfOBJD data)
            {
                return (data[0x0a] == 0 || (data[0x0a] > 0 && (short)data[0x0b] < 0));
            }

            if (e.ItemIndex > availableFiles.Length)
                return;

            var objD = GetByIndex(e.ItemIndex);
            if (objD == null)
                return;
            
            e.Item = new ListViewItem((IsLead(objD) ? "** " : "   ") + $"[0x{objD.OBJD_GUID:X}]: {objD.Filename}");
            if (autoSelect)
            {
                autoSelect = false;
                lbItems.SelectedIndices.Add(e.ItemIndex);
            }
        }

        private void lbItems_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lbItems.SelectedIndices.Count <= 0)
                return;

            int itemIndex = lbItems.SelectedIndices[0];
            if (itemsCache.TryGetValue(itemIndex, out pfOBJD objD))
                toolPage.UpdateSelectedOBJD(objD);
        }

        #region ITool Members

        IToolResult ITool.ShowDialog(ref SimPe.Interfaces.Files.IPackedFileDescriptor pfd, ref SimPe.Interfaces.Files.IPackageFile package)
        {
            Application.OpenForms[0].Cursor = System.Windows.Forms.Cursors.AppStarting;

            //re-evaluate the amount of available files
            availableFiles = pjse.FileTable.GFT[SimPe.Data.MetaData.OBJD_FILE, pjse.FileTable.Source.Local];
            if (availableFiles.Any())
            {
                //initialize the toolpage
                if (!initialized)
                    InitializeForm();

                //allow the items to begin being supplied
                lbItems.RetrieveVirtualItem += SupplyOBJDEntry;
                lbItems.SearchForVirtualItem += ItemsSearch;
                lbItems.VirtualListSize = availableFiles.Length;

                this.ShowDialog();
            }
            else
                MessageBox.Show("There are not any available object entries to show you right now.");
            return new SimPe.Plugin.ToolResult(changed, false);
        }

        private void ItemsSearch(object sender, SearchForVirtualItemEventArgs e)
        {
            Func<KeyValuePair<int, pfOBJD>, bool> predicate = x => x.Value.Filename.Contains(e.Text) || x.Value.OBJD_GUID.ToString().Contains(e.Text) || ("0x" + x.Value.OBJD_GUID.ToString("X")).Contains(e.Text);
            SimPe.Wait.Start(availableFiles.Length);
            try
            {
                //**not as bad as it looks, because GetByIndex uses cached data
                for (int i = 0; i < availableFiles.Length; i++)
                {
                    SimPe.Wait.Progress = i;
                    var item = GetByIndex(i);
                    if (predicate(new KeyValuePair<int, pfOBJD>(i, item)))
                    {
                        e.Index = i;                        
                        return;
                    }
                }
            }
            finally
            {
                SimPe.Wait.Stop();
            }
            //**yeah... didn't find that one and loaded all this data now.
        }

        bool ITool.IsEnabled(SimPe.Interfaces.Files.IPackedFileDescriptor pfd, SimPe.Interfaces.Files.IPackageFile package)
        {
            return true;
        }

        #endregion

        #region IToolPlugin Members

        string IToolPlugin.ToString()
        {
            return L.Get("pjCOBJDTool");
        }

        #endregion

        private void cOBJDBrowserWindow_FormClosing(object sender, FormClosingEventArgs e) => toolPage.OnFormClosing(sender, e);

        private void SearchButton_Click(object sender, EventArgs e)
        {
            string query = SearchField.Text;
            if (string.IsNullOrWhiteSpace(query))
                return;

            //**SEARCH
            var lvi = lbItems.FindItemWithText(query);
            if (lvi != null)
            {
                lbItems.SelectedIndices.Clear();
                lbItems.SelectedIndices.Add(lvi.Index);
                lbItems.EnsureVisible(lvi.Index);
            }
        }
    }
}
