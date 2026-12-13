/***************************************************************************
 *   Copyright (C) 2007 by Peter L Jones                                   *
 *   pljones@users.sf.net                                                  *
 *   Copyright (C) 2005 by Ambertation                                     *
 *   quaxi@ambertation.de                                                  *
 *                                                                         *
 *   This program is free software; you can redistribute it and/or modify  *
 *   it under the terms of the GNU General Public License as published by  *
 *   the Free Software Foundation; either version 2 of the License, or     *
 *   (at your option) any later version.                                   *
 *                                                                         *
 *   This program is distributed in the hope that it will be useful,       *
 *   but WITHOUT ANY WARRANTY; without even the implied warranty of        *
 *   MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the         *
 *   GNU General Public License for more details.                          *
 *                                                                         *
 *   You should have received a copy of the GNU General Public License     *
 *   along with this program; if not, write to the                         *
 *   Free Software Foundation, Inc.,                                       *
 *   59 Temple Place - Suite 330, Boston, MA  02111-1307, USA.             *
 ***************************************************************************/
using SimPe.PackedFiles.Wrapper;
using System;
using System.Collections;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using static System.Net.Mime.MediaTypeNames;

namespace pjse.BhavOperandWizards.Wiz0x002A
{
	/// <summary>
	/// Zusammenfassung für BhavInstruction.
	/// </summary>
    internal class UI : System.Windows.Forms.Form, iBhavOperandWizForm
    {
        string[] CreatePlacementDescriptions =
        {
            "00: in front of Me",
            "01: on top of Me",
            "02: in My hand",
            "03: in front of Stack Object",
            "04: in Stack Object's slot 0x0000 (see Operand 9) then make created object the Stack Object",
            "05: underneath Me (walk-over-able objects only)",
            "06: out of world (created object becomes Stack Object)",
            "07: below object in Param 0",
            "08: below object in Local Variable (see Operand 6)",
            "09: next to Me in direction of object in Local Variable (see Operand 6)",
            "0A: in user-defined slot of object in temp 0",
        };
        enum PlacementOptions
        {
            MyFront = 00,
            MyTop = 01,
            MyHand = 02,
            StackFront = 03,
            StackSlot = 04,
            MyUnder = 05,
            OutOfWorld = 06,
            BelowParam0 = 07,
            BelowLocal = 08,
            My_LocalDirection = 09,
            UserDefinedSlotTemp0 = 0x0A
        }
        enum GUIDDataSources
        {
            Literal,
            FromNID,
            FromTempToken,
            FromTempVariable
        }
        enum CreationModes
        {
            Normal = 0x00,
            DontDuplicate = 0x01,
            MyIDInParam0 = 0x02,
            Invalid = 0x03
        }

        class UIState
        {
            private uint? _guid = 0;

            public GUIDDataSources GUIDDataSource { get; set; } = GUIDDataSources.Literal;
            public uint? UserObjGUID { get => GUIDDataSource == GUIDDataSources.Literal ? _guid : null; set => _guid = value; }
            public bool IsGUIDLiteralBoxVisible => GUIDDataSource == GUIDDataSources.Literal;
            public PlacementOptions Placement { get; set; } = PlacementOptions.MyFront;
            public CreationModes CreationMode { get; set; } = CreationModes.Normal;
        }
        readonly UIState _currentState;

        #region Form variables

        internal System.Windows.Forms.Panel pnWiz0x002A;
        private GroupBox groupBox1;
        private Label InstructionPreviewText;
        private GroupBox groupBox2;
        private GroupBox groupBox3;
        private GroupBox groupBox4;
        private CheckBox GUID_TempToken_Check;
        private CheckBox GUID_Temp0_Check;
        private CheckBox NeighborCheck;
        private TextBox GUIDBox;
        private Label label4;
        private Label label3;
        private ComboBox PlacementOptionsBox;

        /// <summary>
        /// Erforderliche Designervariable.
        /// </summary>
        private System.ComponentModel.Container components = null;
        #endregion

        public UI()
        {
            //
            // Erforderlich für die Windows Form-Designerunterstützung
            //
            InitializeComponent();
            _currentState = new UIState();
        }

        /// <summary>
        /// Die verwendeten Ressourcen bereinigen.
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (components != null)
                {
                    components.Dispose();
                }
            }
            base.Dispose(disposing);

            inst = null;
        }

        bool Refreshing = false;
        private void InvalidateStateControls()
        {
            UIState displayState = _currentState;

            Refreshing = true;
            try
            {
                //RESET
                GUIDBox.Enabled = false;
                GUIDBox.Text = "";

                PlacementOptionsBox.DataSource = CreatePlacementDescriptions;
                PlacementOptionsBox.SelectedIndex = (int)displayState.Placement;

                if (displayState.IsGUIDLiteralBoxVisible)
                    GUIDBox.Text = "0x" + ((displayState.UserObjGUID ?? (displayState.UserObjGUID = 0))?.ToString("X") ?? "0");
            }
            finally
            {
                Refreshing = false;
            }
        }

        private Instruction inst = null;

        #region iBhavOperandWizForm
        public Panel WizPanel { get { return this.pnWiz0x002A; } }        

        public void Execute(Instruction inst)
        {
            this.inst = inst;

            InvalidateStateControls();
        }

        public Instruction Write(Instruction inst)
        {
            if (inst != null)
            {
                wrappedByteArray ops1 = inst.Operands;
                wrappedByteArray ops2 = inst.Reserved1;
            }
            return inst;
        }

        #endregion

        #region Vom Windows Form-Designer generierter Code
        /// <summary>
        /// Erforderliche Methode für die Designerunterstützung.
        /// Der Inhalt der Methode darf nicht mit dem Code-Editor geändert werden.
        /// </summary>
        private void InitializeComponent()
        {
            System.Windows.Forms.Label label1;
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(UI));
            System.Windows.Forms.Label label2;
            this.pnWiz0x002A = new System.Windows.Forms.Panel();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.InstructionPreviewText = new System.Windows.Forms.Label();
            this.groupBox2 = new System.Windows.Forms.GroupBox();
            this.GUID_TempToken_Check = new System.Windows.Forms.CheckBox();
            this.GUID_Temp0_Check = new System.Windows.Forms.CheckBox();
            this.NeighborCheck = new System.Windows.Forms.CheckBox();
            this.GUIDBox = new System.Windows.Forms.TextBox();
            this.label4 = new System.Windows.Forms.Label();
            this.groupBox3 = new System.Windows.Forms.GroupBox();
            this.PlacementOptionsBox = new System.Windows.Forms.ComboBox();
            this.label3 = new System.Windows.Forms.Label();
            this.groupBox4 = new System.Windows.Forms.GroupBox();
            label1 = new System.Windows.Forms.Label();
            label2 = new System.Windows.Forms.Label();
            this.groupBox1.SuspendLayout();
            this.groupBox2.SuspendLayout();
            this.groupBox3.SuspendLayout();
            this.SuspendLayout();
            // 
            // label1
            // 
            resources.ApplyResources(label1, "label1");
            label1.Name = "label1";
            // 
            // label2
            // 
            resources.ApplyResources(label2, "label2");
            label2.Name = "label2";
            // 
            // pnWiz0x002A
            // 
            resources.ApplyResources(this.pnWiz0x002A, "pnWiz0x002A");
            this.pnWiz0x002A.Name = "pnWiz0x002A";
            // 
            // groupBox1
            // 
            resources.ApplyResources(this.groupBox1, "groupBox1");
            this.groupBox1.Controls.Add(this.InstructionPreviewText);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.TabStop = false;
            // 
            // InstructionPreviewText
            // 
            resources.ApplyResources(this.InstructionPreviewText, "InstructionPreviewText");
            this.InstructionPreviewText.Name = "InstructionPreviewText";
            // 
            // groupBox2
            // 
            this.groupBox2.Controls.Add(this.GUID_TempToken_Check);
            this.groupBox2.Controls.Add(this.GUID_Temp0_Check);
            this.groupBox2.Controls.Add(this.NeighborCheck);
            this.groupBox2.Controls.Add(this.GUIDBox);
            this.groupBox2.Controls.Add(this.label4);
            resources.ApplyResources(this.groupBox2, "groupBox2");
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.TabStop = false;
            // 
            // GUID_TempToken_Check
            // 
            resources.ApplyResources(this.GUID_TempToken_Check, "GUID_TempToken_Check");
            this.GUID_TempToken_Check.Name = "GUID_TempToken_Check";
            this.GUID_TempToken_Check.UseVisualStyleBackColor = true;
            // 
            // GUID_Temp0_Check
            // 
            resources.ApplyResources(this.GUID_Temp0_Check, "GUID_Temp0_Check");
            this.GUID_Temp0_Check.Name = "GUID_Temp0_Check";
            this.GUID_Temp0_Check.UseVisualStyleBackColor = true;
            // 
            // NeighborCheck
            // 
            resources.ApplyResources(this.NeighborCheck, "NeighborCheck");
            this.NeighborCheck.Name = "NeighborCheck";
            this.NeighborCheck.UseVisualStyleBackColor = true;
            // 
            // GUIDBox
            // 
            resources.ApplyResources(this.GUIDBox, "GUIDBox");
            this.GUIDBox.Name = "GUIDBox";
            // 
            // label4
            // 
            resources.ApplyResources(this.label4, "label4");
            this.label4.Name = "label4";
            // 
            // groupBox3
            // 
            this.groupBox3.Controls.Add(this.PlacementOptionsBox);
            this.groupBox3.Controls.Add(this.label3);
            resources.ApplyResources(this.groupBox3, "groupBox3");
            this.groupBox3.Name = "groupBox3";
            this.groupBox3.TabStop = false;
            // 
            // PlacementOptionsBox
            // 
            this.PlacementOptionsBox.FormattingEnabled = true;
            resources.ApplyResources(this.PlacementOptionsBox, "PlacementOptionsBox");
            this.PlacementOptionsBox.Name = "PlacementOptionsBox";
            // 
            // label3
            // 
            resources.ApplyResources(this.label3, "label3");
            this.label3.Name = "label3";
            // 
            // groupBox4
            // 
            resources.ApplyResources(this.groupBox4, "groupBox4");
            this.groupBox4.Name = "groupBox4";
            this.groupBox4.TabStop = false;
            // 
            // UI
            // 
            resources.ApplyResources(this, "$this");
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.groupBox4);
            this.Controls.Add(this.groupBox3);
            this.Controls.Add(this.groupBox2);
            this.Controls.Add(this.groupBox1);
            this.Controls.Add(label2);
            this.Controls.Add(label1);
            this.Controls.Add(this.pnWiz0x002A);
            this.Name = "UI";
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.groupBox2.ResumeLayout(false);
            this.groupBox2.PerformLayout();
            this.groupBox3.ResumeLayout(false);
            this.groupBox3.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }
        #endregion

    }
}

namespace pjse.BhavOperandWizards
{
	public class BhavOperandWiz0x002A : pjse.ABhavOperandWiz
	{
		public BhavOperandWiz0x002A(Instruction i) : base(i) { myForm = new Wiz0x0076.UI(); }

		#region IDisposable Members
		public override void Dispose()
		{
			if (myForm != null) myForm = null;
		}
		#endregion

	}

}
