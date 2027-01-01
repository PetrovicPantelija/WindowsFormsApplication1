using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace WindowsFormsApplication1
{
    // Pamti širine kolona DataGridView-a, posebno za svakog Windows korisnika.
    // Upotreba (u konstruktoru forme, posle InitializeComponent):
    //     SirineKolona.Prikljuci(mojGrid);
    public static class SirineKolona
    {
        private static readonly string Folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "JelaJagodina", "SirineKolona");

        public static void Prikljuci(DataGridView grid)
        {
            Form forma = grid.FindForm();
            string imeForme = forma != null ? forma.Name : "Forma";
            string fajl = Path.Combine(Folder, imeForme + "." + grid.Name + ".txt");

            Dictionary<string, int> sirine = Ucitaj(fajl);
            bool primenjujem = false;
            bool misem = false;   // true dok korisnik mišem radi na tabeli

            Action primeni = () =>
            {
                primenjujem = true;
                try
                {
                    // "Fill" i slični režimi ne daju da širina ostane kakvu je korisnik zada
                    grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
                    grid.AllowUserToResizeColumns = true;

                    foreach (DataGridViewColumn kolona in grid.Columns)
                    {
                        int sirina;
                        if (sirine.TryGetValue(kolona.Name, out sirina))
                        {
                            kolona.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                            kolona.Width = Math.Max(sirina, kolona.MinimumWidth);
                        }
                    }
                }
                finally
                {
                    primenjujem = false;
                }
            };

            // kolone se ponovo prave posle punjenja tabele, pa se širine tada vraćaju
            grid.DataBindingComplete += (s, e) => primeni();

            grid.MouseDown += (s, e) => misem = true;
            grid.MouseUp += (s, e) =>
            {
                // odloženo, da promena širine pri puštanju tastera još bude korisnikova
                grid.BeginInvoke(new Action(() => misem = false));
            };

            grid.ColumnWidthChanged += (s, e) =>
            {
                if (primenjujem || string.IsNullOrEmpty(e.Column.Name))
                    return;

                if (misem)
                {
                    sirine[e.Column.Name] = e.Column.Width;
                    Sacuvaj(fajl, sirine);
                    return;
                }

                // kod forme ne sme da pregazi širinu koju je korisnik podesio
                int sacuvana;
                if (sirine.TryGetValue(e.Column.Name, out sacuvana) && e.Column.Width != sacuvana)
                {
                    primenjujem = true;
                    try { e.Column.Width = Math.Max(sacuvana, e.Column.MinimumWidth); }
                    finally { primenjujem = false; }
                }
            };

            primeni();
        }

        private static Dictionary<string, int> Ucitaj(string fajl)
        {
            var sirine = new Dictionary<string, int>();
            try
            {
                if (!File.Exists(fajl)) return sirine;

                foreach (string red in File.ReadAllLines(fajl))
                {
                    int poz = red.LastIndexOf('=');
                    int sirina;
                    if (poz > 0 && int.TryParse(red.Substring(poz + 1), out sirina))
                        sirine[red.Substring(0, poz)] = sirina;
                }
            }
            catch (IOException) { }                 // bez sačuvanih širina forma i dalje radi
            catch (UnauthorizedAccessException) { }
            return sirine;
        }

        private static void Sacuvaj(string fajl, Dictionary<string, int> sirine)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                var redovi = new List<string>();
                foreach (var par in sirine)
                    redovi.Add(par.Key + "=" + par.Value);
                File.WriteAllLines(fajl, redovi.ToArray());
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
