namespace Try
{
    /// <summary>
    /// A non-blocking, self-dismissing toast alert that slides up from the
    /// bottom-right corner of the screen.  Auto-closes after <paramref name="durationMs"/> ms.
    /// </summary>
    public class ToastAlert : Form
    {
        // ── Colour scheme per severity ────────────────────────────────────────────
        private static readonly Dictionary<AlertSeverity, (Color bg, Color accent, Color text)> Palette = new()
        {
            [AlertSeverity.Info]     = (Color.FromArgb(30, 34, 42),  Color.FromArgb(56, 189, 248),  Color.White),
            [AlertSeverity.Warning]  = (Color.FromArgb(30, 34, 42),  Color.FromArgb(251, 191, 36),  Color.White),
            [AlertSeverity.Critical] = (Color.FromArgb(30, 34, 42),  Color.FromArgb(239, 68, 68),   Color.White),
        };

        private static readonly Dictionary<AlertType, string> Icons = new()
        {
            [AlertType.ArpSpoofing] = "⚠",
            [AlertType.IpSpoofing]  = "⚠",
            [AlertType.NewDevice]   = "＋",
            [AlertType.DeviceLeft]  = "－",
        };

        // ── Layout constants ──────────────────────────────────────────────────────
        private const int W = 340, H = 80, Margin = 14, AccentBar = 4;

        private readonly System.Windows.Forms.Timer _life = new();
        private readonly System.Windows.Forms.Timer _slide = new();
        private int _targetY;

        public ToastAlert(AlertEventArgs alert, int stackOffset = 0)
        {
            var (bg, accent, fg) = Palette[alert.Severity];

            // ── Form chrome ───────────────────────────────────────────────────────
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar   = false;
            TopMost         = true;
            BackColor       = bg;
            Opacity         = 0.96;
            Size            = new Size(W, H);
            Region          = Region.FromHrgn(CreateRoundRectRgn(0, 0, W, H, 10, 10));

            // Position: slide up from below screen edge, stacked
            var screen = Screen.PrimaryScreen!.WorkingArea;
            _targetY = screen.Bottom - H - Margin - stackOffset * (H + 8);
            Location = new Point(screen.Right - W - Margin, screen.Bottom + 10);

            // ── Accent bar (left edge) ────────────────────────────────────────────
            var bar = new Panel
            {
                BackColor = accent,
                Size = new Size(AccentBar, H),
                Location = Point.Empty
            };

            // ── Icon label ────────────────────────────────────────────────────────
            string icon = Icons.GetValueOrDefault(alert.Type, "!");
            var lblIcon = new Label
            {
                Text      = icon,
                Font      = new Font("Segoe UI Symbol", 20, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = accent,
                BackColor = Color.Transparent,
                Size      = new Size(44, H),
                Location  = new Point(AccentBar + 8, 0),
                TextAlign = ContentAlignment.MiddleCenter,
                AutoSize  = false
            };

            // ── Title ─────────────────────────────────────────────────────────────
            var lblTitle = new Label
            {
                Text      = alert.Type.ToString().Replace("_", " "),
                Font      = new Font("Segoe UI", 9, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = accent,
                BackColor = Color.Transparent,
                Location  = new Point(AccentBar + 56, 12),
                Size      = new Size(W - AccentBar - 76, 16),
                AutoSize  = false
            };

            // ── Message ───────────────────────────────────────────────────────────
            var lblMsg = new Label
            {
                Text      = alert.Message.Length > 90 ? alert.Message[..87] + "…" : alert.Message,
                Font      = new Font("Segoe UI", 8, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = Color.FromArgb(190, 200, 210),
                BackColor = Color.Transparent,
                Location  = new Point(AccentBar + 56, 30),
                Size      = new Size(W - AccentBar - 70, 36),
                AutoSize  = false
            };

            // ── Timestamp ─────────────────────────────────────────────────────────
            var lblTime = new Label
            {
                Text      = alert.Timestamp.ToString("HH:mm:ss"),
                Font      = new Font("Segoe UI", 7, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = Color.FromArgb(100, 120, 140),
                BackColor = Color.Transparent,
                Location  = new Point(W - 60, 6),
                Size      = new Size(54, 16),
                TextAlign = ContentAlignment.MiddleRight,
                AutoSize  = false
            };

            // ── Close button ──────────────────────────────────────────────────────
            var btnClose = new Label
            {
                Text      = "×",
                Font      = new Font("Segoe UI", 11, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = Color.FromArgb(100, 120, 140),
                BackColor = Color.Transparent,
                Location  = new Point(W - 22, 2),
                Size      = new Size(20, 20),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor    = Cursors.Hand,
                AutoSize  = false
            };
            btnClose.Click += (_, _) => CloseToast();

            Controls.AddRange(new Control[] { bar, lblIcon, lblTitle, lblMsg, lblTime, btnClose });

            // ── Slide-in animation ────────────────────────────────────────────────
            _slide.Interval = 16;
            _slide.Tick += (_, _) =>
            {
                int curY = Location.Y;
                int step = Math.Max(1, Math.Abs(curY - _targetY) / 4);
                if (curY > _targetY)
                    Top = Math.Max(_targetY, curY - step);
                else
                {
                    Top = _targetY;
                    _slide.Stop();
                }
            };

            // ── Auto-dismiss ──────────────────────────────────────────────────────
            _life.Interval = alert.Severity == AlertSeverity.Critical ? 6000 : 4000;
            _life.Tick += (_, _) => { _life.Stop(); CloseToast(); };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _slide.Start();
            _life.Start();
        }

        private void CloseToast()
        {
            _slide.Stop();
            _life.Stop();
            if (!IsDisposed) Close();
        }

        // Win32 helper for rounded corners
        [System.Runtime.InteropServices.DllImport("Gdi32.dll")]
        private static extern IntPtr CreateRoundRectRgn(
            int x1, int y1, int x2, int y2, int cx, int cy);
    }
}
