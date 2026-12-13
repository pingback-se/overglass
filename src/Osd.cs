using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Overglass
{
    // Liten skylt som visar vad ett kortkommando gjorde. Tar aldrig fokus och går att klicka igenom.
    public class Osd : Form
    {
        static Osd instans;
        readonly Timer timer = new Timer { Interval = 1500 };
        string text = "";

        Osd()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
            StartPosition = FormStartPosition.Manual; BackColor = Color.FromArgb(24, 21, 40);
            Font = new Font("Segoe UI Semibold", 11f); DoubleBuffered = true;
            timer.Tick += delegate { timer.Stop(); Hide(); };
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var p = base.CreateParams;
                p.ExStyle |= Win32.WS_EX_TOPMOST | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE | Win32.WS_EX_TRANSPARENT | Win32.WS_EX_LAYERED;
                return p;
            }
        }

        public static void Visa(string text, IntPtr narFonster)
        {
            if (instans == null || instans.IsDisposed) instans = new Osd();
            instans.VisaText(text, narFonster);
        }

        void VisaText(string t, IntPtr narFonster)
        {
            text = t;
            var sk = narFonster != IntPtr.Zero ? Screen.FromHandle(narFonster) : Screen.FromPoint(Cursor.Position);
            using (var g = CreateGraphics())
            {
                var mat = TextRenderer.MeasureText(g, text, Font);
                Size = new Size(mat.Width + 56, mat.Height + 26);
            }
            Location = new Point(sk.WorkingArea.Left + (sk.WorkingArea.Width - Width) / 2, sk.WorkingArea.Bottom - Height - 48);
            Region = new Region(Rundad(new Rectangle(0, 0, Width, Height), 14));
            Opacity = 0.95;
            if (!Visible) Show();
            Invalidate();
            Win32.SetWindowPos(Handle, Win32.HWND_TOPMOST, 0, 0, 0, 0, Win32.SWP_NOMOVE | Win32.SWP_NOSIZE | Win32.SWP_NOACTIVATE);
            timer.Stop(); timer.Start();
        }

        public static GraphicsPath Rundad(Rectangle r, int radie)
        {
            var p = new GraphicsPath(); int d = radie * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new LinearGradientBrush(new Point(0, 0), new Point(0, Height), Color.FromArgb(139, 124, 246), Color.FromArgb(94, 224, 240)))
                g.FillRectangle(b, 0, 0, 5, Height);
            TextRenderer.DrawText(g, text, Font, new Rectangle(14, 0, Width - 14, Height), Color.FromArgb(236, 233, 255),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
