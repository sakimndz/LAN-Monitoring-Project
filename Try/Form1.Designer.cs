namespace Try
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            dgvDevices = new DataGridView();
            colIP = new DataGridViewTextBoxColumn();
            colMAC = new DataGridViewTextBoxColumn();
            btnStart = new Button();
            btnStop = new Button();
            scanTimer = new System.Windows.Forms.Timer(components);
            cmbInterfaces = new ComboBox();
            panel1 = new Panel();
            ((System.ComponentModel.ISupportInitialize)dgvDevices).BeginInit();
            panel1.SuspendLayout();
            SuspendLayout();
            // 
            // dgvDevices
            // 
            dgvDevices.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvDevices.Columns.AddRange(new DataGridViewColumn[] { colIP, colMAC });
            dgvDevices.Location = new Point(12, 64);
            dgvDevices.Name = "dgvDevices";
            dgvDevices.Size = new Size(776, 196);
            dgvDevices.TabIndex = 0;
            // 
            // colIP
            // 
            colIP.HeaderText = "IP Address";
            colIP.Name = "colIP";
            // 
            // colMAC
            // 
            colMAC.HeaderText = "MAC Address";
            colMAC.Name = "colMAC";
            // 
            // btnStart
            // 
            btnStart.Location = new Point(333, 13);
            btnStart.Name = "btnStart";
            btnStart.Size = new Size(75, 23);
            btnStart.TabIndex = 1;
            btnStart.Text = "Start";
            btnStart.UseVisualStyleBackColor = true;
            btnStart.Click += btnStart_Click;
            // 
            // btnStop
            // 
            btnStop.Location = new Point(414, 12);
            btnStop.Name = "btnStop";
            btnStop.Size = new Size(75, 23);
            btnStop.TabIndex = 2;
            btnStop.Text = "Stop";
            btnStop.UseVisualStyleBackColor = true;
            btnStop.Click += btnStop_Click;
            // 
            // scanTimer
            // 
            scanTimer.Interval = 30000;
            scanTimer.Tick += scanTimer_Tick_1;
            // 
            // cmbInterfaces
            // 
            cmbInterfaces.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbInterfaces.FormattingEnabled = true;
            cmbInterfaces.Location = new Point(14, 13);
            cmbInterfaces.Name = "cmbInterfaces";
            cmbInterfaces.Size = new Size(313, 23);
            cmbInterfaces.TabIndex = 3;
            // 
            // panel1
            // 
            panel1.Controls.Add(cmbInterfaces);
            panel1.Controls.Add(btnStart);
            panel1.Controls.Add(btnStop);
            panel1.Location = new Point(-2, -1);
            panel1.Name = "panel1";
            panel1.Size = new Size(813, 50);
            panel1.TabIndex = 4;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(dgvDevices);
            Controls.Add(panel1);
            Name = "Form1";
            Text = "Form1";
            Load += Form1_Load;
            ((System.ComponentModel.ISupportInitialize)dgvDevices).EndInit();
            panel1.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private DataGridView dgvDevices;
        private Button btnStart;
        private Button btnStop;
        private System.Windows.Forms.Timer scanTimer;
        private DataGridViewTextBoxColumn colIP;
        private DataGridViewTextBoxColumn colMAC;
        private ComboBox cmbInterfaces;
        private Panel panel1;
    }
}
