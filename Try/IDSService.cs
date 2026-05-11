using System.Net;
using System.Net.NetworkInformation;
using PacketDotNet;

namespace Try
{
    /// <summary>
    /// Intrusion Detection Service.
    ///
    /// ARP Spoofing Detection & IP Spoofing Detection
    /// </summary>
    public class IDSService
    {
        // Key IP to Value MAC
        private readonly Dictionary<IPAddress, PhysicalAddress> _trustedArpTable = new();
        // Key MAC to Value IP
        private readonly Dictionary<string, IPAddress> _macToIp = new();

        private IPAddress? _localSubnetBase;
        private IPAddress? _localMask;

        // Detects gateway to prevent Local Router from being flagged as IP Spoofing
        private string? _gatewayMac;

        public event EventHandler<AlertEventArgs>? AlertRaised;

        // ── Configuration ─────────────────────────────────────────────────────────

        // Local network and gateway IP properties configuration
        public void Configure(IPAddress localIp, IPAddress subnetMask, IPAddress? gatewayIp = null)
        {
            _localSubnetBase = GetNetworkAddress(localIp, subnetMask);
            _localMask = subnetMask;
            _gatewayIp = gatewayIp;
        }

        // Stores the IP of the router for InspectIP
        private IPAddress? _gatewayIp;

        // ── Packet inspection ─────────────────────────────────────────

        public void Inspect(Packet rawPacket)
        {
            var arpPacket = rawPacket.Extract<ArpPacket>();
            if (arpPacket != null)
            {
                InspectArp(arpPacket);
                return;
            }

            var ipPacket = rawPacket.Extract<IPv4Packet>();
            if (ipPacket != null)
                InspectIp(ipPacket, rawPacket.Extract<EthernetPacket>());
        }

        // ── Packet inspection: ARP Spoofing ──────────────────────────────────────────────────────────

        private void InspectArp(ArpPacket arp)
        {
            if (arp.Operation != ArpOperation.Response) return;

            var claimedIp  = arp.SenderProtocolAddress;
            var claimedMac = arp.SenderHardwareAddress;

            if (IsBroadcastOrEmpty(claimedMac)) return;

            if (_trustedArpTable.TryGetValue(claimedIp, out var trustedMac))
            {
                if (!trustedMac.Equals(claimedMac))
                {
                    RaiseAlert(new AlertEventArgs(
                        AlertType.ArpSpoofing,
                        AlertSeverity.Critical,
                        $"ARP Spoofing detected! IP {claimedIp} was {FormatMac(trustedMac)}, " +
                        $"now claiming to be {FormatMac(claimedMac)}",
                        claimedIp.ToString(),
                        FormatMac(claimedMac)));
                    return; 
                }
            }
            else
            {
                // Trust the first time IP is seen
                _trustedArpTable[claimedIp] = claimedMac;
                string macStr = FormatMac(claimedMac);
                _macToIp[macStr] = claimedIp;

                // Auto-learn gateway MAC
                if (_gatewayIp != null && claimedIp.Equals(_gatewayIp))
                    _gatewayMac = macStr;
            }
        }

        // ── Packet inspection: IP Spoofing ───────────────────────────────────────────────────────────

        private void InspectIp(IPv4Packet ip, EthernetPacket? eth)
        {
            var srcIp = ip.SourceAddress;

            // 1. Loopback source on a non-loopback frame
            if (IPAddress.IsLoopback(srcIp))
            {
                RaiseAlert(new AlertEventArgs(
                    AlertType.IpSpoofing,
                    AlertSeverity.Warning,
                    $"IP Spoofing: loopback source address {srcIp} on a network frame",
                    srcIp.ToString(),
                    eth != null ? FormatMac(eth.SourceHardwareAddress) : ""));
                return;
            }

            // 2. Link-local (169.254.x.x)
            if (IsLinkLocal(srcIp) && eth != null && !IsBroadcastOrEmpty(eth.SourceHardwareAddress))
            {
                // Only flag if we already know this MAC is assigned a real IP
                string macKey = FormatMac(eth.SourceHardwareAddress);
                if (_macToIp.TryGetValue(macKey, out var knownIp) && !IsLinkLocal(knownIp))
                {
                    RaiseAlert(new AlertEventArgs(
                        AlertType.IpSpoofing,
                        AlertSeverity.Warning,
                        $"IP Spoofing: MAC {macKey} owns {knownIp} but is sending packets as link-local {srcIp}",
                        srcIp.ToString(), macKey));
                    return;
                }
            }

            // 3. MAC→IP mismatch
            if (eth != null && !IsBroadcastOrEmpty(eth.SourceHardwareAddress))
            {
                string macKey = FormatMac(eth.SourceHardwareAddress);
                if (macKey != _gatewayMac &&
                    _macToIp.TryGetValue(macKey, out var trustedIp) &&
                    !trustedIp.Equals(srcIp) && !IsLinkLocal(srcIp) && !IPAddress.IsLoopback(srcIp))
                {
                    RaiseAlert(new AlertEventArgs(
                        AlertType.IpSpoofing,
                        AlertSeverity.Critical,
                        $"IP Spoofing: MAC {macKey} is trusted as {trustedIp} but packet src is {srcIp}",
                        srcIp.ToString(), macKey));
                }
            }

            // 4. Source IP is outside the monitored subnet
            if (_localSubnetBase != null && _localMask != null)
            {
                var srcNetwork = GetNetworkAddress(srcIp, _localMask);
                if (!srcNetwork.Equals(_localSubnetBase) && !IPAddress.IsLoopback(srcIp) && !IsLinkLocal(srcIp))
                {
                    if (eth != null)
                    {
                        string macKey = FormatMac(eth.SourceHardwareAddress);
                        if (macKey != _gatewayMac && _macToIp.ContainsKey(macKey))
                        {
                            RaiseAlert(new AlertEventArgs(
                                AlertType.IpSpoofing,
                                AlertSeverity.Warning,
                                $"IP Spoofing: local MAC {macKey} is sending with out-of-subnet source IP {srcIp}",
                                srcIp.ToString(), macKey));
                        }
                    }
                }
            }
        }

        // ── Helpers ────────────────────────────────────────────────────────

        /// <summary>Returns a copy of the current trusted ARP table for dashboard display.</summary>
        public Dictionary<IPAddress, PhysicalAddress> GetTrustedTable()
        {
            lock (_trustedArpTable)
                return new Dictionary<IPAddress, PhysicalAddress>(_trustedArpTable);
        }

        public void Clear()
        {
            _trustedArpTable.Clear();
            _macToIp.Clear();
            _gatewayMac = null;
            _gatewayIp  = null;
        }

        // ── Utilities ─────────────────────────────────────────────────────

        private void RaiseAlert(AlertEventArgs args) =>
            AlertRaised?.Invoke(this, args);

        private static bool IsBroadcastOrEmpty(PhysicalAddress mac)
        {
            var b = mac.GetAddressBytes();
            return b.All(x => x == 0xFF) || b.All(x => x == 0x00);
        }

        private static bool IsLinkLocal(IPAddress ip)
        {
            var b = ip.GetAddressBytes();
            return b[0] == 169 && b[1] == 254;
        }

        private static IPAddress GetNetworkAddress(IPAddress ip, IPAddress mask)
        {
            var ipBytes   = ip.GetAddressBytes();
            var maskBytes = mask.GetAddressBytes();
            var net = new byte[4];
            for (int i = 0; i < 4; i++) net[i] = (byte)(ipBytes[i] & maskBytes[i]);
            return new IPAddress(net);
        }

        private static string FormatMac(PhysicalAddress mac) =>
            string.Join(":", mac.GetAddressBytes().Select(b => b.ToString("X2")));
    }
}
