using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WindowsFormsApplication1.UI.Dashboard
{
    // Zajedničko crtanje za dashboarde (ZAH-018): boje, fontovi, kartica, tekst.
    public static class DashCrtez
    {
        public static readonly Color Glavna = Color.FromArgb(58, 77, 57);      // zelena menija
        public static readonly Color Akcenat = Color.FromArgb(190, 150, 110);
        public static readonly Color Pozadina = Color.FromArgb(248, 247, 244);
        public static readonly Color Linija = Color.FromArgb(228, 226, 218);
        public static readonly Color Traka = Color.FromArgb(241, 240, 234);
        public static readonly Color Tekst = Color.FromArgb(37, 39, 42);
        public static readonly Color Slab = Color.FromArgb(95, 98, 103);
        public static readonly Color Upozorenje = Color.FromArgb(170, 60, 45);

        public static readonly Font FVeliki = new Font("Segoe UI Light", 28f);
        public static readonly Font FSredina = new Font("Segoe UI Light", 20f);
        public static readonly Font FPozdrav = new Font("Segoe UI Semibold", 18f);
        public static readonly Font FNaslov = new Font("Segoe UI Semibold", 9.5f);
        public static readonly Font FTekst = new Font("Segoe UI", 9.5f);
        public static readonly Font FMali = new Font("Segoe UI", 8.5f);

        public static readonly StringFormat Levo = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter, LineAlignment = StringAlignment.Center };
        public static readonly StringFormat Desno = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
        public static readonly StringFormat Sredina = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        public static GraphicsPath Zaobljen(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Popuni(Graphics g, RectangleF r, float rad, Color boja)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            using (var p = Zaobljen(r, rad))
            using (var b = new SolidBrush(boja)) g.FillPath(b, p);
        }

        public static void Kartica(Graphics g, RectangleF r, Color pozadina, bool okvir)
        {
            Popuni(g, r, 16, pozadina);
            if (!okvir) return;
            using (var p = Zaobljen(r, 16))
            using (var o = new Pen(Linija)) g.DrawPath(o, p);
        }

        public static void Pisi(Graphics g, string s, Font f, Color boja, float x, float y, float sirina, float visina, StringFormat sf)
        {
            using (var b = new SolidBrush(boja)) g.DrawString(s, f, b, new RectangleF(x, y, sirina, visina), sf);
        }
    }
}
