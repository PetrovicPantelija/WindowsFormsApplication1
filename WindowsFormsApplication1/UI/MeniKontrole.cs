using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace WindowsFormsApplication1
{
    // Zajedničke kontrole menija: korisnik i sat u zaglavlju, „Odjava“ i „Skupi meni“ na dnu bočnog menija.

    // Prijavljeni korisnik (krug sa inicijalima, ime) i sat sa datumom.
    public class KorisnikSat : Control
    {
        private static readonly string[] Dani = { "ned", "pon", "uto", "sre", "čet", "pet", "sub" };
        private static readonly Font FIme = new Font("Segoe UI Semibold", 9.75F);
        private static readonly Font FMalo = new Font("Segoe UI", 8.25F);
        private static readonly Font FSat = new Font("Segoe UI Semibold", 13F);

        private readonly string ime;
        private readonly Timer sat = new Timer { Interval = 5000 };
        private string prikazano = "";

        public KorisnikSat(string korisnickoIme)
        {
            ime = ImeZaPrikaz(korisnickoIme);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Color.White;
            Size = new Size(280, 44);
            sat.Tick += (s, e) => { if (DateTime.Now.ToString("HH:mm") != prikazano) Invalidate(); };
            sat.Start();
        }

        // "prezime.ime" sa prijave se prikazuje kao "Ime Prezime".
        public static string ImeZaPrikaz(string korisnik)
        {
            string[] delovi = (korisnik ?? "").Trim().Split(new[] { '.', '_', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < delovi.Length; i++)
                delovi[i] = char.ToUpper(delovi[i][0], CultureInfo.CurrentCulture) + delovi[i].Substring(1);
            Array.Reverse(delovi);
            return string.Join(" ", delovi);
        }

        private string Inicijali()
        {
            string[] delovi = ime.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (delovi.Length == 0) return "?";
            return (delovi[0].Substring(0, 1) + (delovi.Length > 1 ? delovi[1].Substring(0, 1) : "")).ToUpper(CultureInfo.CurrentCulture);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            DateTime sada = DateTime.Now;
            prikazano = sada.ToString("HH:mm");

            const int kolonaSata = 92;
            var krug = new Rectangle(0, (Height - 34) / 2, 34, 34);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Color.FromArgb(58, 77, 57))) g.FillEllipse(b, krug);
            TextRenderer.DrawText(g, Inicijali(), FIme, krug, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            const TextFormatFlags levo = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            int x = krug.Right + 10, sredina = Height / 2, sirina = Width - x - kolonaSata - 10;
            TextRenderer.DrawText(g, ime, FIme, new Rectangle(x, 0, sirina, sredina), JelaTema.Tekst, levo | TextFormatFlags.Bottom);
            TextRenderer.DrawText(g, "Prijavljen", FMalo, new Rectangle(x, sredina + 1, sirina, sredina), JelaTema.TekstNaslova, levo);

            using (var olovka = new Pen(JelaTema.Okvir)) g.DrawLine(olovka, Width - kolonaSata - 4, 6, Width - kolonaSata - 4, Height - 6);

            const TextFormatFlags desno = TextFormatFlags.Right | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(g, prikazano, FSat, new Rectangle(Width - kolonaSata, 0, kolonaSata, sredina + 3), JelaTema.Tekst, desno | TextFormatFlags.Bottom);
            string datum = Dani[(int)sada.DayOfWeek] + " " + sada.ToString("dd.MM.yyyy");
            TextRenderer.DrawText(g, datum, FMalo, new Rectangle(Width - kolonaSata, sredina + 4, kolonaSata, sredina - 4), JelaTema.TekstNaslova, desno);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) sat.Dispose();
            base.Dispose(disposing);
        }
    }

    public enum IkonaDnaMenija { Odjava, Skupi }

    // „Odjava“ i „‹ Skupi meni“; u uskoj traci ostaje samo ikonica.
    public class DugmeDnaMenija : Control
    {
        private static readonly Font Slova = new Font("Segoe UI", 10F);
        private readonly IkonaDnaMenija ikona;
        private bool skupljen;
        private bool preko;

        public DugmeDnaMenija(IkonaDnaMenija ikona)
        {
            this.ikona = ikona;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(58, 77, 57);
            Cursor = Cursors.Hand;
            Height = 42;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = ikona == IkonaDnaMenija.Odjava ? "Odjava" : "Skupi meni";
        }

        public bool Skupljen
        {
            get { return skupljen; }
            set { skupljen = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e) { preko = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { preko = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(preko ? Color.FromArgb(190, 150, 110) : BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float c = skupljen ? Width / 2f : 28f, s = Height / 2f;
            using (var o = new Pen(Color.White, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                if (ikona == IkonaDnaMenija.Odjava)
                {
                    g.DrawLines(o, new[] { new PointF(c + 1, s - 7), new PointF(c - 6, s - 7), new PointF(c - 6, s + 7), new PointF(c + 1, s + 7) });
                    g.DrawLine(o, c - 2, s, c + 7, s);
                    g.DrawLines(o, new[] { new PointF(c + 4, s - 3), new PointF(c + 7, s), new PointF(c + 4, s + 3) });
                }
                else
                {
                    float smer = skupljen ? 1f : -1f;
                    g.DrawLines(o, new[] { new PointF(c - 2.5f * smer, s - 5), new PointF(c + 2.5f * smer, s), new PointF(c - 2.5f * smer, s + 5) });
                }
            }

            if (!skupljen)
                TextRenderer.DrawText(g, ikona == IkonaDnaMenija.Odjava ? "Odjava" : "Skupi meni", Slova,
                    new Rectangle(52, 0, Width - 60, Height), Color.White,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }
}
