using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApplication1.PakovanjaPlanovi
{
    public partial class Reklamacije : Form
    {
        private string connect = ConfigurationManager.ConnectionStrings["WindowsFormsApplication1.Properties.Settings.NedraConnectionString"].ConnectionString;
        int ID;
        public Reklamacije()
        {
            InitializeComponent();
            JelaTema.Primeni(this);
        }
        public Reklamacije(int id)
        {
            ID = id;
            InitializeComponent();
            JelaTema.Primeni(this);
        }
        private const string KolonaIzbor = "Izbor";

        // ZAH-016: DatumUtovara je nvarchar(20) u obliku "d.M.yyyy. H:mm:ss" (vidi ObradaReklamacije).
        // Poredjenje sa GETDATE() trazi konverziju koja zavisi od jezika baze, a sa 'yyyy-MM-dd' se poredi kao tekst,
        // pa se datum pretvara u broj yyyyMMdd. Red drugacijeg oblika daje NULL i ne prikazuje se.
        private static string DatumUtovaraBroj(string tabela)
        {
            string s = "LTRIM(" + tabela + ".DatumUtovara)";
            string r = "SUBSTRING(" + s + ", CHARINDEX('.', " + s + ") + 1, 20)"; // "M.yyyy. H:mm:ss"
            return "(CASE WHEN " + s + " LIKE '[0-9]%.[0-9]%.[0-9][0-9][0-9][0-9]%' THEN " +
                "CAST(SUBSTRING(" + r + ", CHARINDEX('.', " + r + ") + 1, 4) AS int) * 10000 + " +
                "CAST(LEFT(" + r + ", CHARINDEX('.', " + r + ") - 1) AS int) * 100 + " +
                "CAST(LEFT(" + s + ", CHARINDEX('.', " + s + ") - 1) AS int) END)";
        }

        private static int DatumBroj(DateTime d)
        {
            return d.Year * 10000 + d.Month * 100 + d.Day;
        }

        // doDatuma == null: od datuma nadalje (otvaranje forme); inace period od-do, ukljucujuci oba dana
        private void FillGV(DateTime odDatuma, DateTime? doDatuma)
        {
            string uslov = doDatuma == null ? " >= @Od " : " BETWEEN @Od AND @Do ";
            //var query = "select RkShipping.DatumUtovara,RkShippingItemRec.* from RkShippingItemRec inner join RkShipping on RkShippingItemRec.ShipingIDz=RkShipping.ShippingID Where RkShipping.DatumUtovara>=GetDate()";
            var query = "select RkShippingItemRecPocetna.ShippingItemRecID, RkShippingItemRecPocetna.ShipingIdz,  RkShippingPocetna.ShippingNo as BarkodIstovara, RkShippingPocetna.BrojUtovara as BrojUtovara," +
                "RkShippingPocetna.BrojIstovara as BrojIstovara, RkShippingItemRecPocetna.SifraElementa as Element, Saloni.MestoIsporuke, RkShippingItemRecPocetna.SifraReklamacije, RkShippingItemRecPocetna.NazivReklamacije, " +
                "RkShippingItemRecPocetna.KolicinaOrg, RkShippingItemRecPocetna.Zapisnik,  RkShippingItemRecPocetna.Paleta, RkShippingItemRecPocetna.Paket, RkShippingItemRecPocetna.BrojNalepnica," +
                "RkShippingItemRecPocetna.Tezina, RkShippingItemRecPocetna.LargoDimenzija, RkShippingItemRecPocetna.SifraReklamacijeLargo,  RkShippingItemRecPocetna.BrojKoleta  " +
                "FROM RkShippingItemRecPocetna " +
                "inner join RkShippingPocetna on  RkShippingPocetna.ShippingID = RkShippingItemRecPocetna.ShipingIdz  " +
                "inner join SysKomitenti on RkShippingPocetna.KupacIDz = SysKomitenti.KomintentID " +
                "inner join Saloni on RkShippingPocetna.SalonIDz = Saloni.SifraKomintentaMestoIsporuke " +
                "where " + DatumUtovaraBroj("RkShippingPocetna") + uslov +
                "Union " +
                "Select RkShippingItemRec.ShippingItemRecID, RkShippingItemRec.ShipingIdz,  RkShipping.ShippingNo as BarkodIstovara, RkShipping.BrojUtovara as BrojUtovara,RkShipping.BrojIstovara as BrojIstovara, " +
                "RkShippingItemRec.SifraElementa as Element, Saloni.MestoIsporuke, RkShippingItemRec.SifraReklamacije, RkShippingItemRec.NazivReklamacije, RkShippingItemRec.KolicinaOrg, RkShippingItemRec.Zapisnik, " +
                "RkShippingItemRec.Paleta, RkShippingItemRec.Paket, RkShippingItemRec.BrojNalepnica, RkShippingItemRec.Tezina, RkShippingItemRec.LargoDimenzija, RkShippingItemRec.SifraReklamacijeLargo, " +
                "RkShippingItemRec.BrojKoleta  " +
                "FROM RkShippingItemRec " +
                "inner join RkShipping on  RkShipping.ShippingID = RkShippingItemRec.ShipingIdz  " +
                "inner join SysKomitenti on RkShipping.KupacIDz = SysKomitenti.KomintentID " +
                "inner join Saloni on RkShipping.SalonIDz = Saloni.SifraKomintentaMestoIsporuke " +
                "where " + DatumUtovaraBroj("RkShipping") + uslov;
            DataTable tabela;
            try
            {
                using (SqlConnection conn = new SqlConnection(connect))
                using (var da = new SqlDataAdapter(query, conn))
                {
                    da.SelectCommand.Parameters.Add("@Od", SqlDbType.Int).Value = DatumBroj(odDatuma);
                    da.SelectCommand.Parameters.Add("@Do", SqlDbType.Int).Value = DatumBroj(doDatuma ?? odDatuma);
                    var ds = new DataSet();
                    da.Fill(ds);
                    tabela = ds.Tables[0];
                }
            }
            catch (Exception ex)
            {
                // greska u Load-u se inace ne vidi, a grid samo ostane prazan
                MessageBox.Show("Greška pri učitavanju reklamacija:\n" + ex.Message);
                return;
            }

            // kolona za cekiranje stavki koje se dodaju u plan; jedina koja se menja
            tabela.Columns.Add(KolonaIzbor, typeof(bool)).SetOrdinal(0);
            foreach (DataRow red in tabela.Rows) red[KolonaIzbor] = false;

            dataGridView1.ReadOnly = false;
            dataGridView1.AllowUserToDeleteRows = false;
            dataGridView1.DataSource = tabela;
            foreach (DataGridViewColumn c in dataGridView1.Columns)
            {
                c.ReadOnly = c.Name != KolonaIzbor;
            }
            dataGridView1.BorderStyle = BorderStyle.Fixed3D;
            dataGridView1.AlternatingRowsDefaultCellStyle.BackColor = Color.LightGray;
            dataGridView1.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dataGridView1.DefaultCellStyle.SelectionBackColor = Color.DarkTurquoise;
            dataGridView1.DefaultCellStyle.SelectionForeColor = Color.WhiteSmoke;
            dataGridView1.BackgroundColor = Color.FromArgb(125, 158, 192);
            dataGridView1.RowHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.TopLeft;
            dataGridView1.BackgroundColor = System.Drawing.Color.FromArgb(125, 158, 192);
        }

        private void Reklamacije_Load(object sender, EventArgs e)
        {
            dataGridView1.CurrentCellDirtyStateChanged += dataGridView1_CurrentCellDirtyStateChanged;
            FillGV(DateTime.Today, null);
            FillGVStavke();
        }

        private void dataGridView1_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            // kvacica se upisuje odmah po kliku, ne tek pri napustanju celije
            if (dataGridView1.IsCurrentCellDirty && dataGridView1.CurrentCell != null
                && dataGridView1.CurrentCell.OwningColumn.Name == KolonaIzbor)
            {
                dataGridView1.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            DateTime odDatuma = dateTimePicker1.Value.Date;
            DateTime doDatuma = dateTimePicker2.Value.Date;
            if (odDatuma > doDatuma)
            {
                DateTime t = odDatuma; odDatuma = doDatuma; doDatuma = t;
            }
            FillGV(odDatuma, doDatuma);
        }
        private void FillGVStavke()
        {
            var query = "Select * from StavkePlanaPakovanjaRec Where IdPlanaPakovanja="+ID;
            SqlConnection conn = new SqlConnection(connect);
            var da = new SqlDataAdapter(query, conn);
            var ds = new DataSet();
            da.Fill(ds);
            dataGridView2.ReadOnly = true;
            dataGridView2.DataSource = ds.Tables[0];
            dataGridView2.BorderStyle = BorderStyle.Fixed3D;
            dataGridView2.AlternatingRowsDefaultCellStyle.BackColor = Color.LightGray;
            dataGridView2.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dataGridView2.DefaultCellStyle.SelectionBackColor = Color.DarkTurquoise;
            dataGridView2.DefaultCellStyle.SelectionForeColor = Color.WhiteSmoke;
            dataGridView2.BackgroundColor = Color.FromArgb(125, 158, 192);
            dataGridView2.RowHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.TopLeft;
            dataGridView2.BackgroundColor = System.Drawing.Color.FromArgb(125, 158, 192);
        }

        private void btnDodaj_Click(object sender, EventArgs e)
        {
            dataGridView1.EndEdit();

            // cekirani redovi; ako nista nije cekirano, selektovani (kao ranije)
            var redovi = dataGridView1.Rows.Cast<DataGridViewRow>().Where(Cekiran).ToList();
            if (redovi.Count == 0)
                redovi = dataGridView1.Rows.Cast<DataGridViewRow>().Where(r => r.Selected).ToList();
            if (redovi.Count == 0)
            {
                MessageBox.Show("Čekirajte stavke koje se dodaju u plan.");
                return;
            }

            InsertPakovanja ins = new InsertPakovanja();
            foreach (DataGridViewRow row in redovi)
            {
                // kolone po imenu (Izbor je prva); KolicinaOrg moze biti NULL
                string element = Convert.ToString(row.Cells["Element"].Value).Trim();
                try
                {
                    object kolicina = row.Cells["KolicinaOrg"].Value;
                    ins.InsertStavkePakovanjaRec(ID,
                        Convert.ToInt32(row.Cells["ShippingItemRecID"].Value),
                        Convert.ToInt32(row.Cells["ShipingIdz"].Value),
                        element,
                        Convert.ToString(row.Cells["MestoIsporuke"].Value).Trim(),
                        Convert.ToString(row.Cells["SifraReklamacije"].Value).Trim(),
                        Convert.ToString(row.Cells["NazivReklamacije"].Value).Trim(),
                        kolicina == null || kolicina == DBNull.Value ? 0 : Convert.ToDecimal(kolicina));
                    row.Cells[KolonaIzbor].Value = false;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Stavka " + element + " nije dodata:\n" + ex.Message);
                }
            }
            FillGVStavke();
        }

        private bool Cekiran(DataGridViewRow row)
        {
            object v = row.Cells[KolonaIzbor].Value;
            return v is bool && (bool)v;
        }

        private void btnKonacan_Click(object sender, EventArgs e)
        {
            InsertPakovanja ins=new InsertPakovanja();
            ins.ProgalsiPlanPakovanja(ID);
            btnDodaj.Enabled = false;
        }

        private void btnIzvestaj_Click(object sender, EventArgs e)
        {
            PakovanjeReklamacijeIzvestaj frm = new PakovanjeReklamacijeIzvestaj(ID);
            frm.Show();
        }
    }
}
