namespace RobloxCookieTool
{
    partial class AutomationForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.ScriptLabel = new System.Windows.Forms.Label();
            this.ScriptBox = new System.Windows.Forms.TextBox();
            this.RunScriptButton = new System.Windows.Forms.Button();
            this.StopButton = new System.Windows.Forms.Button();
            this.ClearLogButton = new System.Windows.Forms.Button();
            this.ManualLabel = new System.Windows.Forms.Label();
            this.ActionLabel = new System.Windows.Forms.Label();
            this.ActionCombo = new System.Windows.Forms.ComboBox();
            this.SelectorFieldLabel = new System.Windows.Forms.Label();
            this.SelectorBox = new System.Windows.Forms.TextBox();
            this.ValueFieldLabel = new System.Windows.Forms.Label();
            this.ValueBox = new System.Windows.Forms.TextBox();
            this.RunStepButton = new System.Windows.Forms.Button();
            this.LogLabel = new System.Windows.Forms.Label();
            this.LogBox = new System.Windows.Forms.TextBox();
            this.SuspendLayout();
            //
            // ScriptLabel
            //
            this.ScriptLabel.AutoSize = true;
            this.ScriptLabel.Location = new System.Drawing.Point(12, 9);
            this.ScriptLabel.Name = "ScriptLabel";
            this.ScriptLabel.Size = new System.Drawing.Size(300, 13);
            this.ScriptLabel.Text = "Script (one command per line): goto / wait / click / type / sleep / eval";
            //
            // ScriptBox
            //
            this.ScriptBox.Location = new System.Drawing.Point(12, 28);
            this.ScriptBox.Multiline = true;
            this.ScriptBox.Name = "ScriptBox";
            this.ScriptBox.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.ScriptBox.WordWrap = false;
            this.ScriptBox.Font = new System.Drawing.Font("Consolas", 9F);
            this.ScriptBox.Size = new System.Drawing.Size(576, 150);
            this.ScriptBox.TabIndex = 0;
            this.ScriptBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            //
            // RunScriptButton
            //
            this.RunScriptButton.Location = new System.Drawing.Point(12, 184);
            this.RunScriptButton.Name = "RunScriptButton";
            this.RunScriptButton.Size = new System.Drawing.Size(120, 28);
            this.RunScriptButton.TabIndex = 1;
            this.RunScriptButton.Text = "Run Script";
            this.RunScriptButton.UseVisualStyleBackColor = true;
            this.RunScriptButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)));
            this.RunScriptButton.Click += new System.EventHandler(this.RunScriptButton_Click);
            //
            // StopButton
            //
            this.StopButton.Location = new System.Drawing.Point(138, 184);
            this.StopButton.Name = "StopButton";
            this.StopButton.Size = new System.Drawing.Size(80, 28);
            this.StopButton.TabIndex = 2;
            this.StopButton.Text = "Stop";
            this.StopButton.Enabled = false;
            this.StopButton.UseVisualStyleBackColor = true;
            this.StopButton.Click += new System.EventHandler(this.StopButton_Click);
            //
            // ClearLogButton
            //
            this.ClearLogButton.Location = new System.Drawing.Point(508, 184);
            this.ClearLogButton.Name = "ClearLogButton";
            this.ClearLogButton.Size = new System.Drawing.Size(80, 28);
            this.ClearLogButton.TabIndex = 3;
            this.ClearLogButton.Text = "Clear Log";
            this.ClearLogButton.UseVisualStyleBackColor = true;
            this.ClearLogButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.ClearLogButton.Click += new System.EventHandler(this.ClearLogButton_Click);
            //
            // ManualLabel
            //
            this.ManualLabel.AutoSize = true;
            this.ManualLabel.Location = new System.Drawing.Point(12, 224);
            this.ManualLabel.Name = "ManualLabel";
            this.ManualLabel.Size = new System.Drawing.Size(120, 13);
            this.ManualLabel.Text = "Manual step:";
            //
            // ActionLabel
            //
            this.ActionLabel.AutoSize = true;
            this.ActionLabel.Location = new System.Drawing.Point(12, 243);
            this.ActionLabel.Name = "ActionLabel";
            this.ActionLabel.Size = new System.Drawing.Size(40, 13);
            this.ActionLabel.Text = "Action";
            //
            // ActionCombo
            //
            this.ActionCombo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.ActionCombo.Location = new System.Drawing.Point(12, 259);
            this.ActionCombo.Name = "ActionCombo";
            this.ActionCombo.Size = new System.Drawing.Size(100, 21);
            this.ActionCombo.TabIndex = 4;
            //
            // SelectorFieldLabel
            //
            this.SelectorFieldLabel.AutoSize = true;
            this.SelectorFieldLabel.Location = new System.Drawing.Point(120, 243);
            this.SelectorFieldLabel.Name = "SelectorFieldLabel";
            this.SelectorFieldLabel.Size = new System.Drawing.Size(100, 13);
            this.SelectorFieldLabel.Text = "Selector (e.g. #id)";
            //
            // SelectorBox
            //
            this.SelectorBox.Location = new System.Drawing.Point(120, 259);
            this.SelectorBox.Name = "SelectorBox";
            this.SelectorBox.Size = new System.Drawing.Size(220, 20);
            this.SelectorBox.TabIndex = 5;
            //
            // ValueFieldLabel
            //
            this.ValueFieldLabel.AutoSize = true;
            this.ValueFieldLabel.Location = new System.Drawing.Point(348, 243);
            this.ValueFieldLabel.Name = "ValueFieldLabel";
            this.ValueFieldLabel.Size = new System.Drawing.Size(120, 13);
            this.ValueFieldLabel.Text = "Value / text / url / key";
            //
            // ValueBox
            //
            this.ValueBox.Location = new System.Drawing.Point(348, 259);
            this.ValueBox.Name = "ValueBox";
            this.ValueBox.Size = new System.Drawing.Size(150, 20);
            this.ValueBox.TabIndex = 6;
            //
            // RunStepButton
            //
            this.RunStepButton.Location = new System.Drawing.Point(508, 257);
            this.RunStepButton.Name = "RunStepButton";
            this.RunStepButton.Size = new System.Drawing.Size(80, 24);
            this.RunStepButton.TabIndex = 7;
            this.RunStepButton.Text = "Run Step";
            this.RunStepButton.UseVisualStyleBackColor = true;
            this.RunStepButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.RunStepButton.Click += new System.EventHandler(this.RunStepButton_Click);
            //
            // LogLabel
            //
            this.LogLabel.AutoSize = true;
            this.LogLabel.Location = new System.Drawing.Point(12, 292);
            this.LogLabel.Name = "LogLabel";
            this.LogLabel.Size = new System.Drawing.Size(30, 13);
            this.LogLabel.Text = "Log:";
            //
            // LogBox
            //
            this.LogBox.Location = new System.Drawing.Point(12, 308);
            this.LogBox.Multiline = true;
            this.LogBox.Name = "LogBox";
            this.LogBox.ReadOnly = true;
            this.LogBox.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.LogBox.WordWrap = false;
            this.LogBox.Font = new System.Drawing.Font("Consolas", 9F);
            this.LogBox.BackColor = System.Drawing.SystemColors.Window;
            this.LogBox.Size = new System.Drawing.Size(576, 232);
            this.LogBox.TabIndex = 8;
            this.LogBox.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            //
            // AutomationForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(600, 552);
            this.Controls.Add(this.ScriptLabel);
            this.Controls.Add(this.ScriptBox);
            this.Controls.Add(this.RunScriptButton);
            this.Controls.Add(this.StopButton);
            this.Controls.Add(this.ClearLogButton);
            this.Controls.Add(this.ManualLabel);
            this.Controls.Add(this.ActionLabel);
            this.Controls.Add(this.ActionCombo);
            this.Controls.Add(this.SelectorFieldLabel);
            this.Controls.Add(this.SelectorBox);
            this.Controls.Add(this.ValueFieldLabel);
            this.Controls.Add(this.ValueBox);
            this.Controls.Add(this.RunStepButton);
            this.Controls.Add(this.LogLabel);
            this.Controls.Add(this.LogBox);
            this.MinimumSize = new System.Drawing.Size(520, 400);
            this.Name = "AutomationForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.Manual;
            this.Text = "Browser Automation";
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private System.Windows.Forms.Label ScriptLabel;
        private System.Windows.Forms.TextBox ScriptBox;
        private System.Windows.Forms.Button RunScriptButton;
        private System.Windows.Forms.Button StopButton;
        private System.Windows.Forms.Button ClearLogButton;
        private System.Windows.Forms.Label ManualLabel;
        private System.Windows.Forms.Label ActionLabel;
        private System.Windows.Forms.ComboBox ActionCombo;
        private System.Windows.Forms.Label SelectorFieldLabel;
        private System.Windows.Forms.TextBox SelectorBox;
        private System.Windows.Forms.Label ValueFieldLabel;
        private System.Windows.Forms.TextBox ValueBox;
        private System.Windows.Forms.Button RunStepButton;
        private System.Windows.Forms.Label LogLabel;
        private System.Windows.Forms.TextBox LogBox;
    }
}
