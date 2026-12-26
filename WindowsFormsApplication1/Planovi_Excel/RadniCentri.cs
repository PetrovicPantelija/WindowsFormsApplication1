using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace WindowsFormsApplication1.Planovi_Excel
{
    /// <summary>
    /// Šifarnik radnih centara (mašina) za tablet aplikaciju RadniCentarJela.
    /// Naziv mašine i Kolicina = koliko istih mašina postoji. Zauzeće (RCZauzece) puni samo API.
    /// </summary>
    public partial class RadniCentri : Form
    {
        string connect = ConfigurationManager.ConnectionStrings["WindowsFormsApplication1.Properties.Settings.NedraConnectionString"].ConnectionString;
        public static string code = "RadniCentri";
        public bool Pravo;
        int idForme;
        bool insert;
        bool update;
        string niz = "";
        string Kor = frmLogovanje.user.ToString().TrimEnd();

        bool noviUnos = false;
        bool imaRCZauzece = false;

        public RadniCentri()
        {
            InitializeComponent();
            JelaTema.Primeni(this);
        }


        private void RadniCentri_Load(object sender, EventArgs e)
        {

            if (!ProveriBazu())
            {
                this.Close();
                return;
            }

            OsveziGrid(null);
            PostaviPrazno();
        }

        /// <summary>Proverava da li je pokrenuta SQL skripta (kolona Kolicina) i da li postoji RCZauzece.</summary>
        private bool ProveriBazu()
        {
            using (SqlConnection conn = new SqlConnection(connect))
            using (SqlCommand cmd = new SqlCommand(
                "select case when COL_LENGTH('dbo.RadniCentri','Kolicina') is null then 0 else 1 end, " +
                "case when OBJECT_ID('dbo.RCZauzece') is null then 0 else 1 end", conn))
            {
                conn.Open();
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    dr.Read();
                    bool imaKolicinu = dr.GetInt32(0) == 1;
                    imaRCZauzece = dr.GetInt32(1) == 1;

                    if (!imaKolicinu)
                    {
                        MessageBox.Show("U tabeli RadniCentri ne postoji kolona Kolicina.\nPrvo pokrenite SQL skriptu za radne centre.", code,
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }
                }
            }
            return true;
        }

        private void OsveziGrid(int? selektujId)
        {
            string zauzeto = imaRCZauzece
                ? "(select count(*) from RCZauzece z where z.RadniCentarID = rc.ID)"
                : "0";

            string query = @"select rc.ID,
       RTrim(ISNULL(rc.Naziv, '')) as Naziv,
       rc.Kolicina,
       " + zauzeto + @" as Zauzeto,
       RTrim(ISNULL(rc.Uredjaj, '')) as Uredjaj
from RadniCentri rc
order by rc.Naziv";

            var dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(connect))
            using (var da = new SqlDataAdapter(query, conn))
            {
                da.Fill(dt);
            }

            dataGridView1.SelectionChanged -= dataGridView1_SelectionChanged;
            dataGridView1.DataSource = dt;

            dataGridView1.Columns["ID"].HeaderText = "ID";
            dataGridView1.Columns["ID"].Width = 50;
            dataGridView1.Columns["Naziv"].HeaderText = "Naziv mašine";
            dataGridView1.Columns["Naziv"].Width = 220;
            dataGridView1.Columns["Kolicina"].HeaderText = "Količina";
            dataGridView1.Columns["Kolicina"].Width = 70;
            dataGridView1.Columns["Zauzeto"].HeaderText = "Trenutno u radu";
            dataGridView1.Columns["Zauzeto"].Width = 90;
            dataGridView1.Columns["Uredjaj"].HeaderText = "Uređaj (stari tableti)";
            dataGridView1.Columns["Uredjaj"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

            dataGridView1.ClearSelection();
            if (selektujId.HasValue)
            {
                foreach (DataGridViewRow row in dataGridView1.Rows)
                {
                    if (Convert.ToInt32(row.Cells["ID"].Value) == selektujId.Value)
                    {
                        row.Selected = true;
                        dataGridView1.CurrentCell = row.Cells["Naziv"];
                        break;
                    }
                }
            }
            dataGridView1.SelectionChanged += dataGridView1_SelectionChanged;
        }

        private void PostaviPrazno()
        {
            noviUnos = false;
            txtSifra.Text = "";
            txtNaziv.Text = "";
            numKolicina.Value = 1;
            lblStatus.Text = "Izaberite radni centar iz liste ili kliknite \"Novi\".";
        }

        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count == 0)
                return;

            var row = dataGridView1.SelectedRows[0];
            noviUnos = false;
            txtSifra.Text = row.Cells["ID"].Value.ToString();
            txtNaziv.Text = row.Cells["Naziv"].Value.ToString();

            int kol = row.Cells["Kolicina"].Value == DBNull.Value ? 1 : Convert.ToInt32(row.Cells["Kolicina"].Value);
            numKolicina.Value = Math.Max(numKolicina.Minimum, Math.Min(numKolicina.Maximum, kol));

            lblStatus.Text = "Izmena postojećeg radnog centra.";
        }

        private void tsNew_Click(object sender, EventArgs e)
        {
            dataGridView1.ClearSelection();
            noviUnos = true;
            txtSifra.Text = "";
            txtNaziv.Text = "";
            numKolicina.Value = 1;
            lblStatus.Text = "Unos novog radnog centra.";
            txtNaziv.Focus();
        }

        private void tsRefresh_Click(object sender, EventArgs e)
        {
            int id;
            OsveziGrid(int.TryParse(txtSifra.Text, out id) ? (int?)id : null);
        }

        private void tsSave_Click(object sender, EventArgs e)
        {
            string naziv = txtNaziv.Text.Trim();
            int kolicina = (int)numKolicina.Value;

            if (naziv.Length == 0)
            {
                MessageBox.Show("Unesite naziv radnog centra.", code);
                txtNaziv.Focus();
                return;
            }

            if (!noviUnos && txtSifra.Text.Length == 0)
            {
                MessageBox.Show("Izaberite radni centar iz liste ili kliknite \"Novi\".", code);
                return;
            }

           
            int? id = noviUnos ? (int?)null : Convert.ToInt32(txtSifra.Text);

            try
            {
                using (SqlConnection conn = new SqlConnection(connect))
                {
                    conn.Open();

                    // Isti naziv ne sme da postoji dva puta
                    using (SqlCommand cmd = new SqlCommand(
                        "select count(*) from RadniCentri where RTrim(Naziv) = @naziv and (@id is null or ID <> @id)", conn))
                    {
                        cmd.Parameters.Add("@naziv", SqlDbType.NVarChar, 500).Value = naziv;
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = (object)id ?? DBNull.Value;
                        if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
                        {
                            MessageBox.Show("Radni centar sa nazivom \"" + naziv + "\" već postoji.", code);
                            return;
                        }
                    }

                    // Količina ne sme biti manja od broja mašina koje su trenutno u radu
                    if (!noviUnos && imaRCZauzece)
                    {
                        using (SqlCommand cmd = new SqlCommand(
                            "select count(*) from RCZauzece where RadniCentarID = @id", conn))
                        {
                            cmd.Parameters.Add("@id", SqlDbType.Int).Value = id.Value;
                            int uRadu = Convert.ToInt32(cmd.ExecuteScalar());
                            if (kolicina < uRadu)
                            {
                                MessageBox.Show("Trenutno je u radu " + uRadu + " mašina ovog radnog centra.\n" +
                                                "Količina ne može biti manja od " + uRadu + ".", code);
                                return;
                            }
                        }
                    }

                    if (noviUnos)
                    {
                        int idPom = 0;
                        using (SqlCommand cmd = new SqlCommand(
                            "Select max(id)+1 from RadniCentri", conn))
                        {
                            idPom = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                        using (SqlCommand cmd = new SqlCommand(
                            "insert into RadniCentri (ID,Naziv, Kolicina) values (@id,@naziv, @kolicina);", conn))
                        {
                            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = idPom;
                            cmd.Parameters.Add("@naziv", SqlDbType.NVarChar, 500).Value = naziv;
                            cmd.Parameters.Add("@kolicina", SqlDbType.Int).Value = kolicina;

                            cmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        using (SqlCommand cmd = new SqlCommand(
                            "update RadniCentri set Naziv = @naziv, Kolicina = @kolicina where ID = @id", conn))
                        {
                            cmd.Parameters.Add("@naziv", SqlDbType.NVarChar, 500).Value = naziv;
                            cmd.Parameters.Add("@kolicina", SqlDbType.Int).Value = kolicina;
                            cmd.Parameters.Add("@id", SqlDbType.Int).Value = id.Value;
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Greška pri upisu:\n" + ex.Message, code, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            noviUnos = false;
            OsveziGrid(id);
            txtSifra.Text = id.ToString();
            lblStatus.Text = "Sačuvano.";
        }
    }
}
