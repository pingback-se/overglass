using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Overglass
{
    // Självtest för byggservern:  Overglass.exe --prov <resultatfil>
    // Startar ett provfönster i en egen process, fäster det, provar genomskinlighet, klicka igenom, hörn och lossa,
    // och kontrollerar att fönstret lämnas tillbaka exakt som det var.
    public static class Prov
    {
        public static int Kor(string utfil)
        {
            var p = Process.Start(new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath, "--provfonster") { UseShellExecute = false });
            try { return KorMot(p.Id, utfil); }
            finally { try { p.Kill(); } catch { } }
        }

        static IntPtr FonsterFor(int pid)
        {
            IntPtr hittad = IntPtr.Zero;
            Win32.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (Win32.ProcessId(h) == (uint)pid && Win32.IsWindowVisible(h) && Win32.Titel(h).Length > 0) { hittad = h; return false; }
                return true;
            }, IntPtr.Zero);
            return hittad;
        }

        public static int KorMot(int pid, string utfil)
        {
            var rader = new List<string>();
            bool ok = true;
            Action<bool, string> kolla = (villkor, text) => { rader.Add((villkor ? "OK   " : "FEL  ") + text); if (!villkor) ok = false; };
            try
            {
                IntPtr h = IntPtr.Zero;
                for (int i = 0; i < 50 && h == IntPtr.Zero; i++) { Thread.Sleep(200); h = FonsterFor(pid); }
                kolla(h != IntPtr.Zero, "hittade fönstret för process " + pid);
                if (h != IntPtr.Zero)
                {
                    int fore = Win32.GetWindowLong(h, Win32.GWL_EXSTYLE);
                    Win32.RECT r0; Win32.GetWindowRect(h, out r0);
                    var m = new Hanterare(null);
                    Hanterat x;
                    var fel = m.Fast(h, out x);
                    kolla(fel == null && Win32.Overst(h), "fäst ovanpå " + (fel ?? ""));
                    m.SattProcent(x, 50);
                    uint k, f; byte a;
                    bool lagrad = (Win32.GetWindowLong(h, Win32.GWL_EXSTYLE) & Win32.WS_EX_LAYERED) != 0;
                    kolla(lagrad && Win32.GetLayeredWindowAttributes(h, out k, out a, out f) && Math.Abs(a - 127) <= 1, "synlighet 50 %");
                    m.SattKlickaIgenom(x, true);
                    kolla((Win32.GetWindowLong(h, Win32.GWL_EXSTYLE) & Win32.WS_EX_TRANSPARENT) != 0, "klicka igenom på");
                    m.NastaHorn(x);
                    Win32.RECT r1; Win32.GetWindowRect(h, out r1); var yta = Win32.Arbetsyta(h);
                    kolla(r1.Right > yta.Right - 200 && r1.Bottom > yta.Bottom - 200, "hörn nere till höger (" + r1.Left + "," + r1.Top + " " + r1.W + "x" + r1.H + ")");
                    m.Lossa(x);
                    Win32.RECT r2; Win32.GetWindowRect(h, out r2);
                    kolla(Win32.GetWindowLong(h, Win32.GWL_EXSTYLE) == fore, string.Format("stilen återställd (0x{0:X})", fore));
                    kolla(r2.Left == r0.Left && r2.Top == r0.Top && r2.W == r0.W && r2.H == r0.H, "platsen återställd");
                }
            }
            catch (Exception e) { kolla(false, "undantag: " + e.Message); }
            rader.Add(ok ? "SELFTEST OK" : "SELFTEST FAILED");
            File.WriteAllLines(utfil, rader.ToArray());
            return ok ? 0 : 1;
        }
    }
}
