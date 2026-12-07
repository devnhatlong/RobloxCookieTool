using System.Windows.Forms;

namespace RobloxCookieTool
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.ApiKeyLabel = new System.Windows.Forms.Label();
            this.ApiKeyBox = new System.Windows.Forms.TextBox();
            this.SaveKeyButton = new System.Windows.Forms.Button();
            this.InputLabel = new System.Windows.Forms.Label();
            this.InputBox = new System.Windows.Forms.TextBox();
            this.ImportButton = new System.Windows.Forms.Button();
            this.GetCookiesButton = new System.Windows.Forms.Button();
            this.LoadCookiesButton = new System.Windows.Forms.Button();
            this.ResultsList = new System.Windows.Forms.ListView();
            this.colUser = new System.Windows.Forms.ColumnHeader();
            this.colStatus = new System.Windows.Forms.ColumnHeader();
            this.colCost = new System.Windows.Forms.ColumnHeader();
            this.BalanceLabel = new System.Windows.Forms.Label();
            this.OpenBrowserButton = new System.Windows.Forms.Button();
            this.CopyCookieButton = new System.Windows.Forms.Button();
            this.ExportButton = new System.Windows.Forms.Button();
            this.StatusLabel = new System.Windows.Forms.Label();
            this.DownloadProgress = new System.Windows.Forms.ProgressBar();
            this.SuspendLayout();
            //
            // ApiKeyLabel
            //
            this.ApiKeyLabel.AutoSize = true;
            this.ApiKeyLabel.Location = new System.Drawing.Point(12, 15);
            this.ApiKeyLabel.Name = "ApiKeyLabel";
            this.ApiKeyLabel.Size = new System.Drawing.Size(50, 13);
            this.ApiKeyLabel.Text = "API Key:";
            //
            // ApiKeyBox
            //
            this.ApiKeyBox.Location = new System.Drawing.Point(68, 12);
            this.ApiKeyBox.Name = "ApiKeyBox";
            this.ApiKeyBox.Size = new System.Drawing.Size(560, 20);
            this.ApiKeyBox.TabIndex = 0;
            this.ApiKeyBox.UseSystemPasswordChar = true;
            this.ApiKeyBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            //
            // SaveKeyButton
            //
            this.SaveKeyButton.Location = new System.Drawing.Point(634, 10);
            this.SaveKeyButton.Name = "SaveKeyButton";
            this.SaveKeyButton.Size = new System.Drawing.Size(110, 24);
            this.SaveKeyButton.TabIndex = 1;
            this.SaveKeyButton.Text = "Save Key";
            this.SaveKeyButton.UseVisualStyleBackColor = true;
            this.SaveKeyButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.SaveKeyButton.Click += new System.EventHandler(this.SaveKeyButton_Click);
            //
            // BalanceLabel
            //
            this.BalanceLabel.AutoSize = false;
            this.BalanceLabel.Location = new System.Drawing.Point(430, 48);
            this.BalanceLabel.Size = new System.Drawing.Size(314, 15);
            this.BalanceLabel.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.BalanceLabel.Name = "BalanceLabel";
            this.BalanceLabel.Text = "Balance: —";
            this.BalanceLabel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            //
            // InputLabel
            //
            this.InputLabel.AutoSize = true;
            this.InputLabel.Location = new System.Drawing.Point(12, 48);
            this.InputLabel.Name = "InputLabel";
            this.InputLabel.Size = new System.Drawing.Size(200, 13);
            this.InputLabel.Text = "Accounts (user:pass, one per line):";
            //
            // InputBox
            //
            this.InputBox.Location = new System.Drawing.Point(12, 66);
            this.InputBox.Multiline = true;
            this.InputBox.Name = "InputBox";
            this.InputBox.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.InputBox.WordWrap = false;
            this.InputBox.Size = new System.Drawing.Size(330, 360);
            this.InputBox.TabIndex = 2;
            this.InputBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left)));
            //
            // ImportButton
            //
            this.ImportButton.Location = new System.Drawing.Point(12, 432);
            this.ImportButton.Name = "ImportButton";
            this.ImportButton.Size = new System.Drawing.Size(108, 28);
            this.ImportButton.TabIndex = 3;
            this.ImportButton.Text = "Import File...";
            this.ImportButton.UseVisualStyleBackColor = true;
            this.ImportButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.ImportButton.Click += new System.EventHandler(this.ImportButton_Click);
            //
            // GetCookiesButton
            //
            this.GetCookiesButton.Location = new System.Drawing.Point(126, 432);
            this.GetCookiesButton.Name = "GetCookiesButton";
            this.GetCookiesButton.Size = new System.Drawing.Size(108, 28);
            this.GetCookiesButton.TabIndex = 4;
            this.GetCookiesButton.Text = "Get Cookies";
            this.GetCookiesButton.UseVisualStyleBackColor = true;
            this.GetCookiesButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.GetCookiesButton.Click += new System.EventHandler(this.GetCookiesButton_Click);
            //
            // LoadCookiesButton
            //
            this.LoadCookiesButton.Location = new System.Drawing.Point(240, 432);
            this.LoadCookiesButton.Name = "LoadCookiesButton";
            this.LoadCookiesButton.Size = new System.Drawing.Size(102, 28);
            this.LoadCookiesButton.TabIndex = 9;
            this.LoadCookiesButton.Text = "Load Cookies";
            this.LoadCookiesButton.UseVisualStyleBackColor = true;
            this.LoadCookiesButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.LoadCookiesButton.Click += new System.EventHandler(this.LoadCookiesButton_Click);
            //
            // ResultsList
            //
            this.ResultsList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { this.colUser, this.colStatus, this.colCost });
            this.colUser.Text = "Username";
            this.colUser.Width = 210;
            this.colStatus.Text = "Status";
            this.colStatus.Width = 100;
            this.colCost.Text = "Cost";
            this.colCost.Width = 70;
            this.colCost.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.ResultsList.FullRowSelect = true;
            this.ResultsList.GridLines = true;
            this.ResultsList.HideSelection = false;
            this.ResultsList.Location = new System.Drawing.Point(360, 66);
            this.ResultsList.Name = "ResultsList";
            this.ResultsList.Size = new System.Drawing.Size(384, 360);
            this.ResultsList.TabIndex = 5;
            this.ResultsList.UseCompatibleStateImageBehavior = false;
            this.ResultsList.View = System.Windows.Forms.View.Details;
            this.ResultsList.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            //
            // OpenBrowserButton
            //
            this.OpenBrowserButton.Location = new System.Drawing.Point(360, 432);
            this.OpenBrowserButton.Name = "OpenBrowserButton";
            this.OpenBrowserButton.Size = new System.Drawing.Size(180, 28);
            this.OpenBrowserButton.TabIndex = 6;
            this.OpenBrowserButton.Text = "Open Browser (Cookie Login)";
            this.OpenBrowserButton.UseVisualStyleBackColor = true;
            this.OpenBrowserButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.OpenBrowserButton.Click += new System.EventHandler(this.OpenBrowserButton_Click);
            //
            // CopyCookieButton
            //
            this.CopyCookieButton.Location = new System.Drawing.Point(546, 432);
            this.CopyCookieButton.Name = "CopyCookieButton";
            this.CopyCookieButton.Size = new System.Drawing.Size(95, 28);
            this.CopyCookieButton.TabIndex = 7;
            this.CopyCookieButton.Text = "Copy Cookie";
            this.CopyCookieButton.UseVisualStyleBackColor = true;
            this.CopyCookieButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.CopyCookieButton.Click += new System.EventHandler(this.CopyCookieButton_Click);
            //
            // ExportButton
            //
            this.ExportButton.Location = new System.Drawing.Point(647, 432);
            this.ExportButton.Name = "ExportButton";
            this.ExportButton.Size = new System.Drawing.Size(97, 28);
            this.ExportButton.TabIndex = 8;
            this.ExportButton.Text = "Export...";
            this.ExportButton.UseVisualStyleBackColor = true;
            this.ExportButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.ExportButton.Click += new System.EventHandler(this.ExportButton_Click);
            //
            // StatusLabel
            //
            this.StatusLabel.AutoSize = true;
            this.StatusLabel.Location = new System.Drawing.Point(12, 472);
            this.StatusLabel.Name = "StatusLabel";
            this.StatusLabel.Size = new System.Drawing.Size(30, 13);
            this.StatusLabel.Text = "Ready";
            this.StatusLabel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            //
            // DownloadProgress
            //
            this.DownloadProgress.Location = new System.Drawing.Point(360, 469);
            this.DownloadProgress.Name = "DownloadProgress";
            this.DownloadProgress.Size = new System.Drawing.Size(384, 18);
            this.DownloadProgress.Minimum = 0;
            this.DownloadProgress.Maximum = 100;
            this.DownloadProgress.Visible = false;
            this.DownloadProgress.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            //
            // MainForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(756, 495);
            this.Controls.Add(this.ApiKeyLabel);
            this.Controls.Add(this.ApiKeyBox);
            this.Controls.Add(this.SaveKeyButton);
            this.Controls.Add(this.BalanceLabel);
            this.Controls.Add(this.InputLabel);
            this.Controls.Add(this.InputBox);
            this.Controls.Add(this.ImportButton);
            this.Controls.Add(this.GetCookiesButton);
            this.Controls.Add(this.LoadCookiesButton);
            this.Controls.Add(this.ResultsList);
            this.Controls.Add(this.OpenBrowserButton);
            this.Controls.Add(this.CopyCookieButton);
            this.Controls.Add(this.ExportButton);
            this.Controls.Add(this.StatusLabel);
            this.Controls.Add(this.DownloadProgress);
            this.MinimumSize = new System.Drawing.Size(640, 400);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Roblox Cookie Tool";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private System.Windows.Forms.Label ApiKeyLabel;
        private System.Windows.Forms.TextBox ApiKeyBox;
        private System.Windows.Forms.Button SaveKeyButton;
        private System.Windows.Forms.Label InputLabel;
        private System.Windows.Forms.TextBox InputBox;
        private System.Windows.Forms.Button ImportButton;
        private System.Windows.Forms.Button GetCookiesButton;
        private System.Windows.Forms.Button LoadCookiesButton;
        private System.Windows.Forms.ListView ResultsList;
        private System.Windows.Forms.ColumnHeader colUser;
        private System.Windows.Forms.ColumnHeader colStatus;
        private System.Windows.Forms.ColumnHeader colCost;
        private System.Windows.Forms.Label BalanceLabel;
        private System.Windows.Forms.Button OpenBrowserButton;
        private System.Windows.Forms.Button CopyCookieButton;
        private System.Windows.Forms.Button ExportButton;
        private System.Windows.Forms.Label StatusLabel;
        private System.Windows.Forms.ProgressBar DownloadProgress;
    }
}
