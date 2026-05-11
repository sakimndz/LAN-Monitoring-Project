namespace Try
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();

            // ── Timers ────────────────────────────────────────────────────────────
            scanTimer  = new System.Windows.Forms.Timer(components) { Interval = 30000 };
            statsTimer = new System.Windows.Forms.Timer(components) { Interval = 1000  };
            scanTimer.Tick  += scanTimer_Tick;
            statsTimer.Tick += statsTimer_Tick;

            // ── Root layout: header bar + main body ───────────────────────────────
            SuspendLayout();
            Text            = "NetShield";
            BackColor       = Color.FromArgb(12, 15, 22);
            ForeColor       = Color.FromArgb(220, 230, 245);
            Font            = new Font("Segoe UI", 9f);
            ClientSize      = new Size(1100, 680);
            MinimumSize     = new Size(900, 560);
            StartPosition   = FormStartPosition.CenterScreen;
            Load           += Form1_Load;

            // ── Header bar ─────────────────────────────────────────────────────
            var header = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 52,
                BackColor = Color.FromArgb(16, 20, 28),
                Padding   = new Padding(14, 0, 14, 0)
            };

            var lblAppTitle = new Label
            {
                Text      = "⬡  NetShield",
                Font      = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Color.FromArgb(56, 189, 248),
                AutoSize  = true,
                Location  = new Point(16, 14)
            };

            cmbInterfaces = new ComboBox
            {
                DropDownStyle     = ComboBoxStyle.DropDownList,
                FlatStyle         = FlatStyle.Flat,
                BackColor         = Color.FromArgb(24, 28, 38),
                ForeColor         = Color.FromArgb(200, 215, 235),
                Font              = new Font("Segoe UI", 9f),
                Size              = new Size(290, 26),
                Location          = new Point(190, 13)
            };

            btnStart = MakeButton("▶  Start", Color.FromArgb(22, 163, 74), new Point(490, 12), new Size(90, 28));
            btnStop  = MakeButton("■  Stop",  Color.FromArgb(220, 38, 38),  new Point(590, 12), new Size(90, 28));
            btnStop.Enabled = false;

            lblScanStatus = new Label
            {
                Text      = "Idle",
                Font      = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(100, 120, 150),
                AutoSize  = true,
                Location  = new Point(694, 18)
            };

            btnStart.Click += btnStart_Click;
            btnStop.Click  += btnStop_Click;

            header.Controls.AddRange(new Control[]
                { lblAppTitle, cmbInterfaces, btnStart, btnStop, lblScanStatus });

            // ── Dashboard stat strip ───────────────────────────────────────────
            var statStrip = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 80,
                BackColor = Color.FromArgb(14, 17, 26),
                Padding   = new Padding(14, 0, 14, 0)
            };

            // Each stat card: icon label + big number + small caption
            var _card1 = AddStatCard(statStrip,  20,  "STATUS",   "○ IDLE"); lblStatStatus   = _card1.valueLbl;
            var _card2 = AddStatCard(statStrip, 170,  "DEVICES",  "0");       lblStatDevices  = _card2.valueLbl;
            var _card3 = AddStatCard(statStrip, 320,  "PACKETS",  "0");       lblStatPackets  = _card3.valueLbl;
            var _card4 = AddStatCard(statStrip, 470,  "ALERTS",   "0");       lblStatAlerts   = _card4.valueLbl;
            var _card5 = AddStatCard(statStrip, 620,  "CRITICAL", "0");       lblStatCritical = _card5.valueLbl;

            lblStatStatus.ForeColor   = Color.FromArgb(148, 163, 184);
            lblStatDevices.ForeColor  = Color.FromArgb(56, 189, 248);
            lblStatPackets.ForeColor  = Color.FromArgb(167, 139, 250);
            lblStatAlerts.ForeColor   = Color.FromArgb(251, 191, 36);
            lblStatCritical.ForeColor = Color.FromArgb(239, 68, 68);

            statStrip.Paint += statStrip_Paint;

            // ── Tab control ────────────────────────────────────────────────────
            tabMain = new TabControl
            {
                Dock      = DockStyle.Fill,
                Padding   = new Point(14, 6),
                Font      = new Font("Segoe UI", 9f),
                DrawMode  = TabDrawMode.OwnerDrawFixed,
                ItemSize  = new Size(130, 30)
            };
            tabMain.DrawItem += TabMain_DrawItem;

            var tabDevices = new TabPage("Devices")   { BackColor = Color.FromArgb(12, 15, 22) };
            var tabAlerts  = new TabPage("Alerts")    { BackColor = Color.FromArgb(12, 15, 22) };
            var tabLogs    = new TabPage("Audit Logs") { BackColor = Color.FromArgb(12, 15, 22) };

            tabMain.TabPages.AddRange(new TabPage[] { tabDevices, tabAlerts, tabLogs });

            // ── Tab: Devices ──────────────────────────────────────────────────────
            dgvDevices = new DataGridView { Dock = DockStyle.Fill };
            dgvDevices.Columns.AddRange(
                Col("IP Address",   220),
                Col("MAC Address",  200),
                Col("Status",       90),
                Col("First Seen",   110));
            tabDevices.Controls.Add(dgvDevices);

            // ── Tab: Alerts ───────────────────────────────────────────────────────
            var alertToolbar = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 36,
                BackColor = Color.FromArgb(16, 20, 28)
            };
            btnClearAlerts = MakeButton("Clear", Color.FromArgb(55, 65, 81), new Point(8, 5), new Size(70, 24));
            btnClearAlerts.Click += btnClearAlerts_Click;
            var lblAlertTitle = new Label
            {
                Text      = "Real-time intrusion & device alerts",
                Font      = new Font("Segoe UI", 8f),
                ForeColor = Color.FromArgb(100, 120, 150),
                AutoSize  = true,
                Location  = new Point(90, 10)
            };
            alertToolbar.Controls.AddRange(new Control[] { btnClearAlerts, lblAlertTitle });

            dgvAlerts = new DataGridView { Dock = DockStyle.Fill };
            dgvAlerts.Columns.AddRange(
                Col("Time",      80),
                Col("Type",      140),
                Col("Severity",  80),
                Col("Source IP", 130),
                Col("Message",   400, true));

            var alertLayout = new TableLayoutPanel
            {
                Dock        = DockStyle.Fill,
                RowCount    = 2,
                ColumnCount = 1
            };
            alertLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            alertLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            alertLayout.Controls.Add(alertToolbar, 0, 0);
            alertLayout.Controls.Add(dgvAlerts,    0, 1);
            tabAlerts.Controls.Add(alertLayout);

            // ── Tab: Audit Logs ───────────────────────────────────────────────────
            var logToolbar = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 36,
                BackColor = Color.FromArgb(16, 20, 28)
            };
            btnRefreshLogs = MakeButton("⟳  Refresh", Color.FromArgb(37, 99, 235), new Point(8, 5), new Size(90, 24));
            btnRefreshLogs.Click += btnRefreshLogs_Click;
            var lblLogsHint = new Label
            {
                Text      = "Persistent SQLite log  ·  lan_monitor.db",
                Font      = new Font("Segoe UI", 8f),
                ForeColor = Color.FromArgb(100, 120, 150),
                AutoSize  = true,
                Location  = new Point(110, 10)
            };
            logToolbar.Controls.AddRange(new Control[] { btnRefreshLogs, lblLogsHint });

            dgvLogs = new DataGridView { Dock = DockStyle.Fill };
            dgvLogs.Columns.AddRange(
                Col("Timestamp",  155),
                Col("Event",      150),
                Col("Severity",   80),
                Col("IP",         130),
                Col("Detail",     380, true));

            var logLayout = new TableLayoutPanel
            {
                Dock        = DockStyle.Fill,
                RowCount    = 2,
                ColumnCount = 1
            };
            logLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            logLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            logLayout.Controls.Add(logToolbar, 0, 0);
            logLayout.Controls.Add(dgvLogs,    0, 1);
            tabLogs.Controls.Add(logLayout);

            // ── Status bar ─────────────────────────────────────────────────────
            var statusBar = new Panel
            {
                Dock      = DockStyle.Bottom,
                Height    = 22,
                BackColor = Color.FromArgb(14, 17, 26),
                Padding   = new Padding(12, 0, 12, 0)
            };
            var lblFooter = new Label
            {
                Text      = "LAN Monitor  ·  SharpPcap + PacketDotNet  ·  SQLite audit logging  ·  IDS active",
                Font      = new Font("Segoe UI", 7.5f),
                ForeColor = Color.FromArgb(70, 85, 110),
                AutoSize  = true,
                Location  = new Point(12, 4)
            };
            statusBar.Controls.Add(lblFooter);

            Controls.Add(tabMain);
            Controls.Add(statStrip);
            Controls.Add(header);
            Controls.Add(statusBar);

            ResumeLayout(false);
        }

        #endregion

        // ── Stat strip border ─────────────────────────────────────────────────────

        private void statStrip_Paint(object sender, System.Windows.Forms.PaintEventArgs e)
        {
            var strip = (Panel)sender;
            using (var pen = new Pen(Color.FromArgb(30, 36, 50)))
            {
                e.Graphics.DrawLine(pen, 0, strip.Height - 1, strip.Width, strip.Height - 1);
            }
        }

        // ── Custom tab rendering ──────────────────────────────────────────────────

        private void TabMain_DrawItem(object? sender, DrawItemEventArgs e)
        {
            var tab    = tabMain.TabPages[e.Index];
            bool active = e.Index == tabMain.SelectedIndex;

            var bg = active
                ? Color.FromArgb(12, 15, 22)
                : Color.FromArgb(18, 22, 32);
            var fg = active
                ? Color.FromArgb(56, 189, 248)
                : Color.FromArgb(120, 135, 160);

            using var bgBrush = new SolidBrush(bg);
            e.Graphics.FillRectangle(bgBrush, e.Bounds);

            if (active)
            {
                using var accentBrush = new SolidBrush(Color.FromArgb(56, 189, 248));
                e.Graphics.FillRectangle(accentBrush,
                    new Rectangle(e.Bounds.X, e.Bounds.Bottom - 2, e.Bounds.Width, 2));
            }

            using var fgBrush = new SolidBrush(fg);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            e.Graphics.DrawString(tab.Text, tabMain.Font, fgBrush, e.Bounds, sf);
        }

        // ── Helpers ───────────────────────────────────────────────────────

        private static Button MakeButton(string text, Color bg, Point loc, Size size)
        {
            return new Button
            {
                Text      = text,
                BackColor = bg,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font      = new Font("Segoe UI", 8.5f),
                Location  = loc,
                Size      = size,
                Cursor    = Cursors.Hand,
                FlatAppearance = { BorderSize = 0 }
            };
        }

        private static DataGridViewTextBoxColumn Col(string header, int width, bool fill = false)
        {
            var c = new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                Width      = width,
                ReadOnly   = true
            };
            if (fill) c.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            return c;
        }

        // ── Stat card ───────────────────────────────────────────────────────
        private static (Label valueLbl, Label captionLbl) AddStatCard(
            Panel parent, int x, string caption, string initialValue)
        {
            // Card background
            var card = new Panel
            {
                Location  = new Point(x, 10),
                Size      = new Size(140, 58),
                BackColor = Color.FromArgb(20, 24, 34)
            };

            var captionLbl = new Label
            {
                Text      = caption,
                Font      = new Font("Segoe UI", 7, FontStyle.Bold),
                ForeColor = Color.FromArgb(90, 105, 130),
                AutoSize  = false,
                Size      = new Size(136, 16),
                Location  = new Point(6, 6),
                TextAlign = ContentAlignment.MiddleLeft
            };

            var valueLbl = new Label
            {
                Text      = initialValue,
                Font      = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Color.FromArgb(220, 230, 245),
                AutoSize  = false,
                Size      = new Size(136, 34),
                Location  = new Point(6, 20),
                TextAlign = ContentAlignment.MiddleLeft
            };

            card.Controls.Add(captionLbl);
            card.Controls.Add(valueLbl);
            parent.Controls.Add(card);

            return (valueLbl, captionLbl);
        }

        // ── Controls ──────────────────────────────────────────────────────────────

        // Header
        private ComboBox cmbInterfaces = null!;
        private Button   btnStart      = null!;
        private Button   btnStop       = null!;
        private Label    lblScanStatus = null!;

        // Stat strip
        private Label lblStatStatus   = null!;
        private Label lblStatDevices  = null!;
        private Label lblStatPackets  = null!;
        private Label lblStatAlerts   = null!;
        private Label lblStatCritical = null!;

        // Tabs
        private TabControl    tabMain     = null!;
        private DataGridView  dgvDevices  = null!;
        private DataGridView  dgvAlerts   = null!;
        private DataGridView  dgvLogs     = null!;
        private Button        btnClearAlerts  = null!;
        private Button        btnRefreshLogs  = null!;

        // Timers
        private System.Windows.Forms.Timer scanTimer  = null!;
        private System.Windows.Forms.Timer statsTimer = null!;
    }
}
