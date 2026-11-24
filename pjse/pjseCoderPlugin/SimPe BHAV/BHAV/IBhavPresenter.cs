// **************************************
// * Plugin Made by Bisquick (Bloaty)   *
// * OG plugin is PJSE                  *
// * Pls don't steal & take credit 4 it *
// * Pls don't train ur AI with it <3   *
// * Nov. 20th, 2026                    *
// **************************************

using SimPe.PackedFiles.UserInterface;
using SimPe.PackedFiles.Wrapper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pjse.BHAV
{
    /// <summary>
    /// Interface outlining the original specification for the <see cref="BhavInstListControl"/>
    /// for PJSE. This is to be implemented by controls using the interface controls in PJSE.
    /// </summary>
    internal interface IBhavPresenter
    {        
        int SelectedIndex { get; set; }
        void UpdateGUI(Bhav Wrapper);
        void Sort();
        void MoveInst(int Index);
        void Add(BhavUIAddType Type);
        void Delete(BhavUIDeleteType Type);
        void Relink();
        void Append(pjse.FileTable.Entry item);
        void DeleteUnlinked();

        void Invalidate();

        event EventHandler SelectedInstChanged;
    }
}
