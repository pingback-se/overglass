using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Overglass
{
    // Ett fönster som Overglass har fäst. Originalvärdena sparas så att fönstret kan lämnas tillbaka exakt som det var.
    public class Hanterat
    {
        public IntPtr Hwnd;
        public uint Pid;
        public string Klass;
        public int OrigExStil;
        public bool OrigLagrad, OrigHadeAlfa;
        public byte OrigAlfa = 255;
        public bool KanAlfa = true;
        public int Procent = 100;          // synlighet 10–100 %
        public bool KlickaIgenom;
        public int Horn = -1;              // -1 = egen plats, 0–3 = hörn
        public bool HarOrigRect;
        public Win32.RECT OrigRect;
        public bool MinimeradAvOss;
        public string Titel { get { return Win32.Titel(Hwnd); } }
    }

    public class Hanterare
    {
        public static readonly string[] HornNamn = { "nere till höger", "uppe till höger", "uppe till vänster", "nere till vänster" };
        public static readonly string[] HornNamnEn = { "bottom right", "top right", "top left", "bottom left" };

        readonly List<Hanterat> lista = new List<Hanterat>();
        readonly uint egenPid = (uint)Process.GetCurrentProcess().Id;
        readonly string tillstandsfil;
        Hanterat senaste;
        public uint Kantfarg = 0x00F67C8B; // #8b7cf6 i Windows ordning (BGR)
        public event Action Andrat;

        public Hanterare(string tillstandsfil) { this.tillstandsfil = tillstandsfil; }

        public IList<Hanterat> Lista { get { Stada(); return lista.AsReadOnly(); } }

        public Hanterat Hitta(IntPtr h) { return lista.FirstOrDefault(x => x.Hwnd == h); }

        // Fönstret man är i om det är fäst, annars det senast använda.
        public Hanterat Aktuellt()
        {
            Stada();
            var f = Hitta(Win32.GetForegroundWindow());
            if (f != null) return f;
            return senaste != null && lista.Contains(senaste) ? senaste : lista.LastOrDefault();
        }

        public static bool GarAttFasta(IntPtr h, uint egenPid, out string fel)
        {
            fel = null;
            if (h == IntPtr.Zero || !Win32.IsWindow(h)) { fel = Sprak.S("Hittade inget fönster.", "No window found."); return false; }
            if (Win32.ProcessId(h) == egenPid) { fel = Sprak.S("Det är Overglass eget fönster.", "That is Overglass' own window."); return false; }
            var k = Win32.Klass(h);
            if (k == "Progman" || k == "WorkerW" || k == "Shell_TrayWnd" || k == "Shell_SecondaryTrayWnd" || k == "Windows.UI.Core.CoreWindow")
            { fel = Sprak.S("Skrivbordet och aktivitetsfältet går inte att fästa.", "The desktop and taskbar can't be pinned."); return false; }
            return true;
        }

        // Fäster fönstret ovanpå allt. Returnerar ett felmeddelande eller null.
        public string Fast(IntPtr h, out Hanterat r)
        {
            r = Hitta(h);
            if (r != null) { senaste = r; return null; }
            string fel;
            if (!GarAttFasta(h, egenPid, out fel)) return fel;

            var x = new Hanterat { Hwnd = h, Pid = Win32.ProcessId(h), Klass = Win32.Klass(h) };
            x.OrigExStil = Win32.GetWindowLong(h, Win32.GWL_EXSTYLE);
            x.OrigLagrad = (x.OrigExStil & Win32.WS_EX_LAYERED) != 0;
            if (x.OrigLagrad)
            {
                uint key, flags; byte a;
                if (Win32.GetLayeredWindowAttributes(h, out key, out a, out flags))
                {
                    x.OrigHadeAlfa = (flags & Win32.LWA_ALPHA) != 0;
                    if (x.OrigHadeAlfa) { x.OrigAlfa = a; x.Procent = Math.Max(10, (int)Math.Round(a * 100.0 / 255)); }
                    // Färgnyckel-fönster ritar sin egen genomskinlighet – rör den inte.
                    if ((flags & 1) != 0) x.KanAlfa = false;
                }
                else x.KanAlfa = false; // fönstret ritar själv med UpdateLayeredWindow
            }

            if (Win32.IsIconic(h)) Win32.ShowWindow(h, Win32.SW_RESTORE);
            Win32.SetWindowPos(h, Win32.HWND_TOPMOST, 0, 0, 0, 0, Win32.SWP_NOMOVE | Win32.SWP_NOSIZE | Win32.SWP_NOACTIVATE);
            if (!Win32.Overst(h))
                return Sprak.S("Windows tillät inte att fönstret läggs överst. Körs programmet som administratör? Starta då Overglass som administratör också.",
                              "Windows refused to put the window on top. Is that program running as administrator? Then run Overglass as administrator too.");

            var farg = Kantfarg;
            try { Win32.DwmSetWindowAttribute(h, Win32.DWMWA_BORDER_COLOR, ref farg, 4); } catch { }
            lista.Add(x); senaste = x; r = x;
            Spara(); Signalera();
            return null;
        }

        public void Lossa(Hanterat x)
        {
            if (x == null) return;
            if (Win32.IsWindow(x.Hwnd))
            {
                if (x.MinimeradAvOss) Win32.ShowWindow(x.Hwnd, Win32.SW_SHOWNOACTIVATE);
                if (x.HarOrigRect && x.Horn >= 0) FlyttaTill(x, x.OrigRect);
                Aterstall(x.Hwnd, x.OrigExStil, x.OrigHadeAlfa, x.OrigAlfa);
            }
            lista.Remove(x);
            if (senaste == x) senaste = lista.LastOrDefault();
            Spara(); Signalera();
        }

        public void LossaAlla() { foreach (var x in lista.ToList()) Lossa(x); }

        static void Aterstall(IntPtr h, int exStil, bool hadeAlfa, byte alfa)
        {
            Win32.SetWindowLong(h, Win32.GWL_EXSTYLE, exStil);
            if ((exStil & Win32.WS_EX_LAYERED) != 0 && hadeAlfa) Win32.SetLayeredWindowAttributes(h, 0, alfa, Win32.LWA_ALPHA);
            Win32.SetWindowPos(h, (exStil & Win32.WS_EX_TOPMOST) != 0 ? Win32.HWND_TOPMOST : Win32.HWND_NOTOPMOST, 0, 0, 0, 0,
                Win32.SWP_NOMOVE | Win32.SWP_NOSIZE | Win32.SWP_NOACTIVATE | Win32.SWP_FRAMECHANGED);
            var std = Win32.DWMWA_COLOR_DEFAULT;
            try { Win32.DwmSetWindowAttribute(h, Win32.DWMWA_BORDER_COLOR, ref std, 4); } catch { }
            Win32.RedrawWindow(h, IntPtr.Zero, IntPtr.Zero, Win32.RDW_INVALIDATE | Win32.RDW_ERASE | Win32.RDW_FRAME | Win32.RDW_ALLCHILDREN);
        }

        // Sätter stil och genomskinlighet efter x.Procent och x.KlickaIgenom.
        void Tillampa(Hanterat x)
        {
            bool alfa = x.Procent < 100 && x.KanAlfa;
            int stil = x.OrigExStil | Win32.WS_EX_TOPMOST;
            if (alfa || x.KlickaIgenom) stil |= Win32.WS_EX_LAYERED;
            if (x.KlickaIgenom) stil |= Win32.WS_EX_TRANSPARENT; else stil &= ~Win32.WS_EX_TRANSPARENT;
            if (!x.OrigLagrad && !alfa && !x.KlickaIgenom) stil &= ~Win32.WS_EX_LAYERED;
            Win32.SetWindowLong(x.Hwnd, Win32.GWL_EXSTYLE, stil);
            if ((stil & Win32.WS_EX_LAYERED) != 0 && x.KanAlfa)
                Win32.SetLayeredWindowAttributes(x.Hwnd, 0, (byte)Math.Round(Math.Min(100, x.Procent) * 2.55), Win32.LWA_ALPHA);
            Win32.SetWindowPos(x.Hwnd, Win32.HWND_TOPMOST, 0, 0, 0, 0, Win32.SWP_NOMOVE | Win32.SWP_NOSIZE | Win32.SWP_NOACTIVATE | Win32.SWP_FRAMECHANGED);
            if ((stil & Win32.WS_EX_LAYERED) == 0)
                Win32.RedrawWindow(x.Hwnd, IntPtr.Zero, IntPtr.Zero, Win32.RDW_INVALIDATE | Win32.RDW_ERASE | Win32.RDW_FRAME | Win32.RDW_ALLCHILDREN);
        }

        public string SattProcent(Hanterat x, int procent)
        {
            if (x == null) return null;
            if (!x.KanAlfa) return Sprak.S("Det här fönstret ritar sin egen genomskinlighet och kan inte tonas.", "This window draws its own transparency and can't be faded.");
            x.Procent = Math.Max(10, Math.Min(100, procent)); senaste = x;
            Tillampa(x); Signalera();
            return null;
        }

        public void SattKlickaIgenom(Hanterat x, bool pa)
        {
            if (x == null) return;
            x.KlickaIgenom = pa; senaste = x;
            Tillampa(x); Spara(); Signalera();
        }

        // Hörn i ordning: nere höger, uppe höger, uppe vänster, nere vänster, tillbaka till egen plats.
        public void NastaHorn(Hanterat x)
        {
            if (x == null) return;
            senaste = x;
            if (Win32.IsIconic(x.Hwnd) || Win32.IsZoomed(x.Hwnd)) Win32.ShowWindow(x.Hwnd, Win32.SW_RESTORE);
            if (x.Horn == -1) { Win32.GetWindowRect(x.Hwnd, out x.OrigRect); x.HarOrigRect = true; }
            x.Horn = x.Horn >= 3 ? -1 : x.Horn + 1;
            if (x.Horn == -1) { if (x.HarOrigRect) FlyttaTill(x, x.OrigRect); }
            else SattHorn(x, x.Horn);
            Spara(); Signalera();
        }

        public void SattHorn(Hanterat x, int horn)
        {
            IntPtr h = x.Hwnd;
            Win32.RECT r, ram, kl;
            Win32.GetWindowRect(h, out r);
            if (Win32.DwmGetWindowAttribute(h, Win32.DWMWA_EXTENDED_FRAME_BOUNDS, out ram, 16) != 0) ram = r;
            Win32.GetClientRect(h, out kl);
            // Osynlig kant runt fönstret (Windows 10/11 har några pixlar som inte syns).
            int iv = ram.Left - r.Left, io = ram.Top - r.Top, ih = r.Right - ram.Right, iu = r.Bottom - ram.Bottom;
            var yta = Win32.Arbetsyta(h);
            double skala = Win32.Dpi(h) / 96.0;
            int marg = (int)(16 * skala);
            int vb = ram.W, vh = ram.H;
            if (vb > yta.W * 0.45 || vh > yta.H * 0.6)
            {
                // Stort fönster: gör det lagom stort (30 % av skärmens bredd) med bild i 16:9.
                vb = (int)(yta.W * 0.30);
                int titel = Math.Max(ram.H - kl.H, (int)(32 * skala));
                vh = vb * 9 / 16 + titel;
            }
            int x0 = (horn == 2 || horn == 3) ? yta.Left + marg : yta.Right - marg - vb;
            int y0 = (horn == 1 || horn == 2) ? yta.Top + marg : yta.Bottom - marg - vh;
            Win32.SetWindowPos(h, Win32.HWND_TOPMOST, x0 - iv, y0 - io, vb + iv + ih, vh + io + iu, Win32.SWP_NOACTIVATE);
            x.Horn = horn;
        }

        static void FlyttaTill(Hanterat x, Win32.RECT r)
        {
            Win32.SetWindowPos(x.Hwnd, Win32.HWND_TOPMOST, r.Left, r.Top, r.W, r.H, Win32.SWP_NOACTIVATE);
        }

        // Minimerar alla fästa fönster, eller visar dem igen.
        public bool VaxlaDolj()
        {
            Stada();
            bool doljer = lista.Any(x => !Win32.IsIconic(x.Hwnd));
            foreach (var x in lista)
            {
                if (doljer && !Win32.IsIconic(x.Hwnd)) { Win32.ShowWindow(x.Hwnd, Win32.SW_SHOWMINNOACTIVE); x.MinimeradAvOss = true; }
                else if (!doljer && x.MinimeradAvOss)
                {
                    Win32.ShowWindow(x.Hwnd, Win32.SW_SHOWNOACTIVATE); x.MinimeradAvOss = false;
                    Win32.SetWindowPos(x.Hwnd, Win32.HWND_TOPMOST, 0, 0, 0, 0, Win32.SWP_NOMOVE | Win32.SWP_NOSIZE | Win32.SWP_NOACTIVATE);
                }
            }
            Signalera();
            return doljer;
        }

        // Tar bort fönster som har stängts.
        public void Stada()
        {
            if (lista.RemoveAll(x => !Win32.IsWindow(x.Hwnd)) > 0)
            {
                if (senaste != null && !lista.Contains(senaste)) senaste = lista.LastOrDefault();
                Spara(); Signalera();
            }
        }

        void Signalera() { var a = Andrat; if (a != null) a(); }

        // ---- Säkerhetsnät: om Overglass skulle krascha återställs fönstren nästa gång programmet startar. ----
        void Spara()
        {
            if (tillstandsfil == null) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(tillstandsfil));
                File.WriteAllLines(tillstandsfil, lista.Select(x => string.Join(";",
                    x.Hwnd.ToInt64(), x.Pid, x.Klass, x.OrigExStil, x.OrigHadeAlfa ? 1 : 0, x.OrigAlfa,
                    x.HarOrigRect && x.Horn >= 0 ? x.OrigRect.Left + "," + x.OrigRect.Top + "," + x.OrigRect.W + "," + x.OrigRect.H : "")).ToArray());
            }
            catch { }
        }

        public int AterstallEfterKrasch()
        {
            int n = 0;
            if (tillstandsfil == null || !File.Exists(tillstandsfil)) return 0;
            try
            {
                foreach (var rad in File.ReadAllLines(tillstandsfil))
                {
                    var d = rad.Split(';');
                    if (d.Length < 6) continue;
                    var h = new IntPtr(long.Parse(d[0]));
                    // Kontrollera att det är samma fönster (handtag återanvänds av Windows).
                    if (!Win32.IsWindow(h) || Win32.ProcessId(h).ToString() != d[1] || Win32.Klass(h) != d[2]) continue;
                    var plats = d.Length > 6 ? d[6].Split(',') : new string[0];
                    if (plats.Length == 4)
                        Win32.SetWindowPos(h, IntPtr.Zero, int.Parse(plats[0]), int.Parse(plats[1]), int.Parse(plats[2]), int.Parse(plats[3]), Win32.SWP_NOZORDER | Win32.SWP_NOACTIVATE);
                    Aterstall(h, int.Parse(d[3]), d[4] == "1", byte.Parse(d[5]));
                    n++;
                }
                File.Delete(tillstandsfil);
            }
            catch { }
            return n;
        }
    }
}
