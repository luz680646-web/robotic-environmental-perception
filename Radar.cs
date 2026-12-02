using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Perception
{
    internal sealed class Reading
    {
        public const int DisplayRange = 120;
        public readonly DateTimeOffset ReceivedAt = DateTimeOffset.UtcNow;
        public readonly int Angle;
        public readonly int Distance;
        public readonly double X;
        public readonly double Y;

        public Reading(int angle, int distance)
        {
            Angle = angle;
            Distance = distance;
            double radians = angle * Math.PI / 180;
            X = distance * Math.Cos(radians);
            Y = distance * Math.Sin(radians);
        }

        public bool InDisplay { get { return Distance > 0 && Distance <= DisplayRange; } }

        public string Quality
        {
            get
            {
                if (Distance == 0) return "no_echo";
                return InDisplay ? "in_display" : "outside_display";
            }
        }
    }

    internal sealed class FrameDecoder
    {
        private readonly StringBuilder line = new StringBuilder();
        private bool discardLine = true;
        public int Rejected { get; private set; }

        public IEnumerable<Reading> Feed(string chunk)
        {
            foreach (char character in chunk)
            {
                if (character != '\n')
                {
                    if (discardLine) continue;
                    if (line.Length < 32) line.Append(character);
                    else
                    {
                        line.Clear();
                        discardLine = true;
                        Rejected++;
                    }
                    continue;
                }

                if (discardLine)
                {
                    discardLine = false;
                    continue;
                }

                string[] fields = line.ToString().TrimEnd('\r').Split(',');
                line.Clear();
                int angle, distance;
                if (fields.Length == 2
                    && int.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out angle)
                    && int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out distance)
                    && angle >= 0 && angle <= 180 && distance >= 0)
                {
                    yield return new Reading(angle, distance);
                }
                else Rejected++;
            }
        }
    }

    internal sealed class ScanSession : IDisposable
    {
        private readonly FrameDecoder decoder = new FrameDecoder();
        private SerialPort serial;
        private int demoAngle;
        private int demoDirection = 2;
        public readonly List<Reading> Readings = new List<Reading>();
        public readonly Reading[] LatestAtAngle = new Reading[181];
        public readonly string Source;
        public Reading Latest { get; private set; }
        public int Rejected { get { return decoder.Rejected; } }

        public ScanSession(string port, bool demo)
        {
            Source = demo ? "Simulated" : port + "  /  9600 baud";
            if (demo) return;
            serial = new SerialPort(port, 9600, Parity.None, 8, StopBits.One);
            try { serial.Open(); }
            catch { serial.Dispose(); throw; }
        }

        public void Poll()
        {
            if (serial == null)
            {
                int angle = demoAngle;
                int distance = angle > 52 && angle < 76 ? 30 + angle % 4
                    : angle > 102 && angle < 122 ? 71 + angle % 5 : 0;
                Add(new Reading(angle, distance));
                if (angle == 180) demoDirection = -2;
                if (angle == 0) demoDirection = 2;
                demoAngle += demoDirection;
                return;
            }

            foreach (Reading reading in decoder.Feed(serial.ReadExisting())) Add(reading);
        }

        private void Add(Reading reading)
        {
            Readings.Add(reading);
            Latest = reading;
            LatestAtAngle[reading.Angle] = reading;
        }

        public void Export(string path)
        {
            using (var file = new StreamWriter(path, false, new UTF8Encoding(false)))
            {
                file.WriteLine("received_utc,angle_deg,distance_cm,x_cm,y_cm,quality,source");
                foreach (Reading r in Readings)
                {
                    string x = r.InDisplay ? r.X.ToString("F2", CultureInfo.InvariantCulture) : "";
                    string y = r.InDisplay ? r.Y.ToString("F2", CultureInfo.InvariantCulture) : "";
                    file.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0:O},{1},{2},{3},{4},{5},{6}",
                        r.ReceivedAt, r.Angle, r.Distance, x, y, r.Quality, Source == "Simulated" ? "simulated" : "serial"));
                }
            }
        }

        public void Dispose()
        {
            if (serial != null) serial.Dispose();
        }
    }

    internal sealed class RadarPanel : Panel
    {
        private static readonly Color Ink = Color.FromArgb(231, 243, 245);
        private static readonly Color Muted = Color.FromArgb(151, 182, 192);
        private static readonly Color Grid = Color.FromArgb(42, 70, 83);
        private static readonly Color Accent = Color.FromArgb(93, 229, 195);
        private static readonly Color Echo = Color.FromArgb(255, 184, 116);
        private readonly Font headingFont = new Font("Segoe UI Semibold", 20);
        private readonly Font bodyFont = new Font("Segoe UI", 10);
        private readonly Font smallFont = new Font("Segoe UI", 9);
        private readonly ScanSession session;

        public RadarPanel(ScanSession session)
        {
            this.session = session;
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.FromArgb(12, 25, 34);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var ink = new SolidBrush(Ink))
            using (var muted = new SolidBrush(Muted))
            using (var grid = new Pen(Grid))
            using (var sweep = new Pen(Accent, 2))
            using (var echo = new SolidBrush(Echo))
            {
                g.DrawString("Ultrasonic perception", headingFont, ink, 23, 15);
                g.DrawString(session.Source, bodyFont, muted, 25, 57);
                string status = session.Latest == null ? "Waiting for serial data"
                    : DateTimeOffset.UtcNow - session.Latest.ReceivedAt > TimeSpan.FromSeconds(4)
                        ? "Last readings shown  ·  awaiting data" : "Receiving data";
                if (session.Source == "Simulated") status = "Demo mode";
                g.DrawString(status, smallFont, muted, 25, 81);

                float originX = Width / 2f;
                float originY = Height - 65;
                float radius = Math.Min(originX - 65, originY - 121);
                if (radius <= 20) return;
                float scale = radius / Reading.DisplayRange;
                for (int cm = 30; cm <= Reading.DisplayRange; cm += 30)
                {
                    float ring = cm * scale;
                    g.DrawArc(grid, originX - ring, originY - ring, ring * 2, ring * 2, 180, 180);
                    g.DrawString(cm + " cm", smallFont, muted, originX + 5, originY - ring);
                }
                g.DrawLine(grid, originX - radius, originY, originX + radius, originY);
                for (int angle = 0; angle <= 180; angle += 30)
                {
                    double radians = angle * Math.PI / 180;
                    float dx = (float)Math.Cos(radians), dy = (float)Math.Sin(radians);
                    g.DrawLine(grid, originX, originY, originX + radius * dx, originY - radius * dy);
                    g.DrawString(angle + "°", smallFont, muted,
                        originX + (radius + 19) * dx - 12, originY - (radius + 15) * dy - 7);
                }

                if (session.Latest != null)
                {
                    Reading latest = session.Latest;
                    double radians = latest.Angle * Math.PI / 180;
                    g.DrawLine(sweep, originX, originY, originX + radius * (float)Math.Cos(radians),
                        originY - radius * (float)Math.Sin(radians));
                    foreach (Reading r in session.LatestAtAngle)
                    {
                        if (r == null || !r.InDisplay) continue;
                        float x = originX + (float)r.X * scale;
                        float y = originY - (float)r.Y * scale;
                        g.FillEllipse(echo, x - 3, y - 3, 6, 6);
                    }
                    string distance = latest.InDisplay ? latest.Distance + " cm"
                        : latest.Distance == 0 ? "No echo" : latest.Distance + " cm (outside plot)";
                    g.DrawString(string.Format("Angle {0}°     Distance {1}     Frames {2}     Rejected {3}",
                        latest.Angle, distance, session.Readings.Count, session.Rejected),
                        bodyFont, ink, 24, Height - 32);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                headingFont.Dispose();
                bodyFont.Dispose();
                smallFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    public static class RadarApp
    {
        public static void Run(string port, bool demo)
        {
            using (var session = new ScanSession(port, demo))
            using (var window = new Form())
            using (var timer = new System.Windows.Forms.Timer { Interval = 40 })
            {
                window.Text = "Robotic Environmental Perception System";
                window.ClientSize = new Size(920, 610);
                window.MinimumSize = new Size(680, 460);
                window.StartPosition = FormStartPosition.CenterScreen;
                var radar = new RadarPanel(session) { Dock = DockStyle.Fill };
                var controls = new FlowLayoutPanel
                {
                    Dock = DockStyle.Bottom, Height = 54, Padding = new Padding(18, 7, 0, 0),
                    BackColor = Color.FromArgb(27, 45, 57)
                };
                var export = new Button
                {
                    Text = "Export CSV", Enabled = false, Size = new Size(117, 31),
                    BackColor = Color.WhiteSmoke
                };
                export.Click += (sender, args) =>
                {
                    using (var dialog = new SaveFileDialog
                    {
                        Filter = "CSV files (*.csv)|*.csv",
                        FileName = demo ? "scan-demo.csv" : "scan-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".csv"
                    })
                    {
                        if (dialog.ShowDialog(window) != DialogResult.OK) return;
                        try { session.Export(dialog.FileName); }
                        catch (IOException error) { MessageBox.Show(window, error.Message, "CSV export failed"); }
                        catch (UnauthorizedAccessException error) { MessageBox.Show(window, error.Message, "CSV export failed"); }
                    }
                };
                controls.Controls.Add(export);
                window.Controls.Add(radar);
                window.Controls.Add(controls);
                timer.Tick += (sender, args) =>
                {
                    try { session.Poll(); }
                    catch (Exception error)
                    {
                        if (!(error is IOException) && !(error is InvalidOperationException)) throw;
                        timer.Stop();
                        MessageBox.Show(window, "Export the frames collected so far, then reconnect the board and restart.\n\n" + error.Message,
                            "Serial connection stopped");
                    }
                    export.Enabled = session.Latest != null;
                    radar.Invalidate();
                };
                timer.Start();
                Application.Run(window);
            }
        }

        public static void Capture(string port, int seconds, string directory)
        {
            Directory.CreateDirectory(directory);
            using (var session = new ScanSession(port, false))
            {
                var stopwatch = Stopwatch.StartNew();
                while (stopwatch.Elapsed.TotalSeconds < seconds)
                {
                    session.Poll();
                    System.Threading.Thread.Sleep(40);
                }
                if (session.Readings.Count == 0) throw new InvalidOperationException("The port opened, but no valid frames arrived.");
                session.Export(Path.Combine(directory, "live-capture.csv"));
                using (var panel = new RadarPanel(session) { Size = new Size(920, 545) })
                using (var image = new Bitmap(panel.Width, panel.Height))
                {
                    panel.DrawToBitmap(image, panel.ClientRectangle);
                    image.Save(Path.Combine(directory, "live-scan.png"));
                }
                Console.WriteLine("{0} frames, {1} rejected, {2} in display range. Angles {3} to {4} degrees.",
                    session.Readings.Count, session.Rejected, session.Readings.Count(r => r.InDisplay),
                    session.Readings.Min(r => r.Angle), session.Readings.Max(r => r.Angle));
            }
        }
    }
}
