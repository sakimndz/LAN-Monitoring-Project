using PacketDotNet;
using SharpPcap;
using SharpPcap.LibPcap;
using System.Net;
using System.Net.NetworkInformation;

namespace Try
{
    /// <summary>
    /// Handles all packet capture and ARP sweeping.
    /// </summary>
    public class NetworkScannerService
    {
        // ── State ─────────────────────────────────────────────────────────────────
        private readonly IDSService _ids = new();
        private LibPcapLiveDevice? _device;

        // IP to MAC snapshot from previous sweep
        private Dictionary<string, string> _previousSnapshot = new();

        public bool IsRunning { get; private set; }
        public int TotalPackets { get; private set; }
        public int AlertCount   { get; private set; }

        // ── Events ────────────────────────────────────────────────────────────────

        /// Fired when a new device responds to an ARP request.
        public event EventHandler<DeviceFoundEventArgs>? DeviceFound;

        public event EventHandler<DeviceFoundEventArgs>? DeviceLeft;

        public event EventHandler<AlertEventArgs>? AlertRaised;

        // ── Get all interfaces ─────────────────────────────────────────────────

        public List<LibPcapLiveDevice> GetAllInterfaces() =>
            CaptureDeviceList.Instance.OfType<LibPcapLiveDevice>().ToList();

        // ── Start/Stop ─────────────────────────────────────────────────────────────

        public void Start(LibPcapLiveDevice device, IPAddress localIp, IPAddress subnetMask)
        {
            _device = device;
            _ids.Clear();

            IPAddress? gatewayIp = DetectGateway(localIp);
            _ids.Configure(localIp, subnetMask, gatewayIp);
            _ids.AlertRaised += (s, e) =>
            {
                AlertCount++;
                AlertRaised?.Invoke(s, e);
            };

            _device.OnPacketArrival += OnPacketArrival;
            _device.Open(DeviceModes.Promiscuous, 1000);
            _device.StartCapture();
            IsRunning = true;
            TotalPackets = 0;
            AlertCount = 0;
        }

        public void Stop()
        {
            IsRunning = false;
            if (_device != null && _device.Opened)
            {
                _device.StopCapture();
                _device.Close();
            }
            _previousSnapshot.Clear();
        }

        // ── Packet handler ────────────────────────────────────────────────────────

        private void OnPacketArrival(object sender, PacketCapture e)
        {
            TotalPackets++;

            var rawPacket = e.GetPacket();
            var packet    = Packet.ParsePacket(rawPacket.LinkLayerType, rawPacket.Data);

            // IDS Inspection
            _ids.Inspect(packet);

            var arpPacket = packet.Extract<ArpPacket>();
            if (arpPacket != null && arpPacket.Operation == ArpOperation.Response)
            {
                DeviceFound?.Invoke(this, new DeviceFoundEventArgs(
                    arpPacket.SenderProtocolAddress.ToString(),
                    FormatMac(arpPacket.SenderHardwareAddress)));
            }
        }

        // ── ARP Sweep ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Sends an ARP request to every host on the /24 subnet.
        /// </summary>
        public async Task PerformArpSweep(IPAddress localIp, PhysicalAddress localMac,
                                          Dictionary<string, string> currentDevices)
        {
            if (_device == null || !_device.Opened) return;

            byte[] ipBytes = localIp.GetAddressBytes();

            for (int i = 1; i < 255; i++)
            {
                if (!IsRunning) break;

                ipBytes[3] = (byte)i;
                var targetIp = new IPAddress(ipBytes);

                var eth = new EthernetPacket(localMac,
                    PhysicalAddress.Parse("FF-FF-FF-FF-FF-FF"), EthernetType.Arp);
                var arp = new ArpPacket(ArpOperation.Request,
                    PhysicalAddress.Parse("00-00-00-00-00-00"), targetIp, localMac, localIp);
                eth.PayloadPacket = arp;

                try
                {
                    _device.SendPacket(eth);
                    await Task.Delay(10);
                    _device.SendPacket(eth); // Double tap ARP
                    await Task.Delay(5);
                }
                catch {}
            }

            // Wait briefly for remaining replies
            await Task.Delay(500);

            // ── Detect left devices ───────────────────────────────────────────
            foreach (var kvp in _previousSnapshot)
            {
                if (!currentDevices.ContainsKey(kvp.Key))
                    DeviceLeft?.Invoke(this, new DeviceFoundEventArgs(kvp.Key, kvp.Value));
            }

            // Update snapshot
            _previousSnapshot = new Dictionary<string, string>(currentDevices);
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        /// <summary>
        /// Finds the default gateway (Router IP and MAC)
        /// </summary>
        private static IPAddress? DetectGateway(IPAddress localIp)
        {
            try
            {
                foreach (var iface in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (iface.OperationalStatus != OperationalStatus.Up) continue;
                    var props = iface.GetIPProperties();

                    foreach (var gw in props.GatewayAddresses)
                    {
                        if (gw.Address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
                            continue;

                        foreach (var uni in props.UnicastAddresses)
                        {
                            if (uni.Address.Equals(localIp))
                                return gw.Address;
                        }
                    }
                }
            }
            catch {}
            return null;
        }

        private static string FormatMac(PhysicalAddress mac) =>
            string.Join(":", mac.GetAddressBytes().Select(b => b.ToString("X2")));
    }
}
