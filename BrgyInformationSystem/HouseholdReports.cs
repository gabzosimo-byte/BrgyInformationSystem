using System;
using System.Linq;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;

namespace BrgyInformationSystem
{
    public partial class HouseholdReports : Form
    {
        
        public HouseholdReports()
        {
            InitializeComponent();
            WorkflowUi.StaffLinks(this, guna2Button1, guna2Button7, guna2Button3, guna2Button6, guna2Button11, guna2Button23);
            guna2Button14.Click += (s, e) => Navigation.SwitchTo(this, new FrmReport());
            WorkflowUi.SetGrid(guna2DataGridView2);
            guna2TextBox1.Text = "";
            guna2TextBox1.PlaceholderText = "Search this report";
            Load += (s, e) => WorkflowUi.Run(this, RefreshRows);
            guna2TextBox1.TextChanged += (s, e) => WorkflowUi.Run(this, RefreshRows);
            WorkflowUi.AddActions(this, ("View Members", ShowMembers));
            guna2DataGridView2.Columns.Insert(0, new DataGridViewTextBoxColumn { Name = "HouseholdNumber", HeaderText = "Household Number" });
        }

        private void RefreshRows()
        {
            string search = guna2TextBox1.Text.Trim();
            var items = ReportRepository.GetHouseholdsReport(search);
            label4.Text = items.Count.ToString();
            guna2DataGridView2.Rows.Clear();
            foreach (var item in items)
            {
                int index = guna2DataGridView2.Rows.Add();
                var row = guna2DataGridView2.Rows[index];
                row.Cells["HouseholdNumber"].Value = item.HouseholdNumber;
                row.Cells["Column8"].Value = item.MemberCount;
                row.Cells["Column5"].Value = item.Address;
                row.Tag = item.HouseholdID;
            }
        }

        private void ShowMembers()
        {
            if (!(guna2DataGridView2.CurrentRow?.Tag is int householdId))
                throw new InvalidOperationException("Select a household.");
            var members = ResidentRepository.GetAll().Concat(ResidentRepository.GetAll(true))
                .Where(r => r.HouseholdID == householdId)
                .Select(r => new { r.ResidentID, r.FullName, Status = r.IsArchived ? "Archived" : "Active" }).ToList();
            WorkflowUi.ShowList(this, "Household Members", members);
        }
    }
}
