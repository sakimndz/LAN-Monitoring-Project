using Microsoft.Data.Sqlite;

namespace Try
{
    /// <summary>
    /// Handles all SQLite-backed audit logging.
    /// Creates lan_monitor.db in the application directory on first run.
    /// </summary>
    public class AuditLogger : IDisposable
    {
        private readonly SqliteConnection _conn;
        private long _currentSessionId = -1;

        public AuditLogger()
        {
            string dbPath = Path.Combine(AppContext.BaseDirectory, "lan_monitor.db");
            _conn = new SqliteConnection($"Data Source={dbPath}");
            _conn.Open();
            InitSchema();
        }

        // ── Schema ────────────────────────────────────────────────────────────────

        private void InitSchema()
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = """
                PRAGMA journal_mode=WAL;

                CREATE TABLE IF NOT EXISTS scan_sessions (
                    id          INTEGER PRIMARY KEY AUTOINCREMENT,
                    interface   TEXT    NOT NULL,
                    started_at  TEXT    NOT NULL,
                    stopped_at  TEXT
                );

                CREATE TABLE IF NOT EXISTS device_events (
                    id          INTEGER PRIMARY KEY AUTOINCREMENT,
                    session_id  INTEGER NOT NULL,
                    event_type  TEXT    NOT NULL,   -- 'joined' | 'left'
                    ip_address  TEXT    NOT NULL,
                    mac_address TEXT    NOT NULL,
                    occurred_at TEXT    NOT NULL,
                    FOREIGN KEY(session_id) REFERENCES scan_sessions(id)
                );

                CREATE TABLE IF NOT EXISTS alert_events (
                    id          INTEGER PRIMARY KEY AUTOINCREMENT,
                    session_id  INTEGER NOT NULL,
                    alert_type  TEXT    NOT NULL,
                    severity    TEXT    NOT NULL,
                    message     TEXT    NOT NULL,
                    source_ip   TEXT,
                    source_mac  TEXT,
                    occurred_at TEXT    NOT NULL,
                    FOREIGN KEY(session_id) REFERENCES scan_sessions(id)
                );
                """;
            cmd.ExecuteNonQuery();
        }

        // ── Start/Stop ─────────────────────────────────────────────────────

        public void BeginSession(string interfaceName)
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO scan_sessions (interface, started_at)
                VALUES ($iface, $ts);
                SELECT last_insert_rowid();
                """;
            cmd.Parameters.AddWithValue("$iface", interfaceName);
            cmd.Parameters.AddWithValue("$ts", DateTime.Now.ToString("o"));
            _currentSessionId = (long)(cmd.ExecuteScalar() ?? -1L);
        }

        public void EndSession()
        {
            if (_currentSessionId < 0) return;
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "UPDATE scan_sessions SET stopped_at=$ts WHERE id=$id";
            cmd.Parameters.AddWithValue("$ts", DateTime.Now.ToString("o"));
            cmd.Parameters.AddWithValue("$id", _currentSessionId);
            cmd.ExecuteNonQuery();
        }

        // ── Event logging ─────────────────────────────────────────────────────────

        public void LogDeviceEvent(string eventType, string ip, string mac)
        {
            if (_currentSessionId < 0) return;
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO device_events (session_id, event_type, ip_address, mac_address, occurred_at)
                VALUES ($sid, $type, $ip, $mac, $ts)
                """;
            cmd.Parameters.AddWithValue("$sid", _currentSessionId);
            cmd.Parameters.AddWithValue("$type", eventType);
            cmd.Parameters.AddWithValue("$ip", ip);
            cmd.Parameters.AddWithValue("$mac", mac);
            cmd.Parameters.AddWithValue("$ts", DateTime.Now.ToString("o"));
            cmd.ExecuteNonQuery();
        }

        public void LogAlert(AlertEventArgs alert)
        {
            if (_currentSessionId < 0) return;
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO alert_events
                    (session_id, alert_type, severity, message, source_ip, source_mac, occurred_at)
                VALUES ($sid, $type, $sev, $msg, $ip, $mac, $ts)
                """;
            cmd.Parameters.AddWithValue("$sid", _currentSessionId);
            cmd.Parameters.AddWithValue("$type", alert.Type.ToString());
            cmd.Parameters.AddWithValue("$sev", alert.Severity.ToString());
            cmd.Parameters.AddWithValue("$msg", alert.Message);
            cmd.Parameters.AddWithValue("$ip", alert.SourceIp);
            cmd.Parameters.AddWithValue("$mac", alert.SourceMac);
            cmd.Parameters.AddWithValue("$ts", alert.Timestamp.ToString("o"));
            cmd.ExecuteNonQuery();
        }

        // ── Query helpers used by UI ──────────────────────────────

        public List<LogRow> GetRecentAlerts(int limit = 200)
        {
            var rows = new List<LogRow>();
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = """
                SELECT occurred_at, alert_type, severity, message, source_ip, source_mac
                FROM   alert_events
                ORDER  BY id DESC
                LIMIT  $lim
                """;
            cmd.Parameters.AddWithValue("$lim", limit);
            using var r = cmd.ExecuteReader();
            while (r.Read())
                rows.Add(new LogRow(r.GetString(0), r.GetString(1), r.GetString(2),
                                    r.GetString(3), r.GetString(4), r.GetString(5)));
            return rows;
        }

        public List<LogRow> GetRecentDeviceEvents(int limit = 200)
        {
            var rows = new List<LogRow>();
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = """
                SELECT occurred_at, event_type, ip_address, mac_address, '', ''
                FROM   device_events
                ORDER  BY id DESC
                LIMIT  $lim
                """;
            cmd.Parameters.AddWithValue("$lim", limit);
            using var r = cmd.ExecuteReader();
            while (r.Read())
                rows.Add(new LogRow(r.GetString(0), r.GetString(1), "",
                                    r.GetString(3), r.GetString(2), r.GetString(3)));
            return rows;
        }

        public void Dispose()
        {
            _conn.Close();
            _conn.Dispose();
        }
    }

    public record LogRow(string Timestamp, string EventType, string Severity,
                         string Message, string Ip, string Mac);
}
