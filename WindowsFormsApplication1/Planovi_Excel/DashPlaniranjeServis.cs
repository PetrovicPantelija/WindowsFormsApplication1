using System;
using System.Configuration;
using System.Data.SqlClient;

namespace WindowsFormsApplication1.Planovi_Excel
{
    // Podaci za dashboard planiranja. Samo čitanje, bez zaključavanja tabela.
    // Svaki upit se pušta zasebno: ako jedan padne, ostale kartice se ipak popune.
    public static class DashPlaniranjeServis
    {
        private const string Uvod = "SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED; ";
        private const string Vrsta = "ISNULL(NULLIF(LTRIM(RTRIM(DNpSifVrsteDN)), ''), '(bez vrste)')";
        private const string Dan = "DATEADD(day, DATEDIFF(day, 0, DNpPlanDatZak), 0)";

        public static PodaciPlaniranja Ucitaj()
        {
            var p = new PodaciPlaniranja();
            string cs = ConfigurationManager.ConnectionStrings["WindowsFormsApplication1.Properties.Settings.NedraConnectionString"].ConnectionString;

            using (var con = new SqlConnection(cs))
            {
                con.Open();
                DateTime od = DateTime.Today.AddDays(-366);

                Citaj(con, p, "Otvoreni nalozi",
                    "SELECT " + Vrsta + ", RTRIM(DNpSifStat), DNpPlanDatZak, ISNULL(DNpKolZaIzdelavo, 0), ISNULL(DNpIzdelanaKol, 0) " +
                    "FROM DelNalogProizvodni WHERE DNpSifStat IN ('OD', 'LA', 'PL')", null,
                    r => p.Otvoreni.Add(new OtvoreniNalog
                    {
                        Vrsta = Convert.ToString(r[0]),
                        Status = Convert.ToString(r[1]),
                        Rok = r.IsDBNull(2) ? (DateTime?)null : Convert.ToDateTime(r[2]),
                        ZaIzradu = Convert.ToDecimal(r[3]),
                        Izradjeno = Convert.ToDecimal(r[4])
                    }));

                Citaj(con, p, "Planirano i izrađeno",
                    "SELECT " + Dan + ", " + Vrsta + ", ISNULL(SUM(DNpKolZaIzdelavo), 0), ISNULL(SUM(DNpIzdelanaKol), 0) " +
                    "FROM DelNalogProizvodni WHERE DNpPlanDatZak >= @od AND DNpPlanDatZak < @sutra " +
                    "GROUP BY " + Dan + ", " + Vrsta, od,
                    r => p.Dani.Add(new DanNaloga
                    {
                        Dan = Convert.ToDateTime(r[0]),
                        Vrsta = Convert.ToString(r[1]),
                        Planirano = Convert.ToDecimal(r[2]),
                        Izradjeno = Convert.ToDecimal(r[3])
                    }));

                p.SkartUcitan = Citaj(con, p, "Škart",
                    "SELECT " + Dan + ", " + Vrsta + ", ISNULL(SUM(DNpIzlocenaKol), 0) " +
                    "FROM DelNalogProizvodni WHERE DNpPlanDatZak >= @od AND DNpPlanDatZak < @sutra " +
                    "GROUP BY " + Dan + ", " + Vrsta, od,
                    r => p.Dani.Add(new DanNaloga
                    {
                        Dan = Convert.ToDateTime(r[0]),
                        Vrsta = Convert.ToString(r[1]),
                        Skart = Convert.ToDecimal(r[2])
                    }));

                Citaj(con, p, "Zastoji",
                    "SELECT RadniCentar, RazlogZaustavljanja, Datum, Pocetak, Kraj " +
                    "FROM RadniCentarLog WHERE Datum >= @od", od,
                    r =>
                    {
                        string razlog = Convert.ToString(r[1]).Trim();
                        if (razlog == "" || razlog == "0" || r.IsDBNull(2)) return;     // red bez zastoja
                        string centar = Convert.ToString(r[0]).Trim();
                        p.Zastoji.Add(new Zastoj
                        {
                            Centar = centar == "" ? "(bez centra)" : centar,
                            Razlog = razlog,
                            Dan = Convert.ToDateTime(r[2]),
                            Sati = DashPlaniranjePravila.Sati(r[3], r[4])
                        });
                    });
            }
            return p;
        }

        private static bool Citaj(SqlConnection con, PodaciPlaniranja p, string naziv, string upit, DateTime? od, Action<SqlDataReader> red)
        {
            try
            {
                using (var cmd = new SqlCommand(Uvod + upit, con) { CommandTimeout = 60 })
                {
                    if (od.HasValue)
                    {
                        cmd.Parameters.AddWithValue("@od", od.Value);
                        cmd.Parameters.AddWithValue("@sutra", DateTime.Today.AddDays(1));
                    }
                    using (var r = cmd.ExecuteReader())
                        while (r.Read()) red(r);
                }
                return true;
            }
            catch (Exception ex)
            {
                p.Greske.Add(naziv + ": " + ex.Message);
                return false;
            }
        }
    }
}
