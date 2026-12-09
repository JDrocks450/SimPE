namespace pjOBJDTool
{
    partial class cOBJDBrowserWindow
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.lbItems = new System.Windows.Forms.ListView();
            this.columnHeader1 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.toolPage = new pjOBJDTool.cOBJDTool();
            this.SearchField = new System.Windows.Forms.TextBox();
            this.SearchButton = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // lbItems
            // 
            this.lbItems.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.columnHeader1});
            this.lbItems.Dock = System.Windows.Forms.DockStyle.Left;
            this.lbItems.HideSelection = false;
            this.lbItems.Location = new System.Drawing.Point(0, 0);
            this.lbItems.Name = "lbItems";
            this.lbItems.Size = new System.Drawing.Size(198, 449);
            this.lbItems.TabIndex = 0;
            this.lbItems.UseCompatibleStateImageBehavior = false;
            this.lbItems.View = System.Windows.Forms.View.Details;
            this.lbItems.VirtualMode = true;
            this.lbItems.SelectedIndexChanged += new System.EventHandler(this.lbItems_SelectedIndexChanged);
            // 
            // columnHeader1
            // 
            this.columnHeader1.Text = "OBJD";
            // 
            // toolPage
            // 
            this.toolPage.AutoSize = true;
            this.toolPage.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.toolPage.Dock = System.Windows.Forms.DockStyle.Fill;
            this.toolPage.Location = new System.Drawing.Point(198, 0);
            this.toolPage.Name = "toolPage";
            this.toolPage.Size = new System.Drawing.Size(729, 449);
            this.toolPage.TabIndex = 1;
            // 
            // SearchField
            // 
            this.SearchField.Location = new System.Drawing.Point(0, 0);
            this.SearchField.Name = "SearchField";
            this.SearchField.Size = new System.Drawing.Size(144, 20);
            this.SearchField.TabIndex = 2;
            // 
            // SearchButton
            // 
            this.SearchButton.Location = new System.Drawing.Point(143, 0);
            this.SearchButton.Name = "SearchButton";
            this.SearchButton.Size = new System.Drawing.Size(55, 23);
            this.SearchButton.TabIndex = 3;
            this.SearchButton.Text = "Search";
            this.SearchButton.UseVisualStyleBackColor = true;
            this.SearchButton.Click += new System.EventHandler(this.SearchButton_Click);
            // 
            // cOBJDBrowserWindow
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(927, 449);
            this.Controls.Add(this.SearchButton);
            this.Controls.Add(this.SearchField);
            this.Controls.Add(this.toolPage);
            this.Controls.Add(this.lbItems);
            this.Name = "cOBJDBrowserWindow";
            this.Text = "cOBJDBrowserWindow";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.cOBJDBrowserWindow_FormClosing);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.ListView lbItems;
        private cOBJDTool toolPage;
        private System.Windows.Forms.ColumnHeader columnHeader1;
        private System.Windows.Forms.TextBox SearchField;
        private System.Windows.Forms.Button SearchButton;
    }
}