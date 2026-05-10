using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Windows.Forms;
using SharpPcap;
using SharpPcap.LibPcap;
using PacketDotNet;

namespace Try
{
    public partial class Form1 : Form
    {
        private readonly NetworkScannerService _scanner = new NetworkScannerService();
        private readonly Dictionary<string, string> _discoveredDevices = new Dictionary<string, string>();
        private IPAddress _currentLocalIp;
        private PhysicalAddress _currentLocalMac;

        public Form1()
        {
            InitializeComponent();
            _scanner.DeviceFound += Scanner_DeviceFound;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            var interfaces = _scanner.GetAllInterfaces();
            if (!interfaces.Any())
            {
                MessageBox.Show("No interfaces found.");
                return;
            }

            cmbInterfaces.DataSource = interfaces.Select(i => new DeviceItem
            {
                Name = i.Description ?? i.Name,
                Device = i
            }).ToList();
        }

        private void Scanner_DeviceFound(object sender, DeviceFoundEventArgs e)
        {
            this.Invoke(new MethodInvoker(() => {
                if (!_discoveredDevices.ContainsKey(e.IpAddress))
                {
                    _discoveredDevices.Add(e.IpAddress, e.MacAddress);
                    dgvDevices.Rows.Add(e.IpAddress, e.MacAddress);
                }
            }));
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            var selected = cmbInterfaces.SelectedItem as DeviceItem;
            if (selected?.Device == null) return;

            var addr = selected.Device.Addresses.FirstOrDefault(a => a.Addr.ipAddress?.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
            if (addr == null) return;

            _currentLocalIp = addr.Addr.ipAddress;
            _currentLocalMac = selected.Device.MacAddress;

            _scanner.Start(selected.Device);
            scanTimer.Start();
            _ = _scanner.PerformArpSweep(_currentLocalIp, _currentLocalMac); // Fire and forget initial sweep

            ToggleUI(true);
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            _scanner.Stop();
            scanTimer.Stop();
            ToggleUI(false);
        }

        private void scanTimer_Tick_1(object sender, EventArgs e)
        {
            _ = _scanner.PerformArpSweep(_currentLocalIp, _currentLocalMac);
        }

        private void ToggleUI(bool scanning)
        {
            btnStart.Enabled = !scanning;
            btnStop.Enabled = scanning;
            cmbInterfaces.Enabled = !scanning;
        }
    }
}
