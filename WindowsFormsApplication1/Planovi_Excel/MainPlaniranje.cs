using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using WindowsFormsApplication1.Neto_potrebe;

namespace WindowsFormsApplication1.Planovi_Excel
{
    public partial class MainPlaniranje : Form
    {
        public bool PravoP;
        public static string code = "MainPlaniranje";
        public bool Pravo;
        private int idGrupe;
        private int idForme;
        private bool insert;
        private bool update;
        private bool delete;
        private string Kor = frmLogovanje.user.ToString().TrimEnd();
        private string niz = "";

        private readonly Color BojaMenija = Color.FromArgb(58, 77, 57);
        private readonly Color BojaStavke = Color.FromArgb(50, 66, 49);
        private readonly Color BojaPozadine = Color.FromArgb(248, 247, 244);
        private readonly Color BojaAkcenta = Color.FromArgb(190, 150, 110);

        private const int SirinaMenija = 260;
        private const int IvicaZaRazvlacenje = 4;

        private const int SirinaUskogMenija = 56;

        private Panel pnlSadrzaj;
        private Panel pnlLevi;
        private FlowLayoutPanel pnlUski;
        private DugmeDnaMenija btnOdjava;
        private DugmeDnaMenija btnSkupi;
        private Button btnDashboard;
        private bool meniSkupljen;
        private readonly ToolTip savet = new ToolTip();
        private FlowLayoutPanel pnlMeni;
        private Button btnMaximize;
        private Label lblNaslov;
        private Form aktivnaForma;
        private Size velicinaAktivne;
        private Button aktivnaStavka;
        private readonly List<Grupa> grupe = new List<Grupa>();

        private bool prevlacenje;
        private Point pocetak;

        private class Grupa
        {
            public Button Naslov;
            public string Ime;
            public readonly List<Button> Stavke = new List<Button>();
            public bool Otvorena;
        }

        public MainPlaniranje()
        {
            InitializeComponent();
            IdGrupe();
            IdForme();
            PravoPristupa();
            NapraviIzgled();
        }

        public string IdGrupe()
        {
            var s_connection = ConfigurationManager.ConnectionStrings["WindowsFormsApplication1.Properties.Settings.NedraConnectionString"].ConnectionString;
            //Sifarnici.frmLogovanje frm = new Sifarnici.frmLogovanje();         
            string query = "Select IdGrupe from KorisnikGrupa Where Korisnik = " + "'" + Kor.TrimEnd() + "'";
            SqlConnection conn = new SqlConnection(s_connection);
            conn.Open();
            SqlCommand cmd = new SqlCommand(query, conn);
            SqlDataReader dr = cmd.ExecuteReader();
            int count = 0;

            while (dr.Read())
            {
                if (count == 0)
                {
                    niz = dr["IdGrupe"].ToString();
                    count++;
                }
                else
                {
                    niz = niz + "," + dr["IdGrupe"].ToString();
                    count++;
                }

            }
            conn.Close();
            return niz;
        }
        private int IdForme()
        {
            var s_connection = ConfigurationManager.ConnectionStrings["WindowsFormsApplication1.Properties.Settings.NedraConnectionString"].ConnectionString;
            string query = "Select IdForme from Forme where Rtrim(Code)=" + "'" + code + "'";
            SqlConnection conn = new SqlConnection(s_connection);
            conn.Open();
            SqlCommand cmd = new SqlCommand(query, conn);

            SqlDataReader dr = cmd.ExecuteReader();
            while (dr.Read())
            {
                idForme = Convert.ToInt32(dr["IdForme"].ToString());
            }
            conn.Close();
            return idForme;
        }

        private void PravoPristupa()
        {
            var s_connection = ConfigurationManager.ConnectionStrings["WindowsFormsApplication1.Properties.Settings.NedraConnectionString"].ConnectionString;
            string query = "Select * From GrupaForma Where IdGrupe in (" + niz + ") and IdForme=" + idForme;
            SqlConnection conn = new SqlConnection(s_connection);
            conn.Open();
            SqlCommand cmd = new SqlCommand(query, conn);
            SqlDataReader reader = cmd.ExecuteReader();
            if (reader.HasRows == false)
            {
                MessageBox.Show("Nemate prava za pristup ovoj formi", code);
                Pravo = false;
            }
            else
            {
                Pravo = true;
                while (reader.Read())
                {
                    insert = Convert.ToBoolean(reader["Upis"]);
                    if (insert == false)
                    {
                        //tsNew.Enabled = false;
                    }
                    update = Convert.ToBoolean(reader["Izmena"]);
                    if (update == false)
                    {
                        //tsSave.Enabled = false;
                    }
                    delete = Convert.ToBoolean(reader["Brisanje"]);
                    if (delete == false)
                    {
                        //tsDelete.Enabled = false;
                    }
                }
            }

            conn.Close();
        }

        private class Stavka
        {
            public string Naziv;
            public Func<Form> Kreiraj;
        }

        private class OpisGrupe
        {
            public string Naziv;
            public Stavka[] Stavke;
        }

        private static Stavka S(string naziv, Func<Form> kreiraj)
        {
            return new Stavka { Naziv = naziv, Kreiraj = kreiraj };
        }

        private static OpisGrupe G(string naziv, params Stavka[] stavke)
        {
            return new OpisGrupe { Naziv = naziv, Stavke = stavke };
        }

        private Form KreirajProdaju()
        {
            if (Kor.Trim() == "stanojevic.ivan" || Kor.Trim() == "stanojlovic.djordje" || Kor.Trim() == "hasanovic.igor" || Kor.Trim() == "pantelija")
                return new frmPrikazPorudzbinaWebs();
            return new frmPrikazPorudzbinaWebsOgraniceno();
        }

        // Sve stavke starog menija, po istim naslovima.
        private OpisGrupe[] StavkeMenija()
        {
            return new[]
            {
                G("Šifarnici",
                    S("Kolekcije",        () => new Kalkulacije.frmKolekcije()),
                    S("Programi",         () => new Kalkulacije.frmProgram()),
                    S("Pripadnost",       () => new PripadnostKP()),
                    S("Podešavanje",      () => new Podesavanje()),
                    S("Izlaznost",        () => new Izlaznost()),
                    S("Grupe",            () => new PlanVeza())),
                G("Planer",
                    S("Plan aktiviranje", () => new PlanAktiv()),
                    S("Prodaja",          KreirajProdaju),
                    S("Plan arhivirano",  () => new PlanArhiv()),
                    S("Poveži RN",        () => new PoveziRN()),
                    S("Prodaja GP",       () => new frmProdajaGP())),
                G("Proizvodnja",
                    S("Neto potrebe",     () => new NetoPotrebe()),
                    S("Poveži i štampaj", () => new PoveziRN2()),
                    S("Štampa lokacija",  () => new Magacin.frmPozicije()),
                    S("Grupa",            () => new MdfGrupe()),
                    S("Podgrupa",         () => new MdfPodgrupe()),
                    S("Dodela MP",        () => new MpMDF()),
                    S("Zastoji",          () => new RazloziZaustavljanja()),
                    S("Materijal 1",      () => new frmMaterijali1()),
                    S("Materijal 2",      () => new frmMaterijali2()),
                    S("Tehnologija 1",    () => new frmTehnologija1()),
                    S("Tehnologija 2",    () => new frmTehnologija2()),
                    S("Šifarnici",        () => new frmSifarniciPlaniranje())),
                G("Neto potrebe",
                    S("Formiranje plana",             () => new NetoPotrebe()),
                    S("Krojne šeme i planiranje RN",  () => new KrojnaLista()),
                    S("Planovi za proizvodnju",       () => new PregledPodPlan()),
                    S("Radni centar log",             () => new RadniCentarLog()),
                    S("Radni centri",                 () => new RadniCentri())),
            };
        }

        private void NapraviIzgled()
        {
            Text = "Planiranje";
            BackColor = BojaPozadine;
            // Font forme se namerno ne menja: forme u panelu bi ga nasledile i promenile veličinu.
            Padding = new Padding(IvicaZaRazvlacenje);
            MinimumSize = new Size(900, 600);
            Size = new Size(1280, 800);
            StartPosition = FormStartPosition.CenterScreen;

            Panel zaglavlje = new Panel { Height = 60, Dock = DockStyle.Top, BackColor = Color.White };
            PoveziPrevlacenje(zaglavlje);

            Button btnMeni = DugmeZaglavlja("☰", 14F, BojaMenija);
            btnMeni.Location = new Point(10, 7);
            btnMeni.Click += (s, e) => pnlLevi.Visible = !pnlLevi.Visible;
            zaglavlje.Controls.Add(btnMeni);

            if (Icon != null)
            {
                zaglavlje.Controls.Add(new PictureBox
                {
                    Image = new Icon(Icon, 32, 32).ToBitmap(),
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Size = new Size(32, 32),
                    Location = new Point(62, 14)
                });
            }

            lblNaslov = new Label
            {
                Text = "JELA Jagodina | Planiranje",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = BojaMenija,
                AutoSize = true,
                Location = new Point(102, 18)
            };
            PoveziPrevlacenje(lblNaslov);
            zaglavlje.Controls.Add(lblNaslov);

            Button btnZatvori = DugmeZaglavlja("✕", 12F, Color.Gray);
            btnZatvori.Click += (s, e) => Close();
            Button btnSpusti = DugmeZaglavlja("–", 12F, Color.Gray);
            btnSpusti.Click += (s, e) => WindowState = FormWindowState.Minimized;
            btnMaximize = DugmeZaglavlja("□", 12F, Color.Gray);
            btnMaximize.Click += (s, e) => PromeniMaksimizaciju();
            zaglavlje.Controls.Add(btnZatvori);
            zaglavlje.Controls.Add(btnMaximize);
            zaglavlje.Controls.Add(btnSpusti);
            KorisnikSat korisnik = new KorisnikSat(Kor);
            PoveziPrevlacenje(korisnik);
            zaglavlje.Controls.Add(korisnik);
            zaglavlje.SizeChanged += (s, e) =>
            {
                korisnik.Location = new Point(zaglavlje.Width - 150 - korisnik.Width, 8);
                btnZatvori.Location = new Point(zaglavlje.Width - 50, 7);
                btnMaximize.Location = new Point(zaglavlje.Width - 95, 7);
                btnSpusti.Location = new Point(zaglavlje.Width - 140, 7);
            };

            pnlMeni = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = BojaMenija,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(0, 16, 0, 0)
            };

            ContextMenuStrip noviProzor = new ContextMenuStrip();
            ToolStripItem otvori = noviProzor.Items.Add("Otvori u novom prozoru");
            otvori.Click += (s, e) =>
            {
                var kreiraj = (Func<Form>)noviProzor.SourceControl.Tag;
                OtvoriProzor(kreiraj);
            };

            int sirina = SirinaMenija - SystemInformation.VerticalScrollBarWidth;

            Func<Form> dashboard = () => new frmDashPlaniranje();
            btnDashboard = DugmeMenija("Dashboard", 48, sirina, BojaStavke);
            btnDashboard.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            btnDashboard.Tag = dashboard;
            btnDashboard.ContextMenuStrip = noviProzor;
            btnDashboard.Click += (s, e) =>
            {
                if ((ModifierKeys & Keys.Control) == Keys.Control) OtvoriProzor(dashboard);
                else UcitajUPanel(btnDashboard, dashboard);
            };
            pnlMeni.Controls.Add(btnDashboard);

            foreach (var opis in StavkeMenija())
            {
                Grupa grupa = new Grupa { Ime = opis.Naziv };
                grupa.Naslov = DugmeMenija("", 48, sirina, BojaMenija);
                grupa.Naslov.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
                grupa.Naslov.Click += (s, e) => OtvoriGrupu(grupa);
                pnlMeni.Controls.Add(grupa.Naslov);

                foreach (var stavka in opis.Stavke)
                {
                    var kreiraj = stavka.Kreiraj;
                    Button dugme = DugmeMenija("        " + stavka.Naziv, 36, sirina, BojaStavke);
                    dugme.Visible = false;
                    dugme.Tag = kreiraj;
                    dugme.ContextMenuStrip = noviProzor;
                    dugme.Click += (s, e) =>
                    {
                        // Ctrl + klik: zaseban prozor, kao u starom meniju
                        if ((ModifierKeys & Keys.Control) == Keys.Control) OtvoriProzor(kreiraj);
                        else UcitajUPanel(dugme, kreiraj);
                    };
                    grupa.Stavke.Add(dugme);
                    pnlMeni.Controls.Add(dugme);
                }

                grupe.Add(grupa);
                OsveziNaslov(grupa);
            }

            pnlSadrzaj = new Panel { Dock = DockStyle.Fill, BackColor = BojaPozadine, AutoScroll = true };
            pnlSadrzaj.SizeChanged += (s, e) => PrilagodiAktivnuFormu();

            NapraviLeviDeo();

            Controls.Add(pnlSadrzaj);
            Controls.Add(pnlLevi);
            Controls.Add(zaglavlje);

            // dashboard je početna strana; ne traži posebno pravo pristupa
            Shown += (s, e) => UcitajUPanel(btnDashboard, dashboard);

            FormClosing += (s, e) => { if (!ZatvoriAktivnuFormu()) e.Cancel = true; };
        }

        // Bočni meni: stavke (ili uska traka), a ispod njih „Odjava“ i „Skupi meni“.
        private void NapraviLeviDeo()
        {
            pnlLevi = new Panel { Dock = DockStyle.Left, Width = SirinaMenija, BackColor = BojaMenija };

            pnlUski = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = BojaMenija,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(0, 16, 0, 0),
                Visible = false
            };

            Button uskiDashboard = UskoDugme("D", "Dashboard");
            uskiDashboard.Click += (s, e) => btnDashboard.PerformClick();
            pnlUski.Controls.Add(uskiDashboard);
            foreach (Grupa g in grupe)
            {
                Grupa grupa = g;
                Button dugme = UskoDugme(Skracenica(grupa.Ime), grupa.Ime);
                dugme.Click += (s, e) =>
                {
                    PrebaciMeni();
                    if (!grupa.Otvorena) OtvoriGrupu(grupa);
                };
                pnlUski.Controls.Add(dugme);
            }

            btnOdjava = new DugmeDnaMenija(IkonaDnaMenija.Odjava) { Dock = DockStyle.Bottom };
            btnOdjava.Click += (s, e) => Odjava();
            btnSkupi = new DugmeDnaMenija(IkonaDnaMenija.Skupi) { Dock = DockStyle.Bottom };
            btnSkupi.Click += (s, e) => PrebaciMeni();
            Panel linija = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.FromArgb(105, 122, 104) };

            // dokovanje ide obrnutim redom dodavanja: „Skupi meni“ na samom dnu
            pnlLevi.Controls.Add(pnlMeni);
            pnlLevi.Controls.Add(pnlUski);
            pnlLevi.Controls.Add(linija);
            pnlLevi.Controls.Add(btnOdjava);
            pnlLevi.Controls.Add(btnSkupi);
        }

        private Button UskoDugme(string tekst, string naziv)
        {
            Button dugme = DugmeMenija(tekst, 44, SirinaUskogMenija, BojaMenija);
            dugme.TextAlign = ContentAlignment.MiddleCenter;
            dugme.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            savet.SetToolTip(dugme, naziv);
            return dugme;
        }

        // "Neto potrebe" -> "NP", "Planer" -> "Pl"
        private static string Skracenica(string naziv)
        {
            string[] reci = naziv.Split(' ');
            if (reci.Length > 1) return (reci[0].Substring(0, 1) + reci[1].Substring(0, 1)).ToUpper();
            return naziv.Substring(0, Math.Min(2, naziv.Length));
        }

        private void PrebaciMeni()
        {
            meniSkupljen = !meniSkupljen;
            pnlLevi.SuspendLayout();
            pnlMeni.Visible = !meniSkupljen;
            pnlUski.Visible = meniSkupljen;
            pnlLevi.Width = meniSkupljen ? SirinaUskogMenija : SirinaMenija;
            btnOdjava.Skupljen = meniSkupljen;
            btnSkupi.Skupljen = meniSkupljen;
            savet.SetToolTip(btnOdjava, meniSkupljen ? "Odjava" : null);
            savet.SetToolTip(btnSkupi, meniSkupljen ? "Proširi meni" : null);
            pnlLevi.ResumeLayout();
        }

        private static void OtvoriProzor(Func<Form> kreiraj)
        {
            Form forma = kreiraj();
            if (!forma.IsDisposed) forma.Show();     // forma bez prava se sama zatvori
        }

        // Zatvara forme i ostale prozore programa (svaki može da odustane) i vraća prozor za prijavu.
        private void Odjava()
        {
            if (!ZatvoriAktivnuFormu()) return;

            var prozori = new List<Form>();
            foreach (Form f in Application.OpenForms) prozori.Add(f);

            foreach (Form f in prozori)
            {
                if (f == this || f is frmLogovanje || f.IsDisposed || !f.TopLevel || f.Owner is frmLogovanje) continue;
                f.Close();
                if (!f.IsDisposed && f.Visible)
                {
                    f.Activate();     // korisnik je odustao od zatvaranja
                    return;
                }
            }

            foreach (Form f in prozori)
            {
                var prijava = f as frmLogovanje;
                if (prijava == null || prijava.IsDisposed) continue;
                foreach (Control c in prijava.Controls.Find("txtPassword", true)) c.Text = "";
                prijava.WindowState = FormWindowState.Normal;
                prijava.Show();
                prijava.Activate();
            }

            Close();
        }

        private Button DugmeZaglavlja(string tekst, float font, Color boja)
        {
            Button dugme = new Button
            {
                Text = tekst,
                Size = new Size(45, 45),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", font, FontStyle.Bold),
                ForeColor = boja,
                Cursor = Cursors.Hand
            };
            dugme.FlatAppearance.BorderSize = 0;
            return dugme;
        }

        private Button DugmeMenija(string tekst, int visina, int sirina, Color pozadina)
        {
            Button dugme = new Button
            {
                Text = tekst,
                Size = new Size(sirina, visina),
                Margin = Padding.Empty,
                FlatStyle = FlatStyle.Flat,
                BackColor = pozadina,
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 10F),
                Cursor = Cursors.Hand,
                UseMnemonic = false
            };
            dugme.FlatAppearance.BorderSize = 0;
            dugme.FlatAppearance.MouseOverBackColor = BojaAkcenta;
            return dugme;
        }

        // Otvorena je najviše jedna grupa; klik na otvorenu je zatvara.
        private void OtvoriGrupu(Grupa izabrana)
        {
            bool otvori = !izabrana.Otvorena;
            pnlMeni.SuspendLayout();
            foreach (Grupa g in grupe)
            {
                g.Otvorena = otvori && g == izabrana;
                foreach (Button b in g.Stavke) b.Visible = g.Otvorena;
                OsveziNaslov(g);
            }
            pnlMeni.ResumeLayout();
        }

        private void OsveziNaslov(Grupa g)
        {
            g.Naslov.Text = (g.Otvorena ? "▾  " : "▸  ") + g.Ime + "  (" + g.Stavke.Count + ")";
        }

        // Vraća false ako forma odbije zatvaranje (npr. nesnimljene izmene).
        private bool ZatvoriAktivnuFormu()
        {
            if (aktivnaForma == null || aktivnaForma.IsDisposed)
            {
                aktivnaForma = null;
                return true;
            }

            Form forma = aktivnaForma;
            bool zatvorena = false;
            FormClosedEventHandler oznaci = (s, e) => zatvorena = true;
            forma.FormClosed += oznaci;
            forma.Close();
            forma.FormClosed -= oznaci;

            if (!zatvorena && !forma.IsDisposed) return false;
            forma.Dispose();
            aktivnaForma = null;
            return true;
        }

        private void UcitajUPanel(Button stavka, Func<Form> kreiraj)
        {
            if (!ZatvoriAktivnuFormu()) return;

            Form forma = kreiraj();
            if (forma.IsDisposed) return;

            // veličina iz dizajnera: forma se ne skuplja ispod nje, pojavljuju se klizači
            velicinaAktivne = forma.ClientSize;
            forma.TopLevel = false;
            forma.FormBorderStyle = FormBorderStyle.None;
            forma.WindowState = FormWindowState.Normal;
            forma.StartPosition = FormStartPosition.Manual;
            forma.Location = Point.Empty;

            forma.FormClosed += (s, e) =>
            {
                if (aktivnaForma == forma) aktivnaForma = null;
                OznaciStavku(null);
            };

            pnlSadrzaj.AutoScrollPosition = Point.Empty;
            pnlSadrzaj.Controls.Add(forma);
            aktivnaForma = forma;
            OznaciStavku(stavka);
            forma.Show();
            PrilagodiAktivnuFormu();
        }

        private void PrilagodiAktivnuFormu()
        {
            if (aktivnaForma == null || aktivnaForma.IsDisposed) return;

            int sirina = pnlSadrzaj.Width, visina = pnlSadrzaj.Height;
            bool vodoravni = velicinaAktivne.Width > sirina;
            if (vodoravni) visina -= SystemInformation.HorizontalScrollBarHeight;
            bool uspravni = velicinaAktivne.Height > visina;
            if (uspravni) sirina -= SystemInformation.VerticalScrollBarWidth;
            if (uspravni && !vodoravni && velicinaAktivne.Width > sirina)
                visina -= SystemInformation.HorizontalScrollBarHeight;

            aktivnaForma.Size = new Size(
                Math.Max(sirina, velicinaAktivne.Width),
                Math.Max(visina, velicinaAktivne.Height));
        }

        private void OznaciStavku(Button stavka)
        {
            if (aktivnaStavka != null)
            {
                aktivnaStavka.BackColor = BojaStavke;
                aktivnaStavka.ForeColor = Color.White;
            }
            aktivnaStavka = stavka;
            if (stavka != null)
            {
                stavka.BackColor = BojaAkcenta;
                stavka.ForeColor = Color.Black;
            }
        }

        private void PromeniMaksimizaciju()
        {
            if (WindowState == FormWindowState.Maximized)
            {
                WindowState = FormWindowState.Normal;
                btnMaximize.Text = "□";
            }
            else
            {
                // forma bez okvira bi se inače raširila preko taskbara
                MaximizedBounds = Screen.FromHandle(Handle).WorkingArea;
                WindowState = FormWindowState.Maximized;
                btnMaximize.Text = "❐";
            }
        }

        private void PoveziPrevlacenje(Control c)
        {
            c.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left && e.Clicks == 1 && WindowState != FormWindowState.Maximized)
                {
                    prevlacenje = true;
                    pocetak = e.Location;
                }
            };
            c.MouseMove += (s, e) =>
            {
                if (!prevlacenje) return;
                Location = new Point(Location.X + e.X - pocetak.X, Location.Y + e.Y - pocetak.Y);
            };
            c.MouseUp += (s, e) => prevlacenje = false;
            c.DoubleClick += (s, e) => PromeniMaksimizaciju();
        }

        // Razvlačenje prozora mišem za ivice, jer forma nema sistemski okvir.
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);

            const int WM_NCHITTEST = 0x84;
            if (m.Msg != WM_NCHITTEST || WindowState != FormWindowState.Normal) return;

            long lp = m.LParam.ToInt64();
            Point p = PointToClient(new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF)));
            const int z = IvicaZaRazvlacenje + 2;

            bool levo = p.X <= z, desno = p.X >= ClientSize.Width - z;
            bool gore = p.Y <= z, dole = p.Y >= ClientSize.Height - z;

            int pogodak = 0;
            if (gore && levo) pogodak = 13;
            else if (gore && desno) pogodak = 14;
            else if (dole && levo) pogodak = 16;
            else if (dole && desno) pogodak = 17;
            else if (levo) pogodak = 10;
            else if (desno) pogodak = 11;
            else if (gore) pogodak = 12;
            else if (dole) pogodak = 15;

            if (pogodak != 0) m.Result = (IntPtr)pogodak;
        }
    }
}
