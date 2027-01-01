using System;
using System.Collections.Generic;
using System.ComponentModel;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;
using System.Configuration;

using Microsoft.Reporting.WinForms;


namespace WindowsFormsApplication1
{
    public partial class Form2 : Form
    {
        public static string code = "frmForm2";
        public bool Pravo;
        int idGrupe;
        int idForme;
        bool insert;
        bool update;
        bool delete;
        string Kor = frmLogovanje.user.ToString().TrimEnd();
        string niz = "";
        public Form2()
        {
            InitializeComponent();
            JelaTema.Primeni(this);
            IdGrupe();
            IdForme();
            PravoPristupa();
            // najcesce se zatvara prethodna godina
            textBox2.Text = ((DateTime.Now.Year - 1) % 100).ToString();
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
        private void Form2_Load(object sender, EventArgs e)
        {

        }

        private void button2_Click(object sender, System.EventArgs e)
        {
            int najveci;
            int godina;
            if (!int.TryParse(textBox1.Text.Trim(), out najveci) || najveci < 1 || najveci > 100000)
            {
                MessageBox.Show("Unesite polje „Brojevi manji od“ (ceo broj od 1 do 100000).", "Arhiviranje", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox1.Focus();
                return;
            }
            if (!int.TryParse(textBox2.Text.Trim(), out godina) || godina < 20 || godina > 99)
            {
                MessageBox.Show("Unesite polje „Godina“ sa dve cifre (npr. 26).", "Arhiviranje", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox2.Focus();
                return;
            }

            InsertArhiva arhiva = new InsertArhiva();
            try
            {
                DataRow p = arhiva.ArhivaPregled(najveci);
                int zavrsene = Convert.ToInt32(p["Zavrsene"]);
                int uObradi = Convert.ToInt32(p["UObradi"]);
                int pocetne = Convert.ToInt32(p["Pocetne"]);
                if (zavrsene + uObradi + pocetne == 0)
                {
                    MessageBox.Show("Nema isporuka sa brojem manjim od " + najveci + ".", "Arhiviranje", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                string pitanje =
                    "Brojevi manji od " + najveci + " prebacuju se u arhivu (godina " + godina + ", novi broj = " + (godina * 100000) + " + broj)\n" +
                    "i BRIŠU iz tekućih tabela.\n\n" +
                    "Završene isporuke: " + zavrsene + "\n" +
                    "U obradi (nisu završene): " + uObradi + "\n" +
                    "Početne (nisu završene): " + pocetne + "\n" +
                    "Paketi: " + p["Paketi"] + ", reklamacije: " + p["Reklamacije"] + ", pro stavke: " + p["ProStavke"] + "\n\n" +
                    "Da li da nastavim?";
                if (MessageBox.Show(pitanje, "Arhiviranje", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                {
                    return;
                }

                Cursor = Cursors.WaitCursor;
                button2.Enabled = false;
                arhiva.Arhiviraj(najveci, godina);
                MessageBox.Show("Arhivirano isporuka: " + (zavrsene + uObradi + pocetne) + ".", "Arhiviranje", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Arhiviranje nije izvršeno, podaci nisu menjani.\n\n" + ex.Message, "Arhiviranje", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
                button2.Enabled = true;
            }
        }
    }
}
