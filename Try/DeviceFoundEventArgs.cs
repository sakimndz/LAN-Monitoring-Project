using System;
using System.Collections.Generic;
using System.Text;

namespace Try
{
    public class DeviceFoundEventArgs : EventArgs
    {
        public string IpAddress { get; }
        public string MacAddress { get; }

        public DeviceFoundEventArgs(string ip, string mac)
        {
            IpAddress = ip;
            MacAddress = mac;
        }
    }
}
