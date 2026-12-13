using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Overglass
{
    // Globala kortkommandon (fungerar även när ett annat program eller spel är i förgrunden).
    public class Snabbtangenter : NativeWindow, IDisposable
    {
        public const uint ALT = 1, CTRL = 2, SKIFT = 4, NOREPEAT = 0x4000;
        public const uint Bas = CTRL | SKIFT | ALT;
        public static string BasText { get { return Sprak.S("Ctrl+Skift+Alt", "Ctrl+Shift+Alt"); } }

        readonly Dictionary<int, Action> atgarder = new Dictionary<int, Action>();
        public readonly List<string> Misslyckade = new List<string>();
        int nastaId = 1;

        public Snabbtangenter() { CreateHandle(new CreateParams()); }

        public bool Registrera(Keys tangent, string namn, Action a)
        {
            int id = nastaId++;
            if (!Win32.RegisterHotKey(Handle, id, Bas | NOREPEAT, (uint)tangent)) { Misslyckade.Add(namn); return false; }
            atgarder[id] = a;
            return true;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312) // WM_HOTKEY
            {
                Action a;
                if (atgarder.TryGetValue(m.WParam.ToInt32(), out a))
                {
                    try { a(); } catch (Exception e) { Osd.Visa(Sprak.S("Fel: ", "Error: ") + e.Message, IntPtr.Zero); }
                }
                return;
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            foreach (var id in atgarder.Keys) Win32.UnregisterHotKey(Handle, id);
            atgarder.Clear();
            DestroyHandle();
        }
    }
}
