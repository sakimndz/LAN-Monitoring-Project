using System.Net;
using System.Net.NetworkInformation;
using SharpPcap.LibPcap;

namespace Try
{
    public partial class Form1 : Form
    {
        // ── Services ──────────────────────────────────────────────────────────────
        private readonly NetworkScannerService _scanner = new();
        private readonly AuditLogger _logger = new();

        // ── Runtime state ─────────────────────────────────────────────────────────
        private readonly Dictionary<string, string> _discoveredDevices = new(); // IP to MAC
        private IPAddress?       _currentLocalIp;
        private PhysicalAddress? _currentLocalMac;
        private IPAddress?       _currentSubnetMask;

        // Toast stacking (Notifications)
        private readonly List<ToastAlert> _activeToasts = new();

        // ── Dashboard stat trackers ───────────────────────────────────────────────
        private int _totalAlerts;
        private int _criticalAlerts;

        public Form1()
        {
            InitializeComponent();
            WireEvents();
            ApplyTheme();
        }

        // ── Startup ───────────────────────────────────────────────────────────────

        private void Form1_Load(object sender, EventArgs e)
        {
            var interfaces = _scanner.GetAllInterfaces();
            if (!interfaces.Any())
            {
                MessageBox.Show("No network interfaces found.", "LAN Monitor",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            cmbInterfaces.DataSource = interfaces.Select(i => new DeviceItem
            {
                Name   = i.Description ?? i.Name,
                Device = i
            }).ToList();

            UpdateDashboard();
        }

        // ── Event wiring ──────────────────────────────────────────────────────────

        private void WireEvents()
        {
            _scanner.DeviceFound += Scanner_DeviceFound;
            _scanner.DeviceLeft  += Scanner_DeviceLeft;
            _scanner.AlertRaised += Scanner_AlertRaised;
        }

        // ── Scanner ───────

        private void Scanner_DeviceFound(object? sender, DeviceFoundEventArgs e)
        {
            this.Invoke(() =>
            {
                if (_discoveredDevices.ContainsKey(e.IpAddress)) return;

                _discoveredDevices[e.IpAddress] = e.MacAddress;
                dgvDevices.Rows.Add(e.IpAddress, e.MacAddress, "Online",
                    DateTime.Now.ToString("HH:mm:ss"));

                _logger.LogDeviceEvent("joined", e.IpAddress, e.MacAddress);
                UpdateDashboard();

                var alert = new AlertEventArgs(AlertType.NewDevice, AlertSeverity.Info,
                    $"New device joined: {e.IpAddress} ({e.MacAddress})",
                    e.IpAddress, e.MacAddress);
                AppendAlertRow(alert);
                ShowToast(alert);
            });
        }

        private void Scanner_DeviceLeft(object? sender, DeviceFoundEventArgs e)
        {
            this.Invoke(() =>
            {
                foreach (DataGridViewRow row in dgvDevices.Rows)
                {
                    if (row.Cells[0].Value?.ToString() == e.IpAddress)
                    {
                        row.Cells[2].Value = "Offline";
                        row.DefaultCellStyle.ForeColor = Color.FromArgb(150, 160, 175);
                        break;
                    }
                }
                _discoveredDevices.Remove(e.IpAddress);
                _logger.LogDeviceEvent("left", e.IpAddress, e.MacAddress);
                UpdateDashboard();

                var alert = new AlertEventArgs(AlertType.DeviceLeft, AlertSeverity.Info,
                    $"Device left: {e.IpAddress} ({e.MacAddress})",
                    e.IpAddress, e.MacAddress);
                AppendAlertRow(alert);
            });
        }

        private void Scanner_AlertRaised(object? sender, AlertEventArgs e)
        {
            this.Invoke(() =>
            {
                _totalAlerts++;
                if (e.Severity == AlertSeverity.Critical) _criticalAlerts++;

                _logger.LogAlert(e);
                AppendAlertRow(e);
                ShowToast(e);
                UpdateDashboard();
            });
        }

        // ── Button handlers ───────────────────────────────────────────────────────

        private void btnStart_Click(object sender, EventArgs e)
        {
            var selected = cmbInterfaces.SelectedItem as DeviceItem;
            if (selected?.Device == null) return;

            var addr = selected.Device.Addresses
                .FirstOrDefault(a =>
                    a.Addr.ipAddress?.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
            if (addr == null)
            {
                MessageBox.Show("Selected interface has no IPv4 address.", "LAN Monitor",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _currentLocalIp     = addr.Addr.ipAddress;
            _currentSubnetMask  = addr.Netmask?.ipAddress ?? IPAddress.Parse("255.255.255.0");
            _currentLocalMac    = selected.Device.MacAddress;

            _discoveredDevices.Clear();
            dgvDevices.Rows.Clear();
            _totalAlerts    = 0;
            _criticalAlerts = 0;

            _logger.BeginSession(selected.Device.Description ?? selected.Device.Name);
            _scanner.Start(selected.Device, _currentLocalIp, _currentSubnetMask);

            scanTimer.Start();
            statsTimer.Start();
            _ = DoSweep();

            ToggleUI(true);
            SetStatusLabel("Scanning…");
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            _scanner.Stop();
            scanTimer.Stop();
            statsTimer.Stop();
            _logger.EndSession();

            ToggleUI(false);
            SetStatusLabel("Stopped.");
            UpdateDashboard();
        }

        private void btnRefreshLogs_Click(object sender, EventArgs e) => LoadLogs();

        private void btnClearAlerts_Click(object sender, EventArgs e) =>
            dgvAlerts.Rows.Clear();

        // ── Timer ticks ──────────────────────────────────────────────────────────

        private void scanTimer_Tick(object sender, EventArgs e) => _ = DoSweep();

        private void statsTimer_Tick(object sender, EventArgs e) => UpdateDashboard();

        private async Task DoSweep()
        {
            if (_currentLocalIp == null || _currentLocalMac == null) return;
            SetStatusLabel("Sweeping…");
            await _scanner.PerformArpSweep(_currentLocalIp, _currentLocalMac, _discoveredDevices);
            SetStatusLabel("Scanning…");
        }

        // ── Log viewer ────────────────────────────────────────────────────────────

        private void LoadLogs()
        {
            dgvLogs.Rows.Clear();
            foreach (var row in _logger.GetRecentAlerts())
                dgvLogs.Rows.Add(FormatTs(row.Timestamp), "Alert – " + row.EventType,
                    row.Severity, row.Ip, row.Message);

            foreach (var row in _logger.GetRecentDeviceEvents())
                dgvLogs.Rows.Add(FormatTs(row.Timestamp), "Device " + row.EventType,
                    "Info", row.Ip, row.Message);

            // Sort by timestamp descending
            dgvLogs.Sort(dgvLogs.Columns[0], System.ComponentModel.ListSortDirection.Descending);
        }

        private static string FormatTs(string iso)
        {
            return DateTime.TryParse(iso, out var dt)
                ? dt.ToString("yyyy-MM-dd HH:mm:ss")
                : iso;
        }

        // ── Alert panel ───────────────────────────────────────────────────────────

        private void AppendAlertRow(AlertEventArgs a)
        {
            int idx = dgvAlerts.Rows.Add(
                a.Timestamp.ToString("HH:mm:ss"),
                a.Type.ToString(),
                a.Severity.ToString(),
                a.SourceIp,
                a.Message);

            // Severity color coding
            var row = dgvAlerts.Rows[idx];
            row.DefaultCellStyle.ForeColor = a.Severity switch
            {
                AlertSeverity.Critical => Color.FromArgb(239, 68, 68),
                AlertSeverity.Warning  => Color.FromArgb(251, 191, 36),
                _                      => Color.FromArgb(100, 220, 150)
            };

        }

        // ── Toast Notifications ─────────────────────────────────────────────────────────────────

        private void ShowToast(AlertEventArgs alert)
        {
            _activeToasts.RemoveAll(t => t.IsDisposed);

            var toast = new ToastAlert(alert, _activeToasts.Count);
            toast.FormClosed += (_, _) =>
            {
                _activeToasts.Remove(toast);
                toast.Dispose();
            };
            _activeToasts.Add(toast);
            toast.Show();
        }

        // ── Dashboard ─────────────────────────────────────────────────────────────

        private void UpdateDashboard()
        {
            lblStatDevices.Text  = _discoveredDevices.Count.ToString();
            lblStatAlerts.Text   = _totalAlerts.ToString();
            lblStatCritical.Text = _criticalAlerts.ToString();
            lblStatPackets.Text  = _scanner.TotalPackets.ToString("N0");
            lblStatStatus.Text   = _scanner.IsRunning ? "● LIVE" : "○ IDLE";
            lblStatStatus.ForeColor = _scanner.IsRunning
                ? Color.FromArgb(52, 211, 153)
                : Color.FromArgb(150, 160, 175);
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private void ToggleUI(bool scanning)
        {
            btnStart.Enabled       = !scanning;
            btnStop.Enabled        = scanning;
            cmbInterfaces.Enabled  = !scanning;
        }

        private void SetStatusLabel(string text) => lblScanStatus.Text = text;

        // ── Cleanup ───────────────────────────────────────────────────────────────

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _scanner.Stop();
            _logger.EndSession();
            _logger.Dispose();
            base.OnFormClosing(e);
        }

        // ── Theme ─────────────────────────────

        private void ApplyTheme()
        {
            // Applied programmatically so the Designer file stays clean.
            // Grid common style helper:
            static void StyleGrid(DataGridView g)
            {
                g.BackgroundColor           = Color.FromArgb(18, 22, 30);
                g.GridColor                 = Color.FromArgb(38, 44, 56);
                g.BorderStyle               = BorderStyle.None;
                g.RowHeadersVisible         = false;
                g.AllowUserToAddRows        = false;
                g.AllowUserToDeleteRows     = false;
                g.ReadOnly                  = true;
                g.SelectionMode             = DataGridViewSelectionMode.FullRowSelect;
                g.ColumnHeadersDefaultCellStyle.BackColor  = Color.FromArgb(24, 28, 38);
                g.ColumnHeadersDefaultCellStyle.ForeColor  = Color.FromArgb(148, 163, 184);
                g.ColumnHeadersDefaultCellStyle.Font       = new Font("Segoe UI", 8, FontStyle.Bold);
                g.ColumnHeadersBorderStyle  = DataGridViewHeaderBorderStyle.None;
                g.ColumnHeadersHeight       = 30;
                g.DefaultCellStyle.BackColor   = Color.FromArgb(18, 22, 30);
                g.DefaultCellStyle.ForeColor   = Color.FromArgb(220, 230, 245);
                g.DefaultCellStyle.Font        = new Font("Segoe UI", 8.5f);
                g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(38, 48, 68);
                g.DefaultCellStyle.SelectionForeColor = Color.White;
                g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(22, 26, 35);
                g.EnableHeadersVisualStyles = false;
            }

            StyleGrid(dgvDevices);
            StyleGrid(dgvAlerts);
            StyleGrid(dgvLogs);
        }
    }
}
