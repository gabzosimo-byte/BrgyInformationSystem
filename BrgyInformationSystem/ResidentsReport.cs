using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;
using BrgyInformationSystem.Models;
using Guna.UI2.WinForms;

namespace BrgyInformationSystem
{
    public partial class ResidentsReport : Form
    {
        public ResidentsReport()
        {
            InitializeComponent();
            WorkflowUi.StaffLinks(this, guna2Button1, guna2Button7, guna2Button3, guna2Button6, guna2Button11, guna2Button23);
            guna2Button14.Click += (s, e) => Navigation.SwitchTo(this, new FrmReport());
            WorkflowUi.SetGrid(guna2DataGridView2);
            AddRemoveAction();
            guna2TextBox1.Text = "";
            guna2TextBox1.PlaceholderText = "Search this report";
            Load += (s, e) => WorkflowUi.Run(this, RefreshRows);
            guna2TextBox1.TextChanged += (s, e) => WorkflowUi.Run(this, RefreshRows);
        }

        private void AddRemoveAction()
        {
            var remove = new Guna2Button
            {
                Name = "btnRemoveResident",
                Text = "Remove Resident",
                FillColor = Color.Firebrick,
                ForeColor = Color.White,
                Font = guna2Button14.Font,
                BorderRadius = guna2Button14.BorderRadius,
                Size = new Size(157, guna2TextBox1.Height),
                Top = guna2TextBox1.Top,
                Enabled = false
            };
            Controls.Add(remove);
            int rightMargin = ClientSize.Width - guna2DataGridView2.Right;
            void FitList()
            {
                int right = Math.Max(guna2TextBox1.Left + remove.Width + 112, ClientSize.Width - rightMargin);
                remove.Left = right - remove.Width;
                guna2TextBox1.Width = remove.Left - guna2TextBox1.Left - 12;
                guna2DataGridView2.Width = right - guna2DataGridView2.Left;
                guna2Button14.Left = right - guna2Button14.Width;
            }
            ClientSizeChanged += (s, e) => FitList();
            FitList();
            guna2DataGridView2.SelectionChanged += (s, e) => remove.Enabled = SelectedResident != null;
            remove.Click += (s, e) => WorkflowUi.Run(this, RemoveSelectedResident);
        }

        private ResidentReportRow SelectedResident => guna2DataGridView2.SelectedRows.Count == 1
            ? guna2DataGridView2.SelectedRows[0].Tag as ResidentReportRow : null;

        private void RemoveSelectedResident()
        {
            Navigation.RequireModule("Reports");
            Navigation.RequireModule("Residents");
            var resident = SelectedResident;
            if (resident == null) return;
            string message = $"Permanently remove {resident.FullName} (Resident ID {resident.ResidentID})?\n\n" +
                "This deletes the resident record, saved photo, and any document requests and certificates linked to it. " +
                "The resident's login will be disabled. This cannot be undone.";
            if (MessageBox.Show(this, message, "Remove Resident", MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

            ResidentRepository.Remove(resident.ResidentID);
            WorkflowUi.Log("Remove Resident", "Resident #" + resident.ResidentID);
            RefreshRows();
        }

        private void RefreshRows()
        {
            string search = guna2TextBox1.Text.Trim();
            var items = ReportRepository.GetResidentsReport().Where(r =>
                WorkflowUi.Contains(string.Join(" ", r.FullName, r.Barangay, r.Age, r.Sex, r.CivilStatus, r.Occupation, r.Address), search) ||
                r.ResidentID.ToString() == search).ToList();
            label4.Text = items.Count.ToString();
            guna2DataGridView2.Rows.Clear();
            foreach (var item in items)
            {
                int index = guna2DataGridView2.Rows.Add(item.FullName, item.Barangay, item.Sex, item.Age, item.CivilStatus, item.Occupation);
                guna2DataGridView2.Rows[index].Tag = item;
            }
            guna2DataGridView2.CurrentCell = null;
            guna2DataGridView2.ClearSelection();
        }

    }
}
