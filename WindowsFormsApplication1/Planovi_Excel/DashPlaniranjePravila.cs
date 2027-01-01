using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace WindowsFormsApplication1.Planovi_Excel
{
    // Čiste funkcije dashboarda planiranja: bez baze i bez crtanja.

    public class OtvoreniNalog
    {
        public string Vrsta;
        public string Status;
        public DateTime? Rok;
        public decimal ZaIzradu;
        public decimal Izradjeno;
    }

    // Zbir naloga po planiranom danu završetka i vrsti.
    public class DanNaloga
    {
        public DateTime Dan;
        public string Vrsta;
        public decimal Planirano;
        public decimal Izradjeno;
        public decimal Skart;
    }

    public class Zastoj
    {
        public string Centar;
        public string Razlog;
        public DateTime Dan;
        public double Sati;
    }

    public class PodaciPlaniranja
    {
        public List<OtvoreniNalog> Otvoreni = new List<OtvoreniNalog>();
        public List<DanNaloga> Dani = new List<DanNaloga>();
        public List<Zastoj> Zastoji = new List<Zastoj>();
        public DateTime Sada = DateTime.Now;
        public List<string> Greske = new List<string>();
        public bool SkartUcitan;
    }

    public class RangStavka
    {
        public string Naziv;
        public double Vrednost;
    }

    public class Mesec
    {
        public DateTime Pocetak;
        public decimal Planirano;
        public decimal Izradjeno;
    }

    public class Pregled
    {
        public int Otvorenih, UKasnjenju, BrojZastoja;
        public decimal Preostalo, Planirano, Izradjeno, Skart;
        public double SatiZastoja;
        public List<RangStavka> PoVrsti, PoStatusu, PoRazlogu, PoCentru;
        public int[] Kasnjenje = new int[5];
        public List<Mesec> Meseci = new List<Mesec>();

        public int Procenat
        {
            get { return Planirano == 0 ? 0 : (int)Math.Round(100m * Izradjeno / Planirano); }
        }
    }

    public static class DashPlaniranjePravila
    {
        public static readonly string[] KasnjenjeNazivi = { "do 7 dana", "8–30", "31–90", "91–180", "preko 180" };

        public static int Korpa(int dana)
        {
            return dana <= 7 ? 0 : dana <= 30 ? 1 : dana <= 90 ? 2 : dana <= 180 ? 3 : 4;
        }

        // Trajanje zastoja u satima; Pocetak i Kraj mogu biti datum-vreme, vreme ili tekst.
        public static double Sati(object pocetak, object kraj)
        {
            if (pocetak is DateTime && kraj is DateTime)
                return Math.Max(0, ((DateTime)kraj - (DateTime)pocetak).TotalHours);
            TimeSpan p, k;
            if (!Vreme(pocetak, out p) || !Vreme(kraj, out k)) return 0;
            double sati = (k - p).TotalHours;
            return sati < 0 ? sati + 24 : sati;     // smena preko ponoći
        }

        private static bool Vreme(object o, out TimeSpan t)
        {
            t = TimeSpan.Zero;
            if (o is TimeSpan) { t = (TimeSpan)o; return true; }
            if (o is DateTime) { t = ((DateTime)o).TimeOfDay; return true; }
            string s = Convert.ToString(o, CultureInfo.InvariantCulture);
            if (string.IsNullOrWhiteSpace(s)) return false;
            DateTime d;
            if (!DateTime.TryParse(s, CultureInfo.CurrentCulture, DateTimeStyles.None, out d)) return false;
            t = d.TimeOfDay;
            return true;
        }

        private static List<RangStavka> Grupisi<T>(IEnumerable<T> izvor, Func<T, string> naziv, Func<T, double> vrednost)
        {
            return izvor.GroupBy(naziv)
                        .Select(g => new RangStavka { Naziv = g.Key, Vrednost = g.Sum(vrednost) })
                        .OrderByDescending(s => s.Vrednost)
                        .ThenBy(s => s.Naziv, StringComparer.CurrentCultureIgnoreCase)
                        .ToList();
        }

        // dana = period unazad (30, 90 ili 365); vrsta = filter po vrsti naloga (null = sve).
        public static Pregled Izracunaj(PodaciPlaniranja p, int dana, string vrsta)
        {
            var r = new Pregled();
            DateTime danas = p.Sada.Date;
            DateTime od = danas.AddDays(-dana);

            // kartica po vrsti je ujedno i filter, pa se računa na svim nalozima
            r.PoVrsti = Grupisi(p.Otvoreni, n => n.Vrsta, n => 1);

            var otvoreni = p.Otvoreni.Where(n => vrsta == null || n.Vrsta == vrsta).ToList();
            r.Otvorenih = otvoreni.Count;
            r.Preostalo = otvoreni.Sum(n => Math.Max(0, n.ZaIzradu - n.Izradjeno));
            r.PoStatusu = Grupisi(otvoreni, n => n.Status, n => 1);
            foreach (var n in otvoreni)
            {
                if (!n.Rok.HasValue || n.Rok.Value.Date >= danas) continue;
                r.UKasnjenju++;
                r.Kasnjenje[Korpa((danas - n.Rok.Value.Date).Days)]++;
            }

            var dani = p.Dani.Where(d => vrsta == null || d.Vrsta == vrsta).ToList();
            var uPeriodu = dani.Where(d => d.Dan >= od && d.Dan <= danas).ToList();
            r.Planirano = uPeriodu.Sum(d => d.Planirano);
            r.Izradjeno = uPeriodu.Sum(d => d.Izradjeno);
            r.Skart = uPeriodu.Sum(d => d.Skart);

            int brojMeseci = dana > 90 ? 12 : 6;
            var prvi = new DateTime(danas.Year, danas.Month, 1).AddMonths(-(brojMeseci - 1));
            for (int i = 0; i < brojMeseci; i++)
            {
                DateTime m = prvi.AddMonths(i);
                var u = dani.Where(d => d.Dan.Year == m.Year && d.Dan.Month == m.Month).ToList();
                r.Meseci.Add(new Mesec { Pocetak = m, Planirano = u.Sum(d => d.Planirano), Izradjeno = u.Sum(d => d.Izradjeno) });
            }

            var zastoji = p.Zastoji.Where(z => z.Dan >= od).ToList();
            r.BrojZastoja = zastoji.Count;
            r.SatiZastoja = zastoji.Sum(z => z.Sati);
            r.PoRazlogu = Grupisi(zastoji, z => z.Razlog, z => z.Sati);
            r.PoCentru = Grupisi(zastoji, z => z.Centar, z => z.Sati);
            return r;
        }
    }
}
