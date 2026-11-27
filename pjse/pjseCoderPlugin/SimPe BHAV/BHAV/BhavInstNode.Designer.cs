namespace pjse.BHAV
{
    partial class BhavInstNode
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
            this.TitleBox = new System.Windows.Forms.Button();
            this.TrueButton = new System.Windows.Forms.Button();
            this.FalseButton = new System.Windows.Forms.Button();
            this.CommentBox = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // TitleBox
            // 
            this.TitleBox.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.TitleBox.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(191)))), ((int)(((byte)(205)))), ((int)(((byte)(219)))));
            this.TitleBox.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.TitleBox.Location = new System.Drawing.Point(0, 0);
            this.TitleBox.Name = "TitleBox";
            this.TitleBox.Size = new System.Drawing.Size(185, 53);
            this.TitleBox.TabIndex = 1;
            this.TitleBox.Text = "TitleBox";
            this.TitleBox.TextAlign = System.Drawing.ContentAlignment.TopCenter;
            this.TitleBox.UseVisualStyleBackColor = false;
            // 
            // TrueButton
            // 
            this.TrueButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.TrueButton.BackColor = System.Drawing.Color.Green;
            this.TrueButton.ForeColor = System.Drawing.Color.White;
            this.TrueButton.Location = new System.Drawing.Point(0, 52);
            this.TrueButton.Name = "TrueButton";
            this.TrueButton.Size = new System.Drawing.Size(100, 23);
            this.TrueButton.TabIndex = 2;
            this.TrueButton.Text = "T";
            this.TrueButton.UseVisualStyleBackColor = false;
            // 
            // FalseButton
            // 
            this.FalseButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.FalseButton.BackColor = System.Drawing.Color.Red;
            this.FalseButton.ForeColor = System.Drawing.Color.White;
            this.FalseButton.Location = new System.Drawing.Point(100, 52);
            this.FalseButton.Name = "FalseButton";
            this.FalseButton.Size = new System.Drawing.Size(100, 23);
            this.FalseButton.TabIndex = 3;
            this.FalseButton.Text = "F";
            this.FalseButton.UseVisualStyleBackColor = false;
            // 
            // CommentBox
            // 
            this.CommentBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.CommentBox.BackColor = System.Drawing.Color.CornflowerBlue;
            this.CommentBox.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.CommentBox.ForeColor = System.Drawing.Color.White;
            this.CommentBox.Location = new System.Drawing.Point(185, 0);
            this.CommentBox.Name = "CommentBox";
            this.CommentBox.Size = new System.Drawing.Size(15, 53);
            this.CommentBox.TabIndex = 4;
            this.CommentBox.TextAlign = System.Drawing.ContentAlignment.TopCenter;
            this.CommentBox.UseVisualStyleBackColor = false;
            // 
            // BhavInstNode
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.CommentBox);
            this.Controls.Add(this.FalseButton);
            this.Controls.Add(this.TrueButton);
            this.Controls.Add(this.TitleBox);
            this.Name = "BhavInstNode";
            this.Size = new System.Drawing.Size(200, 75);
            this.ResumeLayout(false);

        }

        #endregion
        private System.Windows.Forms.Button TitleBox;
        private System.Windows.Forms.Button TrueButton;
        private System.Windows.Forms.Button FalseButton;
        private System.Windows.Forms.Button CommentBox;
    }
}
