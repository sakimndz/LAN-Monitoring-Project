using SharpPcap.LibPcap;
using System;
using System.Collections.Generic;
using System.Text;

namespace Try
{
    public class DeviceItem
    {
        public string Name { get; set; }
        public LibPcapLiveDevice Device { get; set; }
        public override string ToString() => Name;
    }
}
