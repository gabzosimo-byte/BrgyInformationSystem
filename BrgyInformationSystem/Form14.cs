using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem
{
    // Total Residents: lists all resident records, active and archived.
    // The search box filters by name or Resident ID.
    public partial class FrmTotalResidents : Form
    {
        public FrmTotalResidents()
        {
            InitializeComponent();

            guna2TextBox1.TextChanged += guna2TextBox1_TextChanged;

            guna2Button3.Click += (s, e) => Navigation.ReturnHome(this);     // Dashboard
            guna2Button14.Click += (s, e) => Navigation.ReturnHome(this);    // Back to dashboard
            guna2Button2.Click += (s, e) => Navigation.SwitchTo(this, new FrmActivityLog());
            guna2Button4.Click += (s, e) => Navigation.SwitchTo(this, new FrmUserManagement());
            guna2Button1.Click += (s, e) => Navigation.SwitchTo(this, new Form11());
            guna2Button23.Click += (s, e) => Navigation.Logout(this);        // Log out
        }

        private void FrmTotalResidents_Load(object sender, EventArgs e)
        {
            guna2DataGridView2.ReadOnly = true;
            guna2DataGridView2.AllowUserToAddRows = false;
            LoadResidents();
        }

        private void guna2TextBox1_TextChanged(object sender, EventArgs e)
        {
            LoadResidents();
        }

        private void guna2DataGridView2_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
        }

        private void LoadResidents()
        {
            string search = guna2TextBox1.Text.Trim();
            string filter = search.Length == 0 ? null : search;

            try
            {
                // Total shown in the title card is always the full count, not the search result.
                label3.Text = DashboardRepository.CountAllResidents().ToString();

                var residents = new List<Resident>();
                residents.AddRange(ResidentRepository.GetAll(false, filter));   // active
                residents.AddRange(ResidentRepository.GetAll(true, filter));    // archived

                residents = residents
                    .OrderBy(r => r.LastName)
                    .ThenBy(r => r.FirstName)
                    .ToList();

                guna2DataGridView2.Rows.Clear();
                foreach (Resident r in residents)
                {
                    int index = guna2DataGridView2.Rows.Add();
                    DataGridViewRow row = guna2DataGridView2.Rows[index];
                    row.Cells["Column5"].Value = r.ResidentID;
                    row.Cells["Column6"].Value = r.FullName;
                    row.Cells["Column8"].Value = r.Address ?? "";
                    row.Cells["Column7"].Value = r.IsArchived ? "Archived" : "Active";
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Database error:\n" + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}