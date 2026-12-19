using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace WindowsFormsApplication1.PakovanjaPlanovi
{
    /// <summary>
    /// ZAH-015: nalepnice za kompletirane RN plana pakovanja.
    /// Jedna nalepnica za svaki artikal sastavnice (prvi nivo) svakog RN-a upisanog u KompletiraniPlanovi.
    /// Stampa preko PrintDocument (pregled pa stampa), barkod Code 39 crta se u kodu (bez fontova).
    /// </summary>
    public static class NalepniceSastavnica
    {
        // Velicina nalepnice u mm (Zebra / termalni stampac). Promeniti ovde ako rolna nije 100 x 50.
        private const float SirinaMm = 100f;
        private const float VisinaMm = 50f;
        private const float MargMm = 3f;

        private class Nalepnica
        {
            public int RN;
            public string PaketKod;
            public string PaketNaziv;
            public string SastKod;
            public string SastNaziv;
            public decimal Kolicina;
        }

        public static void Stampaj(IWin32Window owner, int plan)
        {
            List<Nalepnica> lista;
            try
            {
                lista = Ucitaj(plan);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Nalepnice nisu učitane: " + ex.Message, "Nalepnice");
                return;
            }

            if (lista.Count == 0)
            {
                MessageBox.Show("Nema nalepnica: u ovom planu nema kompletiranih RN-ova sa sastavnicom.", "Nalepnice");
                return;
            }

            int idx = 0;
            var doc = new PrintDocument();
            doc.DocumentName = "Nalepnice sastavnice - plan " + plan;
            doc.OriginAtMargins = false;

            // izbor stampaca (Zebra); bez ovoga bi pregled stampao na podrazumevani stampac
            using (var izbor = new PrintDialog())
            {
                izbor.Document = doc;
                izbor.UseEXDialog = true;
                if (izbor.ShowDialog(owner) != DialogResult.OK) return;
            }

            doc.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);
            doc.DefaultPageSettings.PaperSize = new PaperSize("Nalepnica",
                (int)Math.Round(SirinaMm / 25.4f * 100f), (int)Math.Round(VisinaMm / 25.4f * 100f));
            doc.BeginPrint += (s, e) => { idx = 0; };
            doc.PrintPage += (s, e) =>
            {
                Crtaj(e.Graphics, lista[idx]);
                idx++;
                e.HasMorePages = idx < lista.Count;
            };

            using (var dlg = new PrintPreviewDialog())
            {
                dlg.Document = doc;
                dlg.Text = "Nalepnice sastavnice: " + lista.Count + " kom";
                dlg.Width = 900;
                dlg.Height = 700;
                dlg.ShowDialog(owner);
            }
        }

        private static List<Nalepnica> Ucitaj(int plan)
        {
            const string query = @"
SELECT s.RNBroj AS RN,
       RTRIM(ISNULL(s.Kod, '')) AS PaketKod,
       RTRIM(ISNULL(s.Naziv, '')) AS PaketNaziv,
       RTRIM(ISNULL(m.MpStaraSif, '')) AS SastKod,
       RTRIM(ISNULL(m.MpNaziv, '')) AS SastNaziv,
       p.PotrebnaKolicina AS Kolicina
FROM KompletiraniPlanovi k
INNER JOIN StavkePlanaPakovanja s ON s.RNBroj = k.RN AND s.IDPlanPakovanja = k.IDPlana
INNER JOIN PregledStavkiPlanaPakovanja p ON p.IDStavkePlanaPakovanja = s.ID
INNER JOIN MaticniPodatki m ON m.MpSifra = p.ArtikalIzPrvogNivoaSastavnice
WHERE k.IDPlana = @Plan
ORDER BY k.Raspored, s.RNBroj, m.MpStaraSif";

            string connect = ConfigurationManager.ConnectionStrings["WindowsFormsApplication1.Properties.Settings.NedraConnectionString"].ConnectionString;
            var rez = new List<Nalepnica>();
            using (var conn = new SqlConnection(connect))
            using (var cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add(new SqlParameter("@Plan", SqlDbType.Int) { Value = plan });
                conn.Open();
                using (var dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        rez.Add(new Nalepnica
                        {
                            RN = Convert.ToInt32(dr["RN"]),
                            PaketKod = Convert.ToString(dr["PaketKod"]),
                            PaketNaziv = Convert.ToString(dr["PaketNaziv"]),
                            SastKod = Convert.ToString(dr["SastKod"]),
                            SastNaziv = Convert.ToString(dr["SastNaziv"]),
                            Kolicina = dr["Kolicina"] == DBNull.Value ? 0m : Convert.ToDecimal(dr["Kolicina"])
                        });
                    }
                }
            }
            return rez;
        }

        // ---- crtanje jedne nalepnice (jedinice: mm) ----
        private static void Crtaj(Graphics g, Nalepnica n)
        {
            g.PageUnit = GraphicsUnit.Millimeter;
            g.SmoothingMode = SmoothingMode.None;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            float w = SirinaMm - 2 * MargMm;
            using (var fRN = new Font("Arial", 16, FontStyle.Bold, GraphicsUnit.Point))
            using (var fKol = new Font("Arial", 14, FontStyle.Bold, GraphicsUnit.Point))
            using (var fKod = new Font("Arial", 12, FontStyle.Bold, GraphicsUnit.Point))
            using (var fNaz = new Font("Arial", 9, FontStyle.Regular, GraphicsUnit.Point))
            using (var fMal = new Font("Arial", 8, FontStyle.Regular, GraphicsUnit.Point))
            using (var levo = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (var desno = new StringFormat { Alignment = StringAlignment.Far, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (var sredina = new StringFormat { Alignment = StringAlignment.Center })
            using (var wrap = new StringFormat { Trimming = StringTrimming.EllipsisWord })
            {
                float y = 2f;
                g.DrawString("RN " + n.RN, fRN, Brushes.Black, new RectangleF(MargMm, y, w * 0.62f, 8f), levo);
                g.DrawString("Kol. " + n.Kolicina.ToString("0.##"), fKol, Brushes.Black, new RectangleF(MargMm + w * 0.55f, y + 0.8f, w * 0.45f, 8f), desno);

                y += 8.5f;
                g.DrawString("Paket: " + n.PaketKod + "  " + n.PaketNaziv, fMal, Brushes.Black, new RectangleF(MargMm, y, w, 4.5f), levo);

                y += 5.5f;
                g.DrawString(n.SastKod, fKod, Brushes.Black, new RectangleF(MargMm, y, w, 6f), levo);

                y += 6.5f;
                g.DrawString(n.SastNaziv, fNaz, Brushes.Black, new RectangleF(MargMm, y, w, 9f), wrap);

                // barkod (Code 39) = broj RN
                float barY = 31f;
                float barH = 12f;
                float sirina = CrtajCode39(g, n.RN.ToString(), MargMm + 2f, barY, barH, 0.25f);
                g.DrawString(n.RN.ToString(), fMal, Brushes.Black, new RectangleF(MargMm + 2f, barY + barH + 0.5f, Math.Max(sirina, 30f), 4.5f), sredina);
            }
        }

        // ---- Code 39 (isti tip barkoda kao ostale nalepnice u aplikaciji), vraca sirinu barkoda u mm ----
        // n = uska, w = siroka; redosled: traka, razmak, traka... (9 elemenata po znaku), izmedju znakova uski razmak
        private static readonly Dictionary<char, string> Code39 = new Dictionary<char, string>
        {
            {'0', "nnnwwnwnn"}, {'1', "wnnwnnnnw"}, {'2', "nnwwnnnnw"}, {'3', "wnwwnnnnn"}, {'4', "nnnwwnnnw"},
            {'5', "wnnwwnnnn"}, {'6', "nnwwwnnnn"}, {'7', "nnnwnnwnw"}, {'8', "wnnwnnwnn"}, {'9', "nnwwnnwnn"},
            {'*', "nwnnwnwnn"}
        };

        // samo cifre (RN); start/stop znak je '*'
        private static float CrtajCode39(Graphics g, string tekst, float x, float y, float visina, float uski)
        {
            // uski modul na ceo broj tacaka stampaca (Zebra 203 dpi: 2 tacke = 0,25 mm), da sve trake budu iste sirine
            float tacka = 25.4f / g.DpiX;
            uski = Math.Max(1f, (float)Math.Round(uski / tacka)) * tacka;
            x = (float)Math.Round(x / tacka) * tacka;
            float siroki = uski * 3f;
            string kod = "*" + tekst + "*";
            float tx = x;
            for (int k = 0; k < kod.Length; k++)
            {
                string obrazac;
                if (!Code39.TryGetValue(kod[k], out obrazac)) continue; // nepodrzan znak se preskace
                bool traka = true;
                foreach (char c in obrazac)
                {
                    float sirina = c == 'w' ? siroki : uski;
                    if (traka) g.FillRectangle(Brushes.Black, tx, y, sirina, visina);
                    tx += sirina;
                    traka = !traka;
                }
                tx += uski; // razmak izmedju znakova
            }
            return tx - x;
        }
    }
}
