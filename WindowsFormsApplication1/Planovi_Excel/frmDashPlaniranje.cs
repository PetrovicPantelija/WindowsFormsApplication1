using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using WindowsFormsApplication1.UI.Dashboard;
using C = WindowsFormsApplication1.UI.Dashboard.DashCrtez;

namespace WindowsFormsApplication1.Planovi_Excel
{
    // ZAH-018: dashboard planiranja. Samo pregled, ništa se ne upisuje u bazu.
    // Klik na vrstu naloga filtrira ostale kartice o nalozima; ponovni klik poništava filter.
    public class frmDashPlaniranje : Form
    {
        private const int MinSirina = 960, MinVisina = 720;

        private PodaciPlaniranja podaci = new PodaciPlaniranja();
        private Pregled pregled;
        private DateTime osvezeno = DateTime.MinValue;
        private string greska;
        private bool ucitava;
        private int dana = 90;
        private string vrsta;

        private readonly Timer animacija = new Timer { Interval = 16 };
        private readonly Timer osvezavanje = new Timer { Interval = 5 * 60 * 1000 };
        private readonly ToolTip savet = new ToolTip();
        private DateTime animPocetak;
        private float anim = 1f;
        private string preko;
        private readonly List<KeyValuePair<RectangleF, string>> polja = new List<KeyValuePair<RectangleF, string>>();
        private readonly Dictionary<string, string> opisi = new Dictionary<string, string>();

        public frmDashPlaniranje()
        {
            Text = "Dashboard planiranja";
            Name = "frmDashPlaniranje";
            ClientSize = new Size(600, 400);
            BackColor = C.Pozadina;
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw, true);
            AutoScroll = true;
            AutoScrollMinSize = new Size(MinSirina, MinVisina);
            pregled = DashPlaniranjePravila.Izracunaj(podaci, dana, null);

            animacija.Tick += (s, e) =>
            {
                anim = Math.Min(1f, (float)((DateTime.Now - animPocetak).TotalMilliseconds / 700.0));
                if (anim >= 1f) animacija.Stop();
                Invalidate();
            };
            osvezavanje.Tick += (s, e) => { if (Visible) Ucitaj(); };
            Load += (s, e) => { Ucitaj(); osvezavanje.Start(); };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animacija.Dispose();
                osvezavanje.Dispose();
                savet.Dispose();
            }
            base.Dispose(disposing);
        }

        private async void Ucitaj()
        {
            if (ucitava) return;
            ucitava = true;
            Invalidate();
            try
            {
                var p = await Task.Run(() => DashPlaniranjeServis.Ucitaj());
                if (IsDisposed) return;
                Postavi(p);
            }
            catch (Exception ex)
            {
                if (IsDisposed) return;
                greska = "Podaci nisu učitani: " + ex.Message;
            }
            finally
            {
                ucitava = false;
                if (!IsDisposed) Invalidate();
            }
        }

        private void Postavi(PodaciPlaniranja p)
        {
            podaci = p;
            osvezeno = DateTime.Now;
            greska = p.Greske.Count == 0 ? null : "Deo podataka nije učitan (" + string.Join(", ", p.Greske.Select(g => g.Split(':')[0])) + ")";
            if (vrsta != null && !p.Otvoreni.Any(n => n.Vrsta == vrsta)) vrsta = null;
            Preracunaj();
        }

        private void Preracunaj()
        {
            pregled = DashPlaniranjePravila.Izracunaj(podaci, dana, vrsta);
            animPocetak = DateTime.Now;
            anim = SystemInformation.UIEffectsEnabled ? 0f : 1f;
            if (anim < 1f) animacija.Start();
            Invalidate();
        }

        private float Rast { get { return 1f - (float)Math.Pow(1 - anim, 3); } }

        private string Period { get { return dana == 30 ? "poslednjih 30 dana" : dana == 90 ? "poslednjih 90 dana" : "poslednjih 12 meseci"; } }

        // ================= CRTANJE =================
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.TranslateTransform(AutoScrollPosition.X, AutoScrollPosition.Y);
            polja.Clear();
            opisi.Clear();

            const float M = 24, R = 16;
            float W = Math.Max(ClientSize.Width, MinSirina), H = Math.Max(ClientSize.Height, MinVisina);
            float unutra = W - 2 * M;

            Zaglavlje(g, M, 14, unutra);

            float y = 88, hk = 104, wk = (unutra - 3 * R) / 4f;
            var p = pregled;
            Kpi(g, M, y, wk, hk, "Otvoreni radni nalozi", N(p.Otvorenih),
                "preostalo za izradu: " + N((double)p.Preostalo), true, false);
            Kpi(g, M + (wk + R), y, wk, hk, "Izrađeno / planirano", p.Planirano == 0 ? "–" : p.Procenat + "%",
                N((double)p.Izradjeno) + " / " + N((double)p.Planirano) + (podaci.SkartUcitan ? " · škart " + N((double)p.Skart) : ""), false, false);
            Kpi(g, M + 2 * (wk + R), y, wk, hk, "Nalozi u kašnjenju", N(p.UKasnjenju),
                Udeo(p.UKasnjenju, p.Otvorenih) + " otvorenih, rok je prošao", false, p.UKasnjenju > 0);
            Kpi(g, M + 3 * (wk + R), y, wk, hk, "Sati zastoja", N(p.SatiZastoja),
                N(p.BrojZastoja) + " zaustavljanja, " + Period, false, false);

            float yr = y + hk + R;
            float h = (H - yr - M - R) / 2f;
            float w1 = (unutra - 2 * R) * 0.31f, w2 = (unutra - 2 * R) * 0.27f, w3 = unutra - 2 * R - w1 - w2;

            KarticaVrste(g, new RectangleF(M, yr, w1, h));
            KarticaStatus(g, new RectangleF(M + w1 + R, yr, w2, h));
            KarticaMeseci(g, new RectangleF(M + w1 + w2 + 2 * R, yr, w3, h));

            float yr3 = yr + h + R;
            float s = (unutra - 2 * R) / 3f;
            KarticaKasnjenje(g, new RectangleF(M, yr3, s, h));
            KarticaLista(g, new RectangleF(M + s + R, yr3, s, h), "Zastoji po razlogu", "sati, " + Period, p.PoRazlogu, "r:");
            KarticaLista(g, new RectangleF(M + 2 * (s + R), yr3, s, h), "Radni centri po zastoju", "sati, " + Period, p.PoCentru, "c:");
        }

        private static string N(double v) { return v.ToString("N0"); }

        private static string Udeo(double deo, double ukupno)
        {
            return ukupno == 0 ? "0%" : Math.Round(100.0 * deo / ukupno).ToString("0") + "%";
        }

        private void Zaglavlje(Graphics g, float x, float y, float sirina)
        {
            DateTime d = DateTime.Now;
            string[] dani = { "nedelja", "ponedeljak", "utorak", "sreda", "četvrtak", "petak", "subota" };
            string pozdrav = d.Hour < 11 ? "Dobro jutro" : d.Hour < 18 ? "Dobar dan" : "Dobro veče";
            C.Pisi(g, pozdrav, C.FPozdrav, C.Tekst, x, y, 320, 32, C.Levo);
            C.Pisi(g, dani[(int)d.DayOfWeek] + ", " + d.ToString("dd.MM.yyyy") + " · planiranje", C.FTekst, C.Slab, x, y + 34, 320, 22, C.Levo);

            float desno = x + sirina;
            Dugme(g, new RectangleF(desno - 104, y + 6, 104, 34), ucitava ? "Učitavam…" : "⟳  Osveži", "osvezi", false);
            desno -= 116;

            string[] nazivi = { "30 dana", "90 dana", "12 meseci" };
            int[] vrednosti = { 30, 90, 365 };
            for (int i = 2; i >= 0; i--)
            {
                float w = i == 2 ? 92 : 78;
                Dugme(g, new RectangleF(desno - w, y + 6, w, 34), nazivi[i], "p:" + vrednosti[i], dana == vrednosti[i]);
                desno -= w + 6;
            }

            if (vrsta != null)
                Dugme(g, new RectangleF(desno - 176, y + 6, 170, 34), "Vrsta: " + vrsta + "  ✕", "ponisti", true);

            string status = greska ?? (osvezeno == DateTime.MinValue ? "" : "Osveženo " + osvezeno.ToString("HH:mm:ss"));
            C.Pisi(g, status, C.FMali, greska != null ? C.Upozorenje : C.Slab, x + 320, y + 44, sirina - 320, 20, C.Desno);
            if (greska != null) Polje(new RectangleF(x + 320, y + 44, sirina - 320, 20), "greska", string.Join(Environment.NewLine, podaci.Greske));
        }

        private void Dugme(Graphics g, RectangleF r, string tekst, string kljuc, bool izabrano)
        {
            Color boja = izabrano ? C.Glavna : preko == kljuc ? C.Traka : Color.White;
            C.Popuni(g, r, 17, boja);
            if (!izabrano)
                using (var p = C.Zaobljen(r, 17))
                using (var o = new Pen(C.Linija)) g.DrawPath(o, p);
            C.Pisi(g, tekst, C.FNaslov, izabrano ? Color.White : C.Tekst, r.X, r.Y, r.Width, r.Height, C.Sredina);
            polja.Add(new KeyValuePair<RectangleF, string>(r, kljuc));
        }

        private void Polje(RectangleF r, string kljuc, string opis)
        {
            polja.Add(new KeyValuePair<RectangleF, string>(r, kljuc));
            opisi[kljuc] = opis;
        }

        private void Kpi(Graphics g, float x, float y, float w, float h, string naslov, string vrednost, string opis, bool istaknuta, bool upozorenje)
        {
            C.Kartica(g, new RectangleF(x, y, w, h), istaknuta ? C.Glavna : Color.White, !istaknuta);
            Color slab = istaknuta ? Color.FromArgb(214, 222, 210) : C.Slab;
            C.Pisi(g, naslov, C.FNaslov, slab, x + 16, y + 10, w - 32, 20, C.Levo);
            C.Pisi(g, vrednost, C.FVeliki, istaknuta ? Color.White : upozorenje ? C.Upozorenje : C.Tekst, x + 12, y + 30, w - 24, 46, C.Levo);
            C.Pisi(g, opis, C.FMali, slab, x + 16, y + h - 28, w - 24, 18, C.Levo);
            Polje(new RectangleF(x, y, w, h), "kpi:" + naslov, naslov + ": " + vrednost + " (" + opis + ")");
        }

        private void Naslov(Graphics g, RectangleF r, string naslov, string pod, bool tamna)
        {
            C.Kartica(g, r, tamna ? C.Glavna : Color.White, !tamna);
            C.Pisi(g, naslov, C.FNaslov, tamna ? Color.White : C.Tekst, r.X + 16, r.Y + 12, r.Width - 32, 20, C.Levo);
            C.Pisi(g, pod, C.FMali, tamna ? Color.FromArgb(214, 222, 210) : C.Slab, r.X + 16, r.Y + 31, r.Width - 32, 18, C.Levo);
        }

        private void Prazno(Graphics g, RectangleF r, Color boja)
        {
            string t = ucitava && osvezeno == DateTime.MinValue ? "Učitavanje…" : "Nema podataka za prikaz.";
            C.Pisi(g, t, C.FTekst, boja, r.X + 16, r.Y + 62, r.Width - 32, 22, C.Levo);
        }

        private void KarticaVrste(Graphics g, RectangleF r)
        {
            Naslov(g, r, "Otvoreni nalozi po vrsti", "klik na traku filtrira naloge", false);
            var lista = pregled.PoVrsti;
            if (lista.Count == 0) { Prazno(g, r, C.Slab); return; }

            const float red = 28;
            int staje = Math.Max(1, (int)((r.Height - 66) / red));
            int n = Math.Min(lista.Count, lista.Count > staje ? staje - 1 : staje);
            double max = lista[0].Vrednost, ukupno = lista.Sum(s => s.Vrednost);
            float lab = r.Width * 0.30f, broj = 84, traka = r.Width - 32 - lab - broj;
            float y = r.Y + 56;
            for (int i = 0; i < n; i++, y += red)
            {
                var s = lista[i];
                string kljuc = "v:" + s.Naziv;
                var ceo = new RectangleF(r.X + 8, y, r.Width - 16, red - 2);
                if (preko == kljuc) C.Popuni(g, ceo, 8, C.Traka);
                C.Pisi(g, s.Naziv, vrsta == s.Naziv ? C.FNaslov : C.FTekst, C.Tekst, r.X + 16, y, lab - 6, red - 2, C.Levo);
                var t = new RectangleF(r.X + 16 + lab, y + 7, traka, 12);
                C.Popuni(g, t, 6, C.Traka);
                float w = Math.Max(8, (float)(traka * s.Vrednost / max)) * Rast;
                C.Popuni(g, new RectangleF(t.X, t.Y, w, t.Height), 6, vrsta == null || vrsta == s.Naziv ? C.Glavna : C.Linija);
                C.Pisi(g, N(s.Vrednost) + "  " + Udeo(s.Vrednost, ukupno), C.FNaslov, C.Tekst, r.Right - 16 - broj, y, broj, red - 2, C.Desno);
                Polje(ceo, kljuc, s.Naziv + ": " + N(s.Vrednost) + (vrsta == s.Naziv ? " · klik poništava filter" : " · klik filtrira"));
            }
            if (lista.Count > n)
                C.Pisi(g, "+ još " + (lista.Count - n) + " vrsta (" + N(lista.Skip(n).Sum(s => s.Vrednost)) + ")", C.FMali, C.Slab, r.X + 16, y, r.Width - 32, 20, C.Levo);
        }

        private static readonly Color[] Paleta =
        {
            C.Glavna, C.Akcenat, Color.FromArgb(124, 187, 0), Color.FromArgb(150, 160, 145), Color.FromArgb(214, 195, 170)
        };

        private void KarticaStatus(Graphics g, RectangleF r)
        {
            Naslov(g, r, "Po statusu", "otvoreni nalozi (PL, LA, OD)", false);
            var lista = pregled.PoStatusu;
            if (pregled.Otvorenih == 0) { Prazno(g, r, C.Slab); return; }

            int n = Math.Min(lista.Count, Paleta.Length);
            float legenda = n * 22;
            float d = Math.Max(70, Math.Min(r.Width - 60, r.Height - 70 - legenda));
            var krug = new RectangleF(r.X + (r.Width - d) / 2, r.Y + 56, d, d);
            float deb = Math.Max(12, d * 0.13f);
            var luk = new RectangleF(krug.X + deb / 2, krug.Y + deb / 2, d - deb, d - deb);
            float pocetak = -90;
            for (int i = 0; i < n; i++)
            {
                float ugao = (float)(360 * lista[i].Vrednost / pregled.Otvorenih) * Rast;
                if (ugao > 0.5f)
                    using (var o = new Pen(Paleta[i], deb)) g.DrawArc(o, luk, pocetak, Math.Max(0.5f, ugao - (n > 1 ? 1.5f : 0)));
                pocetak += ugao;
            }
            C.Pisi(g, N(pregled.Otvorenih), C.FSredina, C.Tekst, krug.X, krug.Y + d * 0.28f, d, d * 0.3f, C.Sredina);
            C.Pisi(g, "naloga", C.FMali, C.Slab, krug.X, krug.Y + d * 0.55f, d, 18, C.Sredina);

            float y = krug.Bottom + 8;
            for (int i = 0; i < n; i++, y += 22)
            {
                using (var b = new SolidBrush(Paleta[i])) g.FillEllipse(b, r.X + 22, y + 5, 10, 10);
                C.Pisi(g, lista[i].Naziv, C.FTekst, C.Tekst, r.X + 40, y, r.Width - 140, 20, C.Levo);
                C.Pisi(g, N(lista[i].Vrednost) + "  " + Udeo(lista[i].Vrednost, pregled.Otvorenih), C.FNaslov, C.Tekst, r.Right - 116, y, 100, 20, C.Desno);
            }
        }

        private void KarticaMeseci(Graphics g, RectangleF r)
        {
            Naslov(g, r, "Planirano i izrađeno po mesecima", "po planiranom roku naloga · svetlo: planirano, zlatno: izrađeno", true);
            var m = pregled.Meseci;
            double max = m.Count == 0 ? 0 : (double)m.Max(x => Math.Max(x.Planirano, x.Izradjeno));
            if (max == 0) { Prazno(g, r, Color.White); return; }

            float gore = r.Y + 72, dole = r.Bottom - 30;
            float sirina = (r.Width - 24) / m.Count, stub = Math.Min(20, sirina * 0.32f);
            for (int i = 0; i < m.Count; i++)
            {
                float cx = r.X + 12 + sirina * i + sirina / 2;
                float hp = (float)((dole - gore) * (double)m[i].Planirano / max) * Rast;
                float hi = (float)((dole - gore) * (double)m[i].Izradjeno / max) * Rast;
                C.Popuni(g, new RectangleF(cx - stub - 1, dole - hp, stub, hp), 5, Color.FromArgb(105, 255, 255, 255));
                C.Popuni(g, new RectangleF(cx + 1, dole - hi, stub, hi), 5, C.Akcenat);
                if (m[i].Planirano > 0 && sirina >= 40)
                    C.Pisi(g, Math.Round(100m * m[i].Izradjeno / m[i].Planirano) + "%", C.FMali, Color.White, cx - sirina / 2, dole - Math.Max(hp, hi) - 18, sirina, 16, C.Sredina);
                C.Pisi(g, m[i].Pocetak.ToString("MM.yy"), C.FMali, Color.FromArgb(214, 222, 210), cx - sirina / 2, dole + 4, sirina, 18, C.Sredina);
                Polje(new RectangleF(cx - sirina / 2, gore, sirina, dole - gore + 22), "m:" + i,
                    m[i].Pocetak.ToString("MM.yyyy") + " · planirano " + N((double)m[i].Planirano) + ", izrađeno " + N((double)m[i].Izradjeno));
            }
        }

        private void KarticaKasnjenje(Graphics g, RectangleF r)
        {
            Naslov(g, r, "Koliko nalozi kasne", "otvoreni nalozi kojima je prošao rok", false);
            var k = pregled.Kasnjenje;
            if (pregled.UKasnjenju == 0) { Prazno(g, r, C.Slab); return; }

            float gore = r.Y + 74, dole = r.Bottom - 30;
            float sirina = (r.Width - 24) / k.Length, stub = Math.Min(40, sirina * 0.6f);
            int max = k.Max();
            for (int i = 0; i < k.Length; i++)
            {
                float cx = r.X + 12 + sirina * i + sirina / 2;
                float h = Math.Max(4, (dole - gore) * k[i] / max) * Rast;
                C.Popuni(g, new RectangleF(cx - stub / 2, dole - h, stub, h), 7, i == k.Length - 1 ? C.Upozorenje : k[i] == max ? C.Glavna : C.Akcenat);
                C.Pisi(g, N(k[i]), C.FNaslov, C.Tekst, cx - sirina / 2, dole - h - 19, sirina, 18, C.Sredina);
                C.Pisi(g, DashPlaniranjePravila.KasnjenjeNazivi[i], C.FMali, C.Slab, cx - sirina / 2, dole + 4, sirina, 18, C.Sredina);
            }
        }

        private void KarticaLista(Graphics g, RectangleF r, string naslov, string pod, List<RangStavka> lista, string prefiks)
        {
            Naslov(g, r, naslov, pod, false);
            if (lista.Count == 0) { Prazno(g, r, C.Slab); return; }

            const float red = 34;
            int n = Math.Min(lista.Count, Math.Max(1, (int)((r.Height - 74) / red)));
            double max = Math.Max(0.0001, lista[0].Vrednost);
            float y = r.Y + 56;
            for (int i = 0; i < n; i++, y += red)
            {
                var s = lista[i];
                C.Pisi(g, s.Naziv, C.FTekst, C.Tekst, r.X + 16, y, r.Width - 100, 18, C.Levo);
                C.Pisi(g, s.Vrednost.ToString("N1") + " h", C.FNaslov, C.Tekst, r.Right - 88, y, 72, 18, C.Desno);
                var t = new RectangleF(r.X + 16, y + 21, r.Width - 32, 7);
                C.Popuni(g, t, 4, C.Traka);
                C.Popuni(g, new RectangleF(t.X, t.Y, Math.Max(7, (float)(t.Width * s.Vrednost / max)) * Rast, t.Height), 4, i == 0 ? C.Glavna : C.Akcenat);
                Polje(new RectangleF(r.X + 16, y, r.Width - 32, red - 4), prefiks + s.Naziv, s.Naziv + ": " + s.Vrednost.ToString("N1") + " h");
            }
            if (lista.Count > n)
                C.Pisi(g, "+ još " + (lista.Count - n), C.FMali, C.Slab, r.X + 16, r.Bottom - 20, r.Width - 32, 16, C.Levo);
        }

        // ================= MIŠ =================
        private string Pogodi(Point p)
        {
            var l = new PointF(p.X - AutoScrollPosition.X, p.Y - AutoScrollPosition.Y);
            for (int i = polja.Count - 1; i >= 0; i--)
                if (polja[i].Key.Contains(l)) return polja[i].Value;
            return null;
        }

        private static bool MozeKlik(string k)
        {
            return k != null && (k == "osvezi" || k == "ponisti" || k.StartsWith("p:") || k.StartsWith("v:"));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            string k = Pogodi(e.Location);
            if (k == preko) return;
            preko = k;
            Cursor = MozeKlik(k) ? Cursors.Hand : Cursors.Default;
            string opis;
            savet.SetToolTip(this, k != null && opisi.TryGetValue(k, out opis) ? opis : "");
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            Focus();
            string k = Pogodi(e.Location);
            if (!MozeKlik(k)) return;
            if (k == "osvezi") { Ucitaj(); return; }
            if (k == "ponisti") vrsta = null;
            else if (k.StartsWith("p:")) dana = int.Parse(k.Substring(2));
            else vrsta = vrsta == k.Substring(2) ? null : k.Substring(2);
            Preracunaj();
        }
    }
}
