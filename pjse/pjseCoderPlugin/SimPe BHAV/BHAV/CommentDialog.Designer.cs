namespace pjse.BHAV
{
    partial class CommentDialog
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
            this.CommentContent = new System.Windows.Forms.TextBox();
            this.SubmitAction = new System.Windows.Forms.Button();
            this.DiscardAction = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // CommentContent
            // 
            this.CommentContent.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.CommentContent.Location = new System.Drawing.Point(0, 0);
            this.CommentContent.Multiline = true;
            this.CommentContent.Name = "CommentContent";
            this.CommentContent.Size = new System.Drawing.Size(159, 82);
            this.CommentContent.TabIndex = 0;
            // 
            // SubmitAction
            // 
            this.SubmitAction.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.SubmitAction.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.SubmitAction.Location = new System.Drawing.Point(107, 88);
            this.SubmitAction.Name = "SubmitAction";
            this.SubmitAction.Size = new System.Drawing.Size(40, 23);
            this.SubmitAction.TabIndex = 1;
            this.SubmitAction.Text = "OK";
            this.SubmitAction.UseVisualStyleBackColor = true;
            // 
            // DiscardAction
            // 
            this.DiscardAction.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.DiscardAction.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.DiscardAction.Location = new System.Drawing.Point(12, 88);
            this.DiscardAction.Name = "DiscardAction";
            this.DiscardAction.Size = new System.Drawing.Size(75, 23);
            this.DiscardAction.TabIndex = 2;
            this.DiscardAction.Text = "Discard";
            this.DiscardAction.UseVisualStyleBackColor = true;
            // 
            // CommentDialog
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(159, 121);
            this.Controls.Add(this.DiscardAction);
            this.Controls.Add(this.SubmitAction);
            this.Controls.Add(this.CommentContent);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.SizableToolWindow;
            this.MinimizeBox = false;
            this.MinimumSize = new System.Drawing.Size(100, 50);
            this.Name = "CommentDialog";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Comment";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.TextBox CommentContent;
        private System.Windows.Forms.Button SubmitAction;
        private System.Windows.Forms.Button DiscardAction;
    }
}