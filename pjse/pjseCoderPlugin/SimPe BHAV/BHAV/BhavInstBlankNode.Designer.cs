namespace pjse.BHAV
{
    partial class BhavInstBlankNode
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

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.ContentBox = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // ContentBox
            // 
            this.ContentBox.Location = new System.Drawing.Point(0, 0);
            this.ContentBox.Name = "ContentBox";
            this.ContentBox.Size = new System.Drawing.Size(180, 70);
            this.ContentBox.TabIndex = 0;
            this.ContentBox.Text = "Content";
            this.ContentBox.TextAlign = System.Drawing.ContentAlignment.TopLeft;
            this.ContentBox.UseVisualStyleBackColor = true;
            // 
            // BhavInstBlankNode
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.ContentBox);
            this.Name = "BhavInstBlankNode";
            this.Size = new System.Drawing.Size(180, 70);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Button ContentBox;
    }
}
