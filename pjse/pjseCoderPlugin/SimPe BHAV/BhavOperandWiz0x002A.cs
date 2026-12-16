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
using pjse.BHAV;
using SimPe.PackedFiles.Wrapper;
using System;
using System.Collections;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using static System.Net.Mime.MediaTypeNames;

namespace pjse.BhavOperandWizards.Wiz0x002A
{
    /// <summary>
    /// A wizard based on this document: https://modthesims.info/wiki.php?title=0x002A
    /// Bisquick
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
            public bool IsGUIDLiteralBoxEnabled => GUIDDataSource == GUIDDataSources.Literal;
            public string PlacementOption1Text
            {
                get
                {
                    switch (Placement)
                    {
                        case PlacementOptions.StackSlot:
                            return "Slot (Operand 9)";
                        case PlacementOptions.BelowLocal:
                        case PlacementOptions.My_LocalDirection:
                            return "Local Variable (Operand 6)";
                        default:
                            return null;
                    }
                }
            }
            public byte PlacementOption1Value { get; set; } = 0;
            public PlacementOptions Placement { get; set; } = PlacementOptions.MyFront;
            public CreationModes CreationMode { get; set; } = CreationModes.Normal;
            public bool FailIfNotEmpty { get; internal set; }
            public bool Temp0ToMain { get; internal set; }
            public bool MoveInNewSim { get; internal set; }
            public bool DesignCopyMaterials { get; internal set; }
        }
        readonly UIState _currentState;

        #region Form variables

        internal System.Windows.Forms.Panel pnWiz0x002A;
        private GroupBox groupBox1;
        private TextBox InstructionPreviewText;
        private GroupBox groupBox2;
        private GroupBox groupBox3;
        private GroupBox groupBox4;
        private CheckBox GUID_TempToken_Check;
        private CheckBox GUID_Temp0_Check;
        private CheckBox NeighborCheck;
        private TextBox GUIDBox;
        private Label label3;
        private ComboBox PlacementOptionsBox;
        private Label Where_option1Label;
        private NumericUpDown Where_UpDown;
        private CheckBox How_DesCopy_Check;
        private CheckBox How_MoveIn_Check;
        private CheckBox How_Temp0_Check;
        private CheckBox Where_FailBox;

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

            previewInst = null;
        }

        private void InvalidateInstructionPreview() => InstructionPreviewText.Text = ((BhavWiz)previewInst).LongName;
        private void InvalidateGUIDSourceVisual(UIState displayState)
        {
            GUIDBox.Enabled = displayState.GUIDDataSource == GUIDDataSources.Literal;
            int caret = -1;
            if (GUIDBox.Focused)
                caret = GUIDBox.SelectionStart;
            GUIDBox.Text = displayState.UserObjGUID.HasValue ? ("0x" + displayState.UserObjGUID.Value.ToString("X")) : "0x0";
            if (caret != -1)
                GUIDBox.SelectionStart = caret;

            NeighborCheck.Checked = displayState.GUIDDataSource == GUIDDataSources.FromNID;
            GUID_Temp0_Check.Checked = displayState.GUIDDataSource == GUIDDataSources.FromTempVariable;
            GUID_TempToken_Check.Checked = displayState.GUIDDataSource == GUIDDataSources.FromTempToken;
        }
        private void InvalidatePlacementVisual(UIState displayState)
        {
            if (PlacementOptionsBox.DataSource == null)
                PlacementOptionsBox.DataSource = CreatePlacementDescriptions;
            PlacementOptionsBox.SelectedIndex = (int)displayState.Placement;
            Where_FailBox.Checked = displayState.FailIfNotEmpty;
            if (!string.IsNullOrEmpty(displayState.PlacementOption1Text))
            {
                Where_option1Label.Visible = Where_UpDown.Visible = true;
                Where_option1Label.Text = displayState.PlacementOption1Text;
                Where_UpDown.Maximum = byte.MaxValue;
                Where_UpDown.Minimum = byte.MinValue;
                Where_UpDown.Value = displayState.PlacementOption1Value;                
            }
            else            
                Where_option1Label.Visible = Where_UpDown.Visible = false;            
        }

        bool Refreshing = false;
        private void InvalidateAllStateControls()
        {
            UIState displayState = _currentState;

            Refreshing = true;
            Enabled = false;
            try
            {
                //PREVIEW
                InvalidateInstructionPreview();

                //WHAT -- Object GUID selection
                InvalidateGUIDSourceVisual(displayState);

                //WHERE -- Placement Args and Option
                InvalidatePlacementVisual(displayState);

                // HOW
                How_Temp0_Check.Checked = displayState.Temp0ToMain;
                How_MoveIn_Check.Checked = displayState.MoveInNewSim;
                How_DesCopy_Check.Checked = displayState.DesignCopyMaterials;
            }
            finally
            {
                Refreshing = false;
                Enabled = true;
            }
        }
        private void SubmitStateControls()
        {
            if (Refreshing) return;

            UIState displayState = _currentState;

            // WHAT -- Object GUID selection
            displayState.GUIDDataSource = GUIDDataSources.Literal;
            if (NeighborCheck.Checked)
                displayState.GUIDDataSource = GUIDDataSources.FromNID;
            else if (GUID_Temp0_Check.Checked)
                displayState.GUIDDataSource = GUIDDataSources.FromTempVariable;
            else if (GUID_TempToken_Check.Checked)
                displayState.GUIDDataSource = GUIDDataSources.FromTempToken;

            GUIDBox.ForeColor = Color.Black;
            if (GUIDBox.Enabled)
            {
                string hexText = GUIDBox.Text.Trim();
                if (hexText.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                    hexText = hexText.Substring(2);

                if (uint.TryParse(hexText, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint parsedGuid))
                {
                    displayState.UserObjGUID = parsedGuid;                    
                }
                else
                    GUIDBox.ForeColor = Color.Red;                
            }
            Refreshing = true;
            InvalidateGUIDSourceVisual(displayState);
            Refreshing = false;

            // WHERE -- Placement Args and Option
            if (PlacementOptionsBox.SelectedIndex >= 0)
                displayState.Placement = (PlacementOptions)PlacementOptionsBox.SelectedIndex; // match enum type
            displayState.FailIfNotEmpty = Where_FailBox.Checked;
            if (Where_UpDown.Visible)
                displayState.PlacementOption1Value = (byte)Math.Max(Math.Min(Where_UpDown.Value, byte.MaxValue),0);

            Refreshing = true;
            InvalidatePlacementVisual(displayState);
            Refreshing = false;

            // HOW
            displayState.Temp0ToMain = How_Temp0_Check.Checked;
            displayState.MoveInNewSim = How_MoveIn_Check.Checked;
            displayState.DesignCopyMaterials = How_DesCopy_Check.Checked;

            UpdateInstruction(displayState, previewInst);
            InvalidateInstructionPreview();
        }

        /// <summary>
        /// The instruction data copy that we're manipulating just in the context of this panel
        /// </summary>
        private Instruction previewInst = null;

        #region iBhavOperandWizForm
        public Panel WizPanel { get { return this.pnWiz0x002A; } }        

        public void Execute(Instruction inst)
        {
            this.previewInst = inst.Clone();

            //SET UI STATE
            bool isSet(byte b, int Index) => (b & (1 << Index)) != 0;

            //operand 0-3
            uint obj_guid =  ((uint)inst.Operands[3] << 24) |
                             ((uint)inst.Operands[2] << 16) |
                             ((uint)inst.Operands[1] << 8) |
                             inst.Operands[0];

            //operand 4
            PlacementOptions placement = (PlacementOptions)inst.Operands[4];
            //operand 5 bits 0,1
            CreationModes createMode = (CreationModes)((inst.Operands[5] >> 0) & 0b_11);
            //operand 5 bit 3 - is stack object neighbor
            bool isNeighbor = isSet(inst.Operands[5], 2);
            //operand 5 bit 4 - fail if not empty
            bool failIfNotEmpty = isSet(inst.Operands[5], 3);
            //operand 5 bit 5 - pass temp0 to main
            bool temp0tomain = isSet(inst.Operands[5], 4);
            //operand 5 bit 7 - use temp token
            bool useTempTokenGUID = isSet(inst.Operands[5], 6);
            //operand 5 bit 8 - use temp variable
            bool useTempVariableGUID = isSet(inst.Operands[5], 7);
            //operand 6 - createPlace local
            byte createPlace_08_09_LocalVariable = inst.Operands[6];
            //operand 9 - stack object slot
            byte createPlace_04_Slot = inst.Reserved1[1];
            //10 - bit 1	Controls "move in a new Sim"
            bool MoveInANewSim = isSet(inst.Reserved1[2],1);
            //10 - bit 2  Controls "copying design mode materials from object in Temp 5"
            bool DesignCopy = isSet(inst.Reserved1[2], 2);

            //Update UI State
            _currentState.GUIDDataSource = GUIDDataSources.Literal;
            if (isNeighbor)
                _currentState.GUIDDataSource = GUIDDataSources.FromNID;
            else if (useTempTokenGUID)
                _currentState.GUIDDataSource = GUIDDataSources.FromTempToken;
            else if (useTempVariableGUID)
                _currentState.GUIDDataSource = GUIDDataSources.FromTempVariable;
            _currentState.UserObjGUID = obj_guid;
            _currentState.CreationMode = createMode;
            _currentState.Placement = placement;
            _currentState.FailIfNotEmpty = failIfNotEmpty;
            _currentState.PlacementOption1Value = (placement == PlacementOptions.BelowLocal || placement == PlacementOptions.My_LocalDirection) ? createPlace_08_09_LocalVariable :
                                                  (placement == PlacementOptions.StackSlot) ? createPlace_04_Slot : (byte)0;
            _currentState.Temp0ToMain = temp0tomain;
            _currentState.MoveInNewSim = MoveInANewSim;
            _currentState.DesignCopyMaterials = DesignCopy;

            InvalidateAllStateControls();
        }

        private static bool UpdateInstruction(UIState DataSource, Instruction Instruction)
        {
            Instruction inst = Instruction;
            UIState _currentState = DataSource;

            if (inst != null && _currentState != null)
            {
                wrappedByteArray ops1 = inst.Operands;
                wrappedByteArray ops2 = inst.Reserved1;

                byte SetBit(byte b, int index, bool value) => value ? (byte)(b | (1 << index)) : (byte)(b & ~(1 << index));

                byte SetTwoBits(byte b, int startBit, int value)
                {
                    int mask = 0b_11 << startBit;
                    return (byte)((b & ~mask) | ((value & 0b_11) << startBit));
                }

                // Operand 0-3 (little-endian uint: Operands[0] = LSB, Operands[3] = MSB)
                if (_currentState.UserObjGUID.HasValue)
                {
                    uint obj_guid = _currentState.UserObjGUID.Value;
                    ops1[0] = (byte)(obj_guid & 0xFF);
                    ops1[1] = (byte)((obj_guid >> 8) & 0xFF);
                    ops1[2] = (byte)((obj_guid >> 16) & 0xFF);
                    ops1[3] = (byte)((obj_guid >> 24) & 0xFF);
                }

                // Operand 4
                ops1[4] = (byte)_currentState.Placement;

                // Operand 5 bitfields
                byte op5 = ops1[5];
                op5 = SetTwoBits(op5, 0, (int)_currentState.CreationMode);
                //isNeighbor
                op5 = SetBit(op5, 2, _currentState.GUIDDataSource == GUIDDataSources.FromNID);
                //failIfNotEmpty
                op5 = SetBit(op5, 3, _currentState.FailIfNotEmpty);
                //temp0 to main
                op5 = SetBit(op5, 4, _currentState.Temp0ToMain);
                //temp token guid
                op5 = SetBit(op5, 6, _currentState.GUIDDataSource == GUIDDataSources.FromTempToken);
                //temp variable guid
                op5 = SetBit(op5, 7, _currentState.GUIDDataSource == GUIDDataSources.FromTempVariable);
                ops1[5] = op5;

                // Operand 6
                ops1[6] = (_currentState.Placement == PlacementOptions.BelowLocal || _currentState.Placement == PlacementOptions.My_LocalDirection) ? _currentState.PlacementOption1Value : (byte)0;

                // Operand 9
                ops2[1] = (_currentState.Placement == PlacementOptions.StackSlot) ? _currentState.PlacementOption1Value : (byte)0;

                // Reserved1[2]
                byte r1_2 = ops2[2];
                r1_2 = SetBit(r1_2, 0, _currentState.MoveInNewSim);
                r1_2 = SetBit(r1_2, 1, _currentState.DesignCopyMaterials);
                inst.Reserved1[2] = r1_2;
                return true;
            }
            return false;
        }

        public Instruction Write(Instruction inst)
        {
            //ensure the UI is synced with the data source
            SubmitStateControls();
            //update the instruction using the data source
            UpdateInstruction(_currentState, inst);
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
            System.Windows.Forms.Label label4;
            System.Windows.Forms.Label label5;
            System.Windows.Forms.Label label6;
            System.Windows.Forms.Label label7;
            this.pnWiz0x002A = new System.Windows.Forms.Panel();
            this.groupBox4 = new System.Windows.Forms.GroupBox();
            this.How_DesCopy_Check = new System.Windows.Forms.CheckBox();
            this.How_MoveIn_Check = new System.Windows.Forms.CheckBox();
            this.How_Temp0_Check = new System.Windows.Forms.CheckBox();
            this.groupBox3 = new System.Windows.Forms.GroupBox();
            this.Where_FailBox = new System.Windows.Forms.CheckBox();
            this.Where_UpDown = new System.Windows.Forms.NumericUpDown();
            this.Where_option1Label = new System.Windows.Forms.Label();
            this.PlacementOptionsBox = new System.Windows.Forms.ComboBox();
            this.label3 = new System.Windows.Forms.Label();
            this.groupBox2 = new System.Windows.Forms.GroupBox();
            this.GUID_TempToken_Check = new System.Windows.Forms.CheckBox();
            this.GUID_Temp0_Check = new System.Windows.Forms.CheckBox();
            this.NeighborCheck = new System.Windows.Forms.CheckBox();
            this.GUIDBox = new System.Windows.Forms.TextBox();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.InstructionPreviewText = new System.Windows.Forms.TextBox();
            label1 = new System.Windows.Forms.Label();
            label2 = new System.Windows.Forms.Label();
            label4 = new System.Windows.Forms.Label();
            label5 = new System.Windows.Forms.Label();
            label6 = new System.Windows.Forms.Label();
            label7 = new System.Windows.Forms.Label();
            this.pnWiz0x002A.SuspendLayout();
            this.groupBox4.SuspendLayout();
            this.groupBox3.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.Where_UpDown)).BeginInit();
            this.groupBox2.SuspendLayout();
            this.groupBox1.SuspendLayout();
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
            // label4
            // 
            resources.ApplyResources(label4, "label4");
            label4.Name = "label4";
            // 
            // label5
            // 
            resources.ApplyResources(label5, "label5");
            label5.Name = "label5";
            // 
            // label6
            // 
            resources.ApplyResources(label6, "label6");
            label6.Name = "label6";
            // 
            // label7
            // 
            resources.ApplyResources(label7, "label7");
            label7.Name = "label7";
            // 
            // pnWiz0x002A
            // 
            this.pnWiz0x002A.Controls.Add(this.groupBox4);
            this.pnWiz0x002A.Controls.Add(this.groupBox3);
            this.pnWiz0x002A.Controls.Add(this.groupBox2);
            this.pnWiz0x002A.Controls.Add(this.groupBox1);
            this.pnWiz0x002A.Controls.Add(label2);
            this.pnWiz0x002A.Controls.Add(label1);
            resources.ApplyResources(this.pnWiz0x002A, "pnWiz0x002A");
            this.pnWiz0x002A.Name = "pnWiz0x002A";
            // 
            // groupBox4
            // 
            resources.ApplyResources(this.groupBox4, "groupBox4");
            this.groupBox4.Controls.Add(this.How_DesCopy_Check);
            this.groupBox4.Controls.Add(this.How_MoveIn_Check);
            this.groupBox4.Controls.Add(this.How_Temp0_Check);
            this.groupBox4.Name = "groupBox4";
            this.groupBox4.TabStop = false;
            // 
            // How_DesCopy_Check
            // 
            resources.ApplyResources(this.How_DesCopy_Check, "How_DesCopy_Check");
            this.How_DesCopy_Check.BackColor = System.Drawing.Color.Transparent;
            this.How_DesCopy_Check.Name = "How_DesCopy_Check";
            this.How_DesCopy_Check.UseVisualStyleBackColor = false;
            this.How_DesCopy_Check.CheckedChanged += new System.EventHandler(this.StateControlChanged);
            // 
            // How_MoveIn_Check
            // 
            resources.ApplyResources(this.How_MoveIn_Check, "How_MoveIn_Check");
            this.How_MoveIn_Check.Name = "How_MoveIn_Check";
            this.How_MoveIn_Check.UseVisualStyleBackColor = true;
            this.How_MoveIn_Check.CheckedChanged += new System.EventHandler(this.StateControlChanged);
            // 
            // How_Temp0_Check
            // 
            resources.ApplyResources(this.How_Temp0_Check, "How_Temp0_Check");
            this.How_Temp0_Check.Name = "How_Temp0_Check";
            this.How_Temp0_Check.UseVisualStyleBackColor = true;
            this.How_Temp0_Check.CheckedChanged += new System.EventHandler(this.StateControlChanged);
            // 
            // groupBox3
            // 
            resources.ApplyResources(this.groupBox3, "groupBox3");
            this.groupBox3.Controls.Add(this.Where_FailBox);
            this.groupBox3.Controls.Add(this.Where_UpDown);
            this.groupBox3.Controls.Add(this.Where_option1Label);
            this.groupBox3.Controls.Add(this.PlacementOptionsBox);
            this.groupBox3.Controls.Add(this.label3);
            this.groupBox3.Name = "groupBox3";
            this.groupBox3.TabStop = false;
            // 
            // Where_FailBox
            // 
            resources.ApplyResources(this.Where_FailBox, "Where_FailBox");
            this.Where_FailBox.Name = "Where_FailBox";
            this.Where_FailBox.UseVisualStyleBackColor = true;
            this.Where_FailBox.CheckedChanged += new System.EventHandler(this.StateControlChanged);
            // 
            // Where_UpDown
            // 
            resources.ApplyResources(this.Where_UpDown, "Where_UpDown");
            this.Where_UpDown.Name = "Where_UpDown";
            this.Where_UpDown.ValueChanged += new System.EventHandler(this.StateControlChanged);
            // 
            // Where_option1Label
            // 
            resources.ApplyResources(this.Where_option1Label, "Where_option1Label");
            this.Where_option1Label.Name = "Where_option1Label";
            // 
            // PlacementOptionsBox
            // 
            resources.ApplyResources(this.PlacementOptionsBox, "PlacementOptionsBox");
            this.PlacementOptionsBox.FormattingEnabled = true;
            this.PlacementOptionsBox.Name = "PlacementOptionsBox";
            this.PlacementOptionsBox.SelectedIndexChanged += new System.EventHandler(this.StateControlChanged);
            // 
            // label3
            // 
            resources.ApplyResources(this.label3, "label3");
            this.label3.Name = "label3";
            // 
            // groupBox2
            // 
            resources.ApplyResources(this.groupBox2, "groupBox2");
            this.groupBox2.Controls.Add(label7);
            this.groupBox2.Controls.Add(label6);
            this.groupBox2.Controls.Add(label5);
            this.groupBox2.Controls.Add(this.GUID_TempToken_Check);
            this.groupBox2.Controls.Add(this.GUID_Temp0_Check);
            this.groupBox2.Controls.Add(this.NeighborCheck);
            this.groupBox2.Controls.Add(this.GUIDBox);
            this.groupBox2.Controls.Add(label4);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.TabStop = false;
            // 
            // GUID_TempToken_Check
            // 
            resources.ApplyResources(this.GUID_TempToken_Check, "GUID_TempToken_Check");
            this.GUID_TempToken_Check.Name = "GUID_TempToken_Check";
            this.GUID_TempToken_Check.UseVisualStyleBackColor = true;
            this.GUID_TempToken_Check.CheckedChanged += new System.EventHandler(this.StateControlChanged);
            // 
            // GUID_Temp0_Check
            // 
            resources.ApplyResources(this.GUID_Temp0_Check, "GUID_Temp0_Check");
            this.GUID_Temp0_Check.Name = "GUID_Temp0_Check";
            this.GUID_Temp0_Check.UseVisualStyleBackColor = true;
            this.GUID_Temp0_Check.CheckedChanged += new System.EventHandler(this.StateControlChanged);
            // 
            // NeighborCheck
            // 
            resources.ApplyResources(this.NeighborCheck, "NeighborCheck");
            this.NeighborCheck.BackColor = System.Drawing.Color.Transparent;
            this.NeighborCheck.Name = "NeighborCheck";
            this.NeighborCheck.UseVisualStyleBackColor = false;
            this.NeighborCheck.CheckedChanged += new System.EventHandler(this.StateControlChanged);
            // 
            // GUIDBox
            // 
            resources.ApplyResources(this.GUIDBox, "GUIDBox");
            this.GUIDBox.Name = "GUIDBox";
            this.GUIDBox.TextChanged += new System.EventHandler(this.StateControlChanged);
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
            // UI
            // 
            resources.ApplyResources(this, "$this");
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.pnWiz0x002A);
            this.Name = "UI";
            this.pnWiz0x002A.ResumeLayout(false);
            this.pnWiz0x002A.PerformLayout();
            this.groupBox4.ResumeLayout(false);
            this.groupBox4.PerformLayout();
            this.groupBox3.ResumeLayout(false);
            this.groupBox3.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.Where_UpDown)).EndInit();
            this.groupBox2.ResumeLayout(false);
            this.groupBox2.PerformLayout();
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.ResumeLayout(false);

        }
        #endregion

        private void StateControlChanged(object sender, EventArgs e) => SubmitStateControls();         
    }
}

namespace pjse.BhavOperandWizards
{
	public class BhavOperandWiz0x002A : pjse.ABhavOperandWiz
	{
		public BhavOperandWiz0x002A(Instruction i) : base(i) { myForm = new Wiz0x002A.UI(); }

		#region IDisposable Members
		public override void Dispose()
		{
			if (myForm != null) myForm = null;
		}
		#endregion

	}

}
