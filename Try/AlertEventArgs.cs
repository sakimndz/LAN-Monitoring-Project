namespace Try
{
    public enum AlertSeverity { Info, Warning, Critical }
    public enum AlertType { ArpSpoofing, IpSpoofing, NewDevice, DeviceLeft }

    public class AlertEventArgs : EventArgs
    {
        public AlertType Type { get; }
        public AlertSeverity Severity { get; }
        public string Message { get; }
        public string SourceIp { get; }
        public string SourceMac { get; }
        public DateTime Timestamp { get; }

        public AlertEventArgs(AlertType type, AlertSeverity severity, string message,
            string sourceIp = "", string sourceMac = "")
        {
            Type = type;
            Severity = severity;
            Message = message;
            SourceIp = sourceIp;
            SourceMac = sourceMac;
            Timestamp = DateTime.Now;
        }
    }
}
