using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace Overglass
{
    // Öppnar en sajt som ett eget fönster i Microsoft Edge (eller Chrome) och lämnar över fönstret till Overglass.
    // Filmen spelas av webbläsaren – med dess inloggning och kopieringsskydd – Overglass läser aldrig själva bilden.
    public static class Oppna
    {
        public static readonly string[][] Forval =
        {
            new[] { "YouTube", "https://www.youtube.com/" },
            new[] { "Netflix", "https://www.netflix.com/browse" },
            new[] { "Twitch", "https://www.twitch.tv/" },
            new[] { "SVT Play", "https://www.svtplay.se/" },
        };

        public static string HittaWebblasare()
        {
            foreach (var namn in new[] { "msedge.exe", "chrome.exe" })
            {
                foreach (var rot in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine })
                {
                    try
                    {
                        using (var k = rot.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + namn))
                        {
                            var v = k != null ? k.GetValue(null) as string : null;
                            if (!string.IsNullOrEmpty(v) && File.Exists(v.Trim('"'))) return v.Trim('"');
                        }
                    }
                    catch { }
                }
            }
            var std = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Microsoft\Edge\Application\msedge.exe");
            return File.Exists(std) ? std : null;
        }

        public static string Normalisera(string adress)
        {
            adress = (adress ?? "").Trim();
            if (adress.Length == 0) return null;
            if (!adress.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !adress.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                adress = "https://" + adress;
            Uri u;
            return Uri.TryCreate(adress, UriKind.Absolute, out u) && (u.Scheme == "http" || u.Scheme == "https") ? u.AbsoluteUri : null;
        }

        static HashSet<IntPtr> SynligaFonster()
        {
            var s = new HashSet<IntPtr>();
            Win32.EnumWindows(delegate(IntPtr h, IntPtr l) { if (Win32.IsWindowVisible(h)) s.Add(h); return true; }, IntPtr.Zero);
            return s;
        }

        // Startar webbläsaren och väntar (högst 20 s) på det nya fönstret.
        public static string Starta(string adress, Action<IntPtr> klar)
        {
            var url = Normalisera(adress);
            if (url == null) return Sprak.S("Det ser inte ut som en webbadress.", "That doesn't look like a web address.");
            var wb = HittaWebblasare();
            if (wb == null) return Sprak.S("Hittar varken Microsoft Edge eller Chrome.", "Couldn't find Microsoft Edge or Chrome.");
            var fore = SynligaFonster();
            try { Process.Start(new ProcessStartInfo(wb, "--app=\"" + url + "\" --window-size=960,600") { UseShellExecute = false }); }
            catch (Exception e) { return e.Message; }

            var t = new Timer { Interval = 250 }; var start = DateTime.Now;
            t.Tick += delegate
            {
                IntPtr hittad = IntPtr.Zero;
                foreach (var h in SynligaFonster())
                {
                    if (fore.Contains(h) || Win32.GetWindow(h, Win32.GW_OWNER) != IntPtr.Zero) continue;
                    if (Win32.Klass(h) == "Chrome_WidgetWin_1" && Win32.Titel(h).Length > 0) { hittad = h; break; }
                }
                if (hittad != IntPtr.Zero || (DateTime.Now - start).TotalSeconds > 20)
                {
                    t.Stop(); t.Dispose();
                    if (hittad != IntPtr.Zero) klar(hittad);
                    else Osd.Visa(Sprak.S("Fönstret öppnades inte – prova igen.", "The window didn't open – try again."), IntPtr.Zero);
                }
            };
            t.Start();
            return null;
        }
    }
}
