using PacketDotNet;
using SharpPcap;
using SharpPcap.LibPcap;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;

namespace Try
{
    public class NetworkScannerService
    {
        private Dictionary<IPAddress, PhysicalAddress> _ipMacTable = new Dictionary<IPAddress, PhysicalAddress>();
        private LibPcapLiveDevice _device;
        public event EventHandler<DeviceFoundEventArgs> DeviceFound;

        public bool IsRunning { get; private set; }

        public List<LibPcapLiveDevice> GetAllInterfaces()
        {
            return CaptureDeviceList.Instance.OfType<LibPcapLiveDevice>().ToList();
        }

        public void Start(LibPcapLiveDevice device)
        {
            _device = device;
            _device.OnPacketArrival += OnPacketArrival;
            _device.Open(DeviceModes.Promiscuous, 1000);
            _device.StartCapture();
            IsRunning = true;
        }


        // SECURITY
        private void DetectSpoofing(IPAddress incomingIp, PhysicalAddress incomingMac)
        {
            if (_ipMacTable.ContainsKey(incomingIp))
            {
                var originalMac = _ipMacTable[incomingIp];
                if (!originalMac.Equals(incomingMac))
                {
                    // ALERT: The same IP is now claiming to be a different MAC!
                    MessageBox.Show("ARP Spoofing Detected!", $"IP {incomingIp} shifted from {originalMac} to {incomingMac}", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                }
            }
            else
            {
                _ipMacTable[incomingIp] = incomingMac;
            }
        }

        private void OnPacketArrival(object sender, PacketCapture e)
        {
            var rawPacket = e.GetPacket();
            var packet = Packet.ParsePacket(rawPacket.LinkLayerType, rawPacket.Data);
            var arpPacket = packet.Extract<ArpPacket>();

            if (arpPacket != null && arpPacket.Operation == ArpOperation.Response)
            {
                DeviceFound?.Invoke(this, new DeviceFoundEventArgs(
                    arpPacket.SenderProtocolAddress.ToString(),
                    arpPacket.SenderHardwareAddress.ToString()
                ));
            }
        }

        public async Task PerformArpSweep(IPAddress localIp, PhysicalAddress localMac)
        {
            if (_device == null || !_device.Opened) return;

            byte[] ipBytes = localIp.GetAddressBytes();
            for (int i = 1; i < 255; i++)
            {
                if (!IsRunning) break;

                ipBytes[3] = (byte)i;
                var targetIp = new IPAddress(ipBytes);

                var eth = new EthernetPacket(localMac, PhysicalAddress.Parse("FF-FF-FF-FF-FF-FF"), EthernetType.Arp);
                var arp = new ArpPacket(ArpOperation.Request, PhysicalAddress.Parse("00-00-00-00-00-00"), targetIp, localMac, localIp);
                eth.PayloadPacket = arp;

                try
                {
                    _device.SendPacket(eth);
                    await Task.Delay(10);
                    _device.SendPacket(eth);
                    await Task.Delay(5);
                }
                catch {}
            }
        }

        public void Stop()
        {
            IsRunning = false;
            if (_device != null && _device.Opened)
            {
                _device.StopCapture();
                _device.Close();
            }
        }
    }
}
