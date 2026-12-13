using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace Overglass
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            try { Win32.SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { } // Per-Monitor v2
            if (args.Length >= 2 && args[0] == "--prov") { Environment.Exit(Prov.Kor(args[1])); return; }
            if (args.Length >= 1 && args[0] == "--provfonster")
            {
                Application.Run(new Form { Text = "Overglass-provfönster", Width = 640, Height = 400, StartPosition = FormStartPosition.Manual, Left = 120, Top = 120 });
                return;
            }
            bool tyst = args.Contains("--tyst");
            string ikonFil = null;
            int i = Array.IndexOf(args, "--ikon");
            if (i >= 0 && i + 1 < args.Length) ikonFil = args[i + 1];

            bool forst;
            using (var mutex = new Mutex(true, "pingback.Overglass", out forst))
            using (var visa = new EventWaitHandle(false, EventResetMode.AutoReset, "pingback.Overglass.visa"))
            {
                if (!forst) { visa.Set(); return; } // Redan igång: be den visa inställningarna.
                Application.EnableVisualStyles();
                try { Application.SetCompatibleTextRenderingDefault(false); } catch { }
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                var app = new App(tyst, ikonFil, visa);
                Application.ThreadException += (s, e) => app.Fel(e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => app.Nodstopp();
                Application.Run(app);
            }
        }

        static readonly string[] Skal = { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd" };

        // Vanliga programfönster som går att fästa, överst först.
        public static List<IntPtr> OppnaFonster()
        {
            var lista = new List<IntPtr>();
            uint egen = (uint)Process.GetCurrentProcess().Id;
            Win32.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!Win32.IsWindowVisible(h) || Win32.Dold(h) || Win32.GetWindow(h, Win32.GW_OWNER) != IntPtr.Zero) return true;
                if ((Win32.GetWindowLong(h, Win32.GWL_EXSTYLE) & Win32.WS_EX_TOOLWINDOW) != 0) return true;
                if (Win32.Titel(h).Trim().Length == 0 || Win32.ProcessId(h) == egen || Skal.Contains(Win32.Klass(h))) return true;
                lista.Add(h); return true;
            }, IntPtr.Zero);
            return lista;
        }

        public static string Beskriv(IntPtr h)
        {
            var t = Win32.Titel(h);
            if (t.Length > 60) t = t.Substring(0, 57) + "…";
            try { t += "  –  " + Process.GetProcessById((int)Win32.ProcessId(h)).ProcessName; } catch { }
            return t;
        }
    }

    public class App : ApplicationContext
    {
        public readonly Hanterare M;
        readonly Snabbtangenter st = new Snabbtangenter();
        readonly NotifyIcon ikon = new NotifyIcon();
        readonly Control tradare = new Control();
        readonly string mapp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "pingback", "Overglass");
        public readonly Icon Ikon;
        Installningsfonster fonster;
        bool avslutad;

        public App(bool tyst, string ikonFil, EventWaitHandle visa)
        {
            tradare.CreateControl();
            M = new Hanterare(Path.Combine(mapp, "aktiva.txt"));
            int aterstallda = M.AterstallEfterKrasch();
            Ikon = LaddaIkon(ikonFil);

            ikon.Icon = new Icon(Ikon, SystemInformation.SmallIconSize);
            ikon.Text = "Overglass";
            ikon.Visible = true;
            ikon.ContextMenuStrip = ByggMeny();
            ikon.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) VisaInstallningar(); };

            RegistreraTangenter();

            var t = new Thread(() => { while (true) { visa.WaitOne(); if (avslutad) return; tradare.BeginInvoke((Action)VisaInstallningar); } });
            t.IsBackground = true; t.Start();

            var forstaFil = Path.Combine(mapp, "har-startat");
            bool forstaGangen = !File.Exists(forstaFil);
            if (forstaGangen) { try { Directory.CreateDirectory(mapp); File.WriteAllText(forstaFil, Sprak.Version); } catch { } }
            if (!tyst) VisaInstallningar();
            if (forstaGangen)
                ikon.ShowBalloonTip(6000, "Overglass", Sprak.S("Overglass ligger här nere. Tryck " + Snabbtangenter.BasText + "+T i fönstret du vill ha ovanpå.",
                    "Overglass lives down here. Press " + Snabbtangenter.BasText + "+T in the window you want on top."), ToolTipIcon.Info);
            if (aterstallda > 0)
                Osd.Visa(Sprak.S("Återställde " + aterstallda + " fönster från förra gången", "Restored " + aterstallda + " window(s) from last time"), IntPtr.Zero);
        }

        Icon LaddaIkon(string fil)
        {
            try
            {
                var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Overglass.ikon.ico");
                if (s != null) return new Icon(s);
                if (fil != null && File.Exists(fil)) return new Icon(fil);
            }
            catch { }
            return SystemIcons.Application;
        }

        // ---------- Kortkommandon ----------
        public static readonly string[][] Kortkommandon =
        {
            new[] { "T", "Fäst / lossa fönstret du är i", "Pin / unpin the window you're in" },
            new[] { "1 – 9, 0", "Synlighet 10–90 %, 0 = helt synlig", "Visibility 10–90 %, 0 = fully visible" },
            new[] { "PgUp / PgDn", "Mer / mindre synlig", "More / less visible" },
            new[] { "K", "Klicka igenom på / av", "Click-through on / off" },
            new[] { "H", "Nästa hörn (och tillbaka)", "Next corner (and back)" },
            new[] { "D", "Dölj / visa fästa fönster", "Hide / show pinned windows" },
            new[] { "Mellanslag", "Spela / pausa (mediaknappen)", "Play / pause (media key)" },
        };

        void RegistreraTangenter()
        {
            st.Registrera(Keys.T, "T", VaxlaFast);
            for (int n = 0; n <= 9; n++)
            {
                int procent = n == 0 ? 100 : n * 10;
                st.Registrera(Keys.D0 + n, n.ToString(), () => Procent(procent, false));
            }
            st.Registrera(Keys.PageUp, "PgUp", () => Procent(10, true));
            st.Registrera(Keys.PageDown, "PgDn", () => Procent(-10, true));
            st.Registrera(Keys.K, "K", () => VaxlaKlick(M.Aktuellt()));
            st.Registrera(Keys.H, "H", () => Horn(M.Aktuellt()));
            st.Registrera(Keys.D, "D", VaxlaDolj);
            st.Registrera(Keys.Space, Sprak.S("Mellanslag", "Space"), SpelaPausa);
        }

        public List<string> MisslyckadeTangenter { get { return st.Misslyckade; } }

        string Kort(IntPtr h)
        {
            var t = Win32.Titel(h);
            return t.Length > 40 ? t.Substring(0, 38) + "…" : t;
        }

        bool Inget(Hanterat x)
        {
            if (x != null) return false;
            Osd.Visa(Sprak.S("Inget fönster är fäst – tryck " + Snabbtangenter.BasText + "+T i ett fönster först",
                            "No window is pinned – press " + Snabbtangenter.BasText + "+T in a window first"), IntPtr.Zero);
            return true;
        }

        public void VaxlaFast()
        {
            var h = Win32.GetForegroundWindow();
            var x = M.Hitta(h);
            if (x != null) { M.Lossa(x); Osd.Visa(Sprak.S("Lossat: ", "Unpinned: ") + Kort(h), h); return; }
            Fast(h, false);
        }

        public Hanterat Fast(IntPtr h, bool ihorn)
        {
            Hanterat x;
            var fel = M.Fast(h, out x);
            if (fel != null) { Osd.Visa(fel, h); return null; }
            if (ihorn) M.NastaHorn(x);
            Osd.Visa(Sprak.S("Ovanpå: ", "On top: ") + Kort(h) + "   ·   " + Snabbtangenter.BasText + "+H " + Sprak.S("= hörn", "= corner"), h);
            return x;
        }

        void Procent(int varde, bool steg)
        {
            var x = M.Aktuellt(); if (Inget(x)) return;
            var fel = M.SattProcent(x, steg ? x.Procent + varde : varde);
            Osd.Visa(fel ?? Sprak.S("Synlighet ", "Visibility ") + x.Procent + " %", x.Hwnd);
        }

        public void VaxlaKlick(Hanterat x)
        {
            if (Inget(x)) return;
            M.SattKlickaIgenom(x, !x.KlickaIgenom);
            Osd.Visa(x.KlickaIgenom
                ? Sprak.S("Klicka igenom: PÅ  ·  " + Snabbtangenter.BasText + "+K stänger av", "Click-through: ON  ·  " + Snabbtangenter.BasText + "+K turns it off")
                : Sprak.S("Klicka igenom: AV", "Click-through: OFF"), x.Hwnd);
        }

        public void Horn(Hanterat x)
        {
            if (Inget(x)) return;
            M.NastaHorn(x);
            Osd.Visa(Sprak.S("Placering: ", "Position: ") + Sprak.Horn(x.Horn), x.Hwnd);
        }

        void VaxlaDolj()
        {
            if (M.Lista.Count == 0) { Inget(null); return; }
            bool dolda = M.VaxlaDolj();
            Osd.Visa(dolda ? Sprak.S("Dolda  ·  " + Snabbtangenter.BasText + "+D visar igen", "Hidden  ·  " + Snabbtangenter.BasText + "+D shows them again")
                           : Sprak.S("Visas igen", "Shown again"), IntPtr.Zero);
        }

        void SpelaPausa()
        {
            // VK_MEDIA_PLAY_PAUSE – Windows skickar den till det program som spelar upp.
            Win32.keybd_event(0xB3, 0, 1, UIntPtr.Zero);
            Win32.keybd_event(0xB3, 0, 1 | 2, UIntPtr.Zero);
            Osd.Visa(Sprak.S("Spela / pausa", "Play / pause"), IntPtr.Zero);
        }

        public void OppnaIHorn(string adress)
        {
            var fel = Oppna.Starta(adress, h =>
            {
                var t = new System.Windows.Forms.Timer { Interval = 700 };
                t.Tick += delegate { t.Stop(); t.Dispose(); Fast(h, true); };
                t.Start();
            });
            if (fel != null) Osd.Visa(fel, IntPtr.Zero);
            else Osd.Visa(Sprak.S("Öppnar…", "Opening…"), IntPtr.Zero);
        }

        // ---------- Meny i aktivitetsfältet ----------
        ContextMenuStrip ByggMeny()
        {
            var meny = new ContextMenuStrip();
            var installningar = new ToolStripMenuItem(Sprak.S("Inställningar…", "Settings…"), null, (s, e) => VisaInstallningar());
            installningar.Font = new Font(installningar.Font, FontStyle.Bold);
            var fasta = new ToolStripMenuItem(Sprak.S("Fäst ett fönster", "Pin a window"));
            fasta.DropDownItems.Add("…");
            fasta.DropDownOpening += delegate
            {
                fasta.DropDownItems.Clear();
                foreach (var h in Program.OppnaFonster())
                {
                    var hh = h;
                    var rad = new ToolStripMenuItem(Program.Beskriv(h), null, (s, e) => Fast(hh, false));
                    rad.Checked = M.Hitta(h) != null;
                    fasta.DropDownItems.Add(rad);
                }
                if (fasta.DropDownItems.Count == 0) fasta.DropDownItems.Add(new ToolStripMenuItem(Sprak.S("(inga fönster)", "(no windows)")) { Enabled = false });
            };
            var oppna = new ToolStripMenuItem(Sprak.S("Öppna i hörnfönster", "Open in corner window"));
            foreach (var f in Oppna.Forval) { var url = f[1]; oppna.DropDownItems.Add(f[0], null, (s, e) => OppnaIHorn(url)); }
            oppna.DropDownItems.Add(new ToolStripSeparator());
            oppna.DropDownItems.Add(Sprak.S("Annan adress…", "Other address…"), null, (s, e) => { VisaInstallningar(); fonster.FokusAdress(); });

            meny.Items.Add(installningar);
            meny.Items.Add(new ToolStripSeparator());
            meny.Items.Add(fasta);
            meny.Items.Add(oppna);
            meny.Items.Add(Sprak.S("Dölj / visa fästa fönster", "Hide / show pinned windows"), null, (s, e) => VaxlaDolj());
            meny.Items.Add(Sprak.S("Lossa alla", "Unpin all"), null, (s, e) => M.LossaAlla());
            meny.Items.Add(new ToolStripSeparator());
            meny.Items.Add(Sprak.S("Avsluta", "Quit"), null, (s, e) => Avsluta());
            return meny;
        }

        public void VisaInstallningar()
        {
            if (fonster == null || fonster.IsDisposed) fonster = new Installningsfonster(this);
            fonster.Show();
            if (fonster.WindowState == FormWindowState.Minimized) fonster.WindowState = FormWindowState.Normal;
            fonster.Activate();
        }

        // ---------- Start med Windows ----------
        const string RunNyckel = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public static bool KanAutostart { get { return Path.GetFileName(Application.ExecutablePath).Equals("Overglass.exe", StringComparison.OrdinalIgnoreCase); } }
        public static bool Autostart
        {
            get { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunNyckel)) return k != null && k.GetValue("Overglass") != null; }
            set
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunNyckel))
                {
                    if (value) k.SetValue("Overglass", "\"" + Application.ExecutablePath + "\" --tyst");
                    else k.DeleteValue("Overglass", false);
                }
            }
        }

        // ---------- Avslut och fel ----------
        public void Avsluta()
        {
            if (avslutad) return;
            avslutad = true;
            try { M.LossaAlla(); } catch { }
            st.Dispose();
            ikon.Visible = false; ikon.Dispose();
            if (fonster != null) { fonster.Stang(); }
            ExitThread();
        }

        public void Nodstopp() { try { M.LossaAlla(); } catch { } }

        public void Fel(Exception e)
        {
            try { Directory.CreateDirectory(mapp); File.AppendAllText(Path.Combine(mapp, "fel.log"), DateTime.Now.ToString("s") + " " + e + Environment.NewLine); } catch { }
            Osd.Visa(Sprak.S("Något gick fel: ", "Something went wrong: ") + e.Message, IntPtr.Zero);
        }

        protected override void ExitThreadCore()
        {
            if (!avslutad) { avslutad = true; try { M.LossaAlla(); } catch { } ikon.Visible = false; }
            base.ExitThreadCore();
        }
    }
}
