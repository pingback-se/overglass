using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Overglass
{
    public class Installningsfonster : Form
    {
        public static readonly Color Bg = Color.FromArgb(15, 13, 26), Kort = Color.FromArgb(25, 22, 41), Kant = Color.FromArgb(48, 42, 78),
            Ljus = Color.FromArgb(236, 233, 255), Dampad = Color.FromArgb(154, 148, 192), Violett = Color.FromArgb(139, 124, 246), Cyan = Color.FromArgb(94, 224, 240);

        readonly App app;
        readonly Panel lista = new Panel();
        readonly Label tom = new Label();
        readonly ComboBox valj = new ComboBox();
        readonly TextBox adress = new TextBox();
        readonly Timer uppdatera = new Timer { Interval = 1000 };
        readonly List<Rad> rader = new List<Rad>();
        bool stanger;
        const int B = 560; // innehållets bredd

        class Rad { public Hanterat X; public Panel P; public Label Titel; public TrackBar Reglage; public Label Procent; public CheckBox Klick; public Button Horn; }

        public Installningsfonster(App app)
        {
            this.app = app;
            Text = "Overglass"; Icon = app.Ikon;
            AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96, 96);
            Font = new Font("Segoe UI", 9.75f); BackColor = Bg; ForeColor = Ljus;
            FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
            StartPosition = FormStartPosition.Manual; AutoScroll = true;
            ClientSize = new Size(B + 48, 100);

            int y = 0;
            var huvud = new Huvud { Location = new Point(0, 0), Size = new Size(B + 48, 96) };
            Controls.Add(huvud); y = 110;

            // ---- Fästa fönster ----
            y = Rubrik(Sprak.S("FÄSTA FÖNSTER", "PINNED WINDOWS"), y);
            valj.DropDownStyle = ComboBoxStyle.DropDownList; valj.FlatStyle = FlatStyle.Flat; valj.BackColor = Kort; valj.ForeColor = Ljus;
            valj.SetBounds(24, y, B - 110, 28); valj.DropDown += delegate { FyllVal(); };
            Controls.Add(valj);
            var fast = Knapp(Sprak.S("Fäst", "Pin"), true); fast.SetBounds(24 + B - 100, y - 1, 100, 30);
            fast.Click += delegate { var v = valj.SelectedItem as Val; if (v != null && v.H != IntPtr.Zero) { app.Fast(v.H, false); FyllVal(); } };
            Controls.Add(fast);
            y += 40;
            lista.SetBounds(24, y, B, 150); lista.BackColor = Bg; lista.AutoScroll = true;
            tom.Text = Sprak.S("Inget fönster är fäst än.\nGå till fönstret du vill ha ovanpå och tryck " + Snabbtangenter.BasText + "+T – eller välj det i listan ovan.",
                              "No window is pinned yet.\nGo to the window you want on top and press " + Snabbtangenter.BasText + "+T – or pick it in the list above.");
            tom.ForeColor = Dampad; tom.SetBounds(0, 0, B - 4, 70); tom.TextAlign = ContentAlignment.MiddleCenter;
            lista.Controls.Add(tom);
            Controls.Add(lista);
            y += 162;

            // ---- Öppna i hörnfönster ----
            y = Rubrik(Sprak.S("ÖPPNA I HÖRNFÖNSTER", "OPEN IN A CORNER WINDOW"), y);
            int x = 24;
            foreach (var f in Oppna.Forval)
            {
                var url = f[1]; var k = Knapp(f[0], false);
                k.SetBounds(x, y, (B - 24) / 4, 32); k.Click += delegate { app.OppnaIHorn(url); };
                Controls.Add(k); x += (B - 24) / 4 + 8;
            }
            y += 42;
            adress.SetBounds(24, y + 1, B - 110, 28); adress.BackColor = Kort; adress.ForeColor = Ljus; adress.BorderStyle = BorderStyle.FixedSingle;
            adress.Font = new Font("Segoe UI", 10.5f);
            Controls.Add(adress);
            var oppna = Knapp(Sprak.S("Öppna", "Open"), true); oppna.SetBounds(24 + B - 100, y, 100, 30);
            oppna.Click += delegate { app.OppnaIHorn(adress.Text); };
            adress.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; app.OppnaIHorn(adress.Text); } };
            Controls.Add(oppna);
            y += 38;
            y = Hjalp(Sprak.S("Öppnas som ett eget fönster i Microsoft Edge, där du är inloggad som vanligt. Filmen spelas av Edge – även kopieringsskyddad film som Netflix. Overglass läser aldrig själva bilden.",
                             "Opens as a separate Microsoft Edge window, signed in as usual. Edge plays the video – including copy-protected video like Netflix. Overglass never reads the picture."), y);

            // ---- Kortkommandon ----
            y = Rubrik(Sprak.S("KORTKOMMANDON", "SHORTCUTS") + "  ·  " + Snabbtangenter.BasText + " +", y);
            foreach (var kk in App.Kortkommandon)
            {
                var tangent = new Label { Text = kk[0] == "Mellanslag" ? Sprak.S("Mellanslag", "Space") : kk[0], ForeColor = Cyan, Font = new Font("Consolas", 10f, FontStyle.Bold), AutoSize = false };
                tangent.SetBounds(24, y, 120, 22); Controls.Add(tangent);
                var vad = new Label { Text = Sprak.S(kk[1], kk[2]), ForeColor = Ljus, AutoSize = false };
                vad.SetBounds(150, y, B - 126, 22); Controls.Add(vad);
                y += 24;
            }
            if (app.MisslyckadeTangenter.Count > 0)
            {
                y += 4;
                y = Hjalp("⚠ " + Sprak.S("Upptagna av ett annat program: ", "Taken by another program: ") + string.Join(", ", app.MisslyckadeTangenter), y, Color.FromArgb(255, 176, 92));
            }
            y = Hjalp(Sprak.S("Klicka igenom: musen går rakt igenom fönstret till det som ligger under – bra när du spelar. Spel måste köras i fönster utan kant (borderless), inte exklusiv helskärm.",
                             "Click-through: the mouse goes straight through the window to what's underneath – great while gaming. Games must run borderless, not exclusive fullscreen."), y + 6);

            // ---- Fot ----
            y += 6;
            var start = new CheckBox { Text = Sprak.S("Starta Overglass med Windows", "Start Overglass with Windows"), ForeColor = Ljus, AutoSize = true, FlatStyle = FlatStyle.Flat };
            start.Location = new Point(24, y);
            start.Enabled = App.KanAutostart;
            if (App.KanAutostart) start.Checked = App.Autostart;
            start.CheckedChanged += delegate { try { App.Autostart = start.Checked; } catch (Exception ex) { Osd.Visa(ex.Message, Handle); } };
            Controls.Add(start);
            var avsluta = Knapp(Sprak.S("Avsluta Overglass", "Quit Overglass"), false); avsluta.SetBounds(24 + B - 160, y - 4, 160, 30);
            avsluta.Click += delegate { app.Avsluta(); };
            Controls.Add(avsluta);
            y += 40;
            var lank = new LinkLabel { Text = Sprak.S("Overglass " + Sprak.Version + " · gratis och öppen källkod\nVi bygger också system och hemsidor åt företag: pingback.se", "Overglass " + Sprak.Version + " · free and open source\nWe also build systems and websites for businesses: pingback.se"),
                AutoSize = true, LinkColor = Violett, ActiveLinkColor = Cyan, ForeColor = Dampad, Location = new Point(24, y) };
            lank.LinkArea = new LinkArea(lank.Text.Length - "pingback.se".Length, "pingback.se".Length);
            lank.LinkClicked += delegate { try { Process.Start("https://pingback.se/"); } catch { } };
            Controls.Add(lank);
            y += 56;

            var sk = Screen.FromPoint(Cursor.Position).WorkingArea;
            ClientSize = new Size(B + 48, Math.Min(y, sk.Height - 60));

            Load += delegate
            {
                var yta = Screen.FromPoint(Cursor.Position).WorkingArea;
                if (Height > yta.Height - 20) Height = yta.Height - 20;
                Location = new Point(yta.Left + (yta.Width - Width) / 2, yta.Top + Math.Max(10, (yta.Height - Height) / 2));
            };
            uppdatera.Tick += delegate { Uppdatera(); };
            app.M.Andrat += Markera;
            VisibleChanged += delegate { if (Visible) { FyllVal(); Uppdatera(); uppdatera.Start(); } else uppdatera.Stop(); };
        }

        bool andrat = true;
        void Markera() { andrat = true; if (Visible && !IsDisposed) BeginInvoke((Action)Uppdatera); }

        int Rubrik(string t, int y)
        {
            var l = new Label { Text = t, ForeColor = Violett, Font = new Font("Segoe UI Semibold", 9f), AutoSize = false };
            l.SetBounds(24, y, B, 20); Controls.Add(l);
            return y + 26;
        }

        int Hjalp(string t, int y, Color? farg = null)
        {
            var l = new Label { Text = t, ForeColor = farg ?? Dampad, AutoSize = false, Font = new Font("Segoe UI", 9f) };
            using (var g = CreateGraphics())
            {
                var h = TextRenderer.MeasureText(g, t, l.Font, new Size(B, 1000), TextFormatFlags.WordBreak).Height;
                l.SetBounds(24, y, B, h + 4);
            }
            Controls.Add(l);
            return y + l.Height + 12;
        }

        public static Button Knapp(string t, bool primar)
        {
            var k = new Button { Text = t, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, UseVisualStyleBackColor = false };
            k.BackColor = primar ? Violett : Kort; k.ForeColor = primar ? Color.White : Ljus;
            k.FlatAppearance.BorderColor = primar ? Violett : Kant;
            k.FlatAppearance.MouseOverBackColor = primar ? Color.FromArgb(160, 148, 250) : Color.FromArgb(38, 34, 62);
            if (primar) k.Font = new Font("Segoe UI Semibold", 9.75f);
            return k;
        }

        class Val { public IntPtr H; public string T; public override string ToString() { return T; } }

        void FyllVal()
        {
            var fore = valj.SelectedItem as Val;
            valj.Items.Clear();
            valj.Items.Add(new Val { H = IntPtr.Zero, T = Sprak.S("Välj ett fönster att fästa…", "Choose a window to pin…") });
            foreach (var h in Program.OppnaFonster().Where(h => app.M.Hitta(h) == null))
                valj.Items.Add(new Val { H = h, T = Program.Beskriv(h) });
            valj.SelectedIndex = 0;
            if (fore != null) for (int i = 1; i < valj.Items.Count; i++) if (((Val)valj.Items[i]).H == fore.H) valj.SelectedIndex = i;
        }

        public void FokusAdress() { adress.Focus(); adress.SelectAll(); }

        // ---- Listan med fästa fönster ----
        bool uppdaterar;
        void Uppdatera()
        {
            if (IsDisposed) return;
            var nu = app.M.Lista;
            if (andrat || nu.Count != rader.Count || nu.Where((x, i) => rader[i].X != x).Any())
            {
                andrat = false;
                if (nu.Count != rader.Count || nu.Where((x, i) => rader[i].X != x).Any()) ByggRader(nu);
            }
            uppdaterar = true;
            foreach (var r in rader)
            {
                var t = r.X.Titel; if (r.Titel.Text != t) r.Titel.Text = t;
                if (!r.Reglage.Capture && r.Reglage.Value != r.X.Procent) r.Reglage.Value = r.X.Procent;
                r.Procent.Text = r.X.Procent + " %";
                r.Reglage.Enabled = r.X.KanAlfa;
                if (r.Klick.Checked != r.X.KlickaIgenom) r.Klick.Checked = r.X.KlickaIgenom;
                r.Horn.Text = Sprak.S("Hörn", "Corner") + (r.X.Horn >= 0 ? " " + "↘↗↖↙"[r.X.Horn] : "");
            }
            uppdaterar = false;
            tom.Visible = rader.Count == 0;
        }

        void ByggRader(IList<Hanterat> nu)
        {
            lista.SuspendLayout();
            foreach (var r in rader) { lista.Controls.Remove(r.P); r.P.Dispose(); }
            rader.Clear();
            int y = 0;
            foreach (var x in nu)
            {
                var xx = x;
                var r = new Rad { X = x, P = new KortPanel() };
                r.P.SetBounds(0, y, B - (nu.Count > 3 ? 20 : 2), 64);
                r.Titel = new Label { AutoSize = false, AutoEllipsis = true, ForeColor = Ljus, BackColor = Color.Transparent, Font = new Font("Segoe UI Semibold", 9.75f) };
                r.Titel.SetBounds(14, 8, r.P.Width - 28, 20);
                r.Reglage = new TrackBar { Minimum = 10, Maximum = 100, SmallChange = 10, LargeChange = 10, TickFrequency = 10, TickStyle = TickStyle.None, AutoSize = false, BackColor = Kort };
                r.Reglage.SetBounds(8, 32, 170, 26);
                r.Reglage.ValueChanged += delegate { if (!uppdaterar) { app.M.SattProcent(xx, r.Reglage.Value / 10 * 10); r.Procent.Text = xx.Procent + " %"; } };
                r.Procent = new Label { AutoSize = false, ForeColor = Dampad, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft };
                r.Procent.SetBounds(180, 33, 50, 22);
                r.Klick = new CheckBox { Text = Sprak.S("Klicka igenom", "Click-through"), ForeColor = Ljus, BackColor = Color.Transparent, AutoSize = true, FlatStyle = FlatStyle.Flat };
                r.Klick.Location = new Point(236, 35);
                r.Klick.CheckedChanged += delegate { if (!uppdaterar && r.Klick.Checked != xx.KlickaIgenom) app.VaxlaKlick(xx); };
                r.Horn = Knapp(Sprak.S("Hörn", "Corner"), false); r.Horn.SetBounds(r.P.Width - 168, 31, 74, 26);
                r.Horn.Click += delegate { app.Horn(xx); };
                var lossa = Knapp(Sprak.S("Lossa", "Unpin"), false); lossa.SetBounds(r.P.Width - 88, 31, 74, 26);
                lossa.Click += delegate { app.M.Lossa(xx); };
                r.P.Controls.AddRange(new Control[] { r.Titel, r.Reglage, r.Procent, r.Klick, r.Horn, lossa });
                lista.Controls.Add(r.P);
                rader.Add(r);
                y += 72;
            }
            lista.ResumeLayout();
        }

        public void Stang() { stanger = true; uppdatera.Stop(); app.M.Andrat -= Markera; Close(); }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Krysset döljer bara fönstret – Overglass fortsätter i aktivitetsfältet.
            if (!stanger && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); return; }
            base.OnFormClosing(e);
        }

        class KortPanel : Panel
        {
            public KortPanel() { DoubleBuffered = true; BackColor = Kort; }
            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = new Pen(Kant)) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
                using (var b = new LinearGradientBrush(new Point(0, 0), new Point(0, Height), Violett, Cyan)) e.Graphics.FillRectangle(b, 0, 0, 3, Height);
            }
        }

        // Rubriken: programikonen, namnet och en kort förklaring.
        class Huvud : Control
        {
            public Huvud() { DoubleBuffered = true; }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                using (var b = new LinearGradientBrush(ClientRectangle, Color.FromArgb(30, 24, 58), Bg, LinearGradientMode.Vertical)) g.FillRectangle(b, ClientRectangle);
                var form = FindForm(); float s = DeviceDpi / 96f;
                if (form != null && form.Icon != null) using (var ik = new Icon(form.Icon, (int)(48 * s), (int)(48 * s))) g.DrawIcon(ik, new Rectangle((int)(24 * s), (int)(22 * s), (int)(48 * s), (int)(48 * s)));
                using (var f = new Font("Segoe UI Semibold", 18f)) TextRenderer.DrawText(g, "Overglass", f, new Point((int)(84 * s), (int)(16 * s)), Ljus);
                using (var f = new Font("Segoe UI", 9.75f))
                    TextRenderer.DrawText(g, Sprak.S("Lägg ett fönster ovanpå allt – genomskinligt och klickbart igenom.", "Keep any window on top – see-through and click-through."), f, new Point((int)(86 * s), (int)(52 * s)), Dampad);
            }
        }
    }
}
