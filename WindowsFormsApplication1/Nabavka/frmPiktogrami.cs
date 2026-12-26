using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace WindowsFormsApplication1.Nabavka
{
    // ZAH-019: unos piktograma za reciklažu po šifri MP (tabela dbo.JelaMpPiktogrami).
    // Tabelu čitaju Largo skripte etiketa (Box5-Box9).
    public class frmPiktogrami : Form
    {
        // Redosled: 20 PAP, 22 PAP, 4 LDPE, 5 PP, 06 PS
        private static readonly string[] Kolone = { "Karton", "Papir", "KesaOkovaVelika", "KesaOkovaMala", "StiroporFilc" };
        private static readonly string[] Nazivi = { "Karton (20 PAP)", "Papir (22 PAP)", "Kesa okova velika (4 LDPE)", "Kesa okova mala (5 PP)", "Stiropor/filc (06 PS)" };

        private readonly string veza = ConfigurationManager.ConnectionStrings["WindowsFormsApplication1.Properties.Settings.NedraConnectionString"].ConnectionString;
        private readonly string korisnik = (frmLogovanje.user ?? "").Trim();

        public const string code = "frmPiktogrami"; // dbo.Forme.Code
        public bool Pravo;
        private bool upis, izmena, brisanje;

        private readonly TextBox txtSifra = new TextBox();
        private readonly Label lblNaziv = new Label();
        private readonly CheckBox[] chk = new CheckBox[5];
        private readonly Button btnSacuvaj = new Button();
        private Button btnObrisi;
        private readonly TextBox txtPretraga = new TextBox();
        private readonly DataGridView dgv = new DataGridView();

        private DataTable podaci;
        private int? mpSifra; // pronađeni matični podatak

        public frmPiktogrami()
        {
            NapraviKontrole();
            WindowsFormsApplication1.JelaTema.Primeni(this);
            PravoPristupa();
            Load += (s, e) => Ucitaj();
        }

        private void PravoPristupa()
        {
            const string sql = @"
SELECT gf.Upis, gf.Izmena, gf.Brisanje
FROM dbo.KorisnikGrupa kg
JOIN dbo.GrupaForma gf ON gf.IdGrupe = kg.IdGrupe
JOIN dbo.Forme f ON f.IdForme = gf.IdForme
WHERE RTRIM(kg.Korisnik) = @korisnik AND RTRIM(f.Code) = @code";
            using (SqlConnection conn = new SqlConnection(veza))
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@korisnik", SqlDbType.NVarChar, 50).Value = korisnik;
                cmd.Parameters.Add("@code", SqlDbType.NVarChar, 100).Value = code;
                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        Pravo = true;
                        upis |= Convert.ToBoolean(r["Upis"]);
                        izmena |= Convert.ToBoolean(r["Izmena"]);
                        brisanje |= Convert.ToBoolean(r["Brisanje"]);
                    }
                }
            }
            if (!Pravo) MessageBox.Show("Nemate prava za pristup ovoj formi", code);
        }

        private void NapraviKontrole()
        {
            Text = "Piktogrami etiketa";
            ClientSize = new Size(1000, 650);
            Font = new Font("Segoe UI", 10F);
            BackColor = Color.White;

            Panel pnlUnos = new Panel { Dock = DockStyle.Top, Height = 190 };
            pnlUnos.Controls.Add(new Label { Text = "Šifra MP:", Location = new Point(10, 14), AutoSize = true });
            txtSifra.SetBounds(90, 10, 160, 27);
            txtSifra.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                if (Pronadji()) chk[0].Focus();
            };
            txtSifra.TextChanged += (s, e) => { mpSifra = null; lblNaziv.Text = ""; btnSacuvaj.Enabled = false; btnObrisi.Enabled = false; };
            txtSifra.Leave += (s, e) => { if (mpSifra == null && txtSifra.Text.Trim() != "") Pronadji(); };
            pnlUnos.Controls.Add(txtSifra);
            lblNaziv.SetBounds(265, 14, 700, 23);
            pnlUnos.Controls.Add(lblNaziv);

            for (int i = 0; i < chk.Length; i++)
            {
                chk[i] = new CheckBox { Text = Nazivi[i], AutoSize = true, Location = new Point(90 + (i % 3) * 250, 50 + (i / 3) * 30) };
                pnlUnos.Controls.Add(chk[i]);
            }

            btnSacuvaj.Text = "Sačuvaj";
            btnSacuvaj.Enabled = false;
            btnSacuvaj.SetBounds(90, 115, 110, 32);
            btnSacuvaj.Click += (s, e) => Sacuvaj();
            Button btnNovi = new Button { Text = "Novi", Bounds = new Rectangle(210, 115, 110, 32) };
            btnNovi.Click += (s, e) => Ocisti();
            btnObrisi = new Button { Text = "Obriši", Bounds = new Rectangle(330, 115, 110, 32) };
            btnObrisi.Click += (s, e) => Obrisi();
            pnlUnos.Controls.Add(btnSacuvaj);
            pnlUnos.Controls.Add(btnNovi);
            btnObrisi.Enabled = false;
            pnlUnos.Controls.Add(btnObrisi);

            pnlUnos.Controls.Add(new Label { Text = "Pretraga:", Location = new Point(10, 162), AutoSize = true });
            txtPretraga.SetBounds(90, 158, 350, 27);
            txtPretraga.TextChanged += (s, e) => Filtriraj();
            pnlUnos.Controls.Add(txtPretraga);

            dgv.Dock = DockStyle.Fill;
            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.MultiSelect = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            dgv.BackgroundColor = Color.White;
            dgv.RowHeadersVisible = false;
            dgv.CellClick += (s, e) => { if (e.RowIndex >= 0) Izaberi(dgv.Rows[e.RowIndex]); };

            Controls.Add(dgv);
            Controls.Add(pnlUnos);
        }

        private void Ucitaj()
        {
            const string sql = @"
SELECT p.MpSifra, RTRIM(m.MpStaraSif) AS MpStaraSif, RTRIM(m.MpNaziv) AS MpNaziv,
       p.Karton, p.Papir, p.KesaOkovaVelika, p.KesaOkovaMala, p.StiroporFilc,
       p.Korisnik, p.DatumIzmene
FROM dbo.JelaMpPiktogrami p
LEFT JOIN dbo.MaticniPodatki m ON m.MpSifra = p.MpSifra
ORDER BY m.MpStaraSif";
            try
            {
                using (SqlConnection conn = new SqlConnection(veza))
                using (SqlDataAdapter da = new SqlDataAdapter(sql, conn))
                {
                    DataTable t = new DataTable();
                    da.Fill(t);
                    podaci = t;
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Greška pri učitavanju: " + ex.Message, Text);
                return;
            }

            dgv.DataSource = podaci;
            dgv.Columns["MpSifra"].HeaderText = "Šifra MP";
            dgv.Columns["MpStaraSif"].HeaderText = "Oznaka";
            dgv.Columns["MpNaziv"].HeaderText = "Naziv";
            for (int i = 0; i < Kolone.Length; i++) dgv.Columns[Kolone[i]].HeaderText = Nazivi[i];
            dgv.Columns["DatumIzmene"].HeaderText = "Datum izmene";
            Filtriraj();
        }

        private void Filtriraj()
        {
            if (podaci == null) return;
            string t = txtPretraga.Text.Trim().Replace("'", "''")
                .Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
            podaci.DefaultView.RowFilter = t == "" ? "" :
                string.Format("Convert(MpSifra, 'System.String') LIKE '%{0}%' OR MpStaraSif LIKE '%{0}%' OR MpNaziv LIKE '%{0}%'", t);
        }

        // Prihvata šifru MP (broj) ili tačnu oznaku (MpStaraSif).
        private bool Pronadji()
        {
            string unos = txtSifra.Text.Trim();
            if (unos == "") return false;

            const string sql = @"
SELECT TOP 1 m.MpSifra, RTRIM(m.MpStaraSif) AS MpStaraSif, RTRIM(m.MpNaziv) AS MpNaziv,
       p.Karton, p.Papir, p.KesaOkovaVelika, p.KesaOkovaMala, p.StiroporFilc
FROM dbo.MaticniPodatki m
LEFT JOIN dbo.JelaMpPiktogrami p ON p.MpSifra = m.MpSifra
WHERE m.MpSifra = @sifra OR (@sifra IS NULL AND m.MpStaraSif = @oznaka)";
            int broj;
            bool jeBroj = int.TryParse(unos, out broj);
            bool postoji = false;
            try
            {
                using (SqlConnection conn = new SqlConnection(veza))
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@sifra", SqlDbType.Int).Value = jeBroj ? (object)broj : DBNull.Value;
                    cmd.Parameters.Add("@oznaka", SqlDbType.VarChar, 50).Value = unos;
                    conn.Open();
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (!r.Read())
                        {
                            lblNaziv.ForeColor = Color.Firebrick;
                            lblNaziv.Text = "Ne postoji u matičnim podacima.";
                            return false;
                        }
                        mpSifra = Convert.ToInt32(r["MpSifra"]);
                        postoji = r["Karton"] != DBNull.Value;
                        lblNaziv.ForeColor = Color.Black;
                        lblNaziv.Text = r["MpSifra"] + "  " + r["MpStaraSif"] + "  " + r["MpNaziv"];
                        for (int i = 0; i < chk.Length; i++)
                            chk[i].Checked = r[Kolone[i]] != DBNull.Value && Convert.ToBoolean(r[Kolone[i]]);
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Greška pri traženju: " + ex.Message, Text);
                return false;
            }
            btnSacuvaj.Enabled = postoji ? izmena : upis;
            btnObrisi.Enabled = postoji && brisanje;
            return true;
        }

        private void Izaberi(DataGridViewRow red)
        {
            txtSifra.Text = Convert.ToString(red.Cells["MpSifra"].Value);
            Pronadji();
        }

        private void Sacuvaj()
        {
            if (mpSifra == null) return;
            const string sql = @"
SET XACT_ABORT ON;
BEGIN TRAN;
UPDATE dbo.JelaMpPiktogrami WITH (UPDLOCK, SERIALIZABLE)
SET Karton = @Karton, Papir = @Papir, KesaOkovaVelika = @KesaOkovaVelika, KesaOkovaMala = @KesaOkovaMala,
    StiroporFilc = @StiroporFilc, Korisnik = @korisnik, DatumIzmene = GETDATE()
WHERE MpSifra = @sifra;
IF @@ROWCOUNT = 0
    INSERT INTO dbo.JelaMpPiktogrami (MpSifra, Karton, Papir, KesaOkovaVelika, KesaOkovaMala, StiroporFilc, Korisnik)
    VALUES (@sifra, @Karton, @Papir, @KesaOkovaVelika, @KesaOkovaMala, @StiroporFilc, @korisnik);
COMMIT;";
            try
            {
                using (SqlConnection conn = new SqlConnection(veza))
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@sifra", SqlDbType.Int).Value = mpSifra.Value;
                    for (int i = 0; i < chk.Length; i++)
                        cmd.Parameters.Add("@" + Kolone[i], SqlDbType.Bit).Value = chk[i].Checked;
                    cmd.Parameters.Add("@korisnik", SqlDbType.NVarChar, 50).Value = (korisnik ?? "").Trim();
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Greška pri upisu: " + ex.Message, Text);
                return;
            }
            Ucitaj();
            Ocisti();
        }

        private void Obrisi()
        {
            if (mpSifra == null)
            {
                MessageBox.Show("Izaberite red u tabeli.", Text);
                return;
            }
            if (MessageBox.Show("Obrisati piktograme za: " + lblNaziv.Text + " ?", Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            try
            {
                using (SqlConnection conn = new SqlConnection(veza))
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.JelaMpPiktogrami WHERE MpSifra = @sifra", conn))
                {
                    cmd.Parameters.Add("@sifra", SqlDbType.Int).Value = mpSifra.Value;
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Greška pri brisanju: " + ex.Message, Text);
                return;
            }
            Ucitaj();
            Ocisti();
        }

        private void Ocisti()
        {
            txtSifra.Clear();
            foreach (CheckBox c in chk) c.Checked = false;
            txtSifra.Focus();
        }
    }
}
