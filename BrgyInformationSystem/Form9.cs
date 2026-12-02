using System;
using System.Drawing;
using System.Linq;
using BrgyInformationSystem.DataAccess;
using BrgyInformationSystem.Models;
using System.Windows.Forms;

namespace BrgyInformationSystem
{

    public partial class FrmDocumentRequestManagement : Form
    {
        private readonly CheckBox showCleared;

        public FrmDocumentRequestManagement()
        {
            InitializeComponent();
            WorkflowUi.SetGrid(dgvRequests);
            cmbSearchBy.Items.Clear();
            cmbSearchBy.Items.AddRange(new object[] { "All fields", "Request ID", "Resident Name", "Document" });
            cmbSearchBy.SelectedIndex = 0;
            showCleared = new CheckBox
            {
                Name = "chkShowCleared",
                Text = "Show Cleared",
                AutoSize = true,
                Font = cmbSearchBy.Font,
                Location = new Point(btnSearch.Left, cmbSearchBy.Top + 8)
            };
            pnlSearch.Controls.Add(showCleared);
            showCleared.CheckedChanged += (s, e) => WorkflowUi.Run(this, RefreshRequests);
            Load += (s, e) => WorkflowUi.Run(this, RefreshRequests);
            btnSearch.Click += (s, e) => WorkflowUi.Run(this, RefreshRequests);
            btnClear.Click += (s, e) => WorkflowUi.Run(this, ClearRequestOrSearch);
            txtSearch.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                WorkflowUi.Run(this, RefreshRequests);
            };
            guna2Button12.Enabled = false;
            dgvRequests.SelectionChanged += (s, e) =>
            {
                var request = SelectedRow?.Tag as DocumentRequest;
                guna2Button12.Enabled = request != null;
                btnClear.Text = request?.IsCleared == true ? "Restore" : "Clear";
            };
            guna2Button12.Click += (s, e) =>
                WorkflowUi.Run(this, () => OpenRequest(dgvRequests.SelectedRows.Cast<DataGridViewRow>().SingleOrDefault()));
            dgvRequests.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0) WorkflowUi.Run(this, () => OpenRequest(dgvRequests.Rows[e.RowIndex]));
            };

            guna2Button1.Click += (s, e) => Navigation.ReturnHome(this);                 // Dashboard
            guna2Button3.Click += (s, e) => Navigation.SwitchTo(this, new FrmManageHouseholds());
            guna2Button2.Click += (s, e) => Navigation.SwitchTo(this, new FrmManageResidents());
            guna2Button11.Click += (s, e) => Navigation.SwitchTo(this, new FrmReport());
            guna2Button23.Click += (s, e) => Navigation.Logout(this);                    // Log out
        }

        private DataGridViewRow SelectedRow => dgvRequests.SelectedRows.Cast<DataGridViewRow>().SingleOrDefault();

        private void ClearRequestOrSearch()
        {
            if (!(SelectedRow?.Tag is DocumentRequest request))
            {
                ClearSearch();
                return;
            }
            Navigation.RequireModule("Requests");
            if (request.Status != DocumentRequestRepository.Released && request.Status != DocumentRequestRepository.Rejected)
            {
                MessageBox.Show(this, "Only released or rejected requests can be cleared from this list.",
                    "Clear Request", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DocumentRequestRepository.SetCleared(request.RequestID, !request.IsCleared);
            WorkflowUi.Log(request.IsCleared ? "Restore Request to List" : "Clear Request from List", "Request #" + request.RequestID);
            RefreshRequests();
        }

        private void ClearSearch()
        {
            txtSearch.Text = "";
            cmbSearchBy.SelectedIndex = 0;
            ResetSelection();
            RefreshRequests();
            txtSearch.Focus();
        }

        private void ResetSelection()
        {
            dgvRequests.CurrentCell = null;
            dgvRequests.ClearSelection();
            guna2Button12.Enabled = false;
            btnClear.Text = "Clear";
        }

        private void RefreshRequests()
        {
            var requests = DocumentRequestRepository.GetAll()
                .Where(request => showCleared.Checked || !request.IsCleared).ToList();
            var counts = new[] { label13, label14, label15, label16, label17 };
            string[] names = { "Barangay Clearance", "Certificate of Residency", "Certificate of Indigency",
                "Certificate of Scholarship", "Certificate of No Pending Case" };
            for (int i = 0; i < names.Length; i++)
            {
                string name = names[i];
                counts[i].Text = requests.Count(r => r.DocumentName == name ||
                    (name == names[4] && r.DocumentName == "Certificate of Pending Case")).ToString();
            }
            string search = txtSearch.Text.Trim();
            dgvRequests.Rows.Clear();
            foreach (var request in requests)
            {
                bool matchesId = request.RequestID.ToString() == search;
                bool matchesName = WorkflowUi.Contains(request.ResidentName, search);
                bool matchesDocument = WorkflowUi.Contains(request.DocumentName, search);
                if (search.Length != 0 &&
                    !(cmbSearchBy.SelectedIndex == 1 ? matchesId : cmbSearchBy.SelectedIndex == 2 ? matchesName :
                    cmbSearchBy.SelectedIndex == 3 ? matchesDocument : matchesId || matchesName || matchesDocument)) continue;
                int row = dgvRequests.Rows.Add(request.RequestID, request.ResidentID, request.ResidentName, request.DocumentName,
                    request.DocumentTypeID, request.DateRequested.ToString("g"),
                    request.IsCleared ? request.Status + " (Cleared)" : request.Status);
                dgvRequests.Rows[row].Tag = request;
            }
            ResetSelection();
        }

        private void OpenRequest(DataGridViewRow row)
        {
            if (!(row?.Tag is DocumentRequest request)) return;
            Navigation.SwitchTo(this, new viewingFunctions(request.RequestID));
        }

        private void guna2VSeparator1_Click(object sender, EventArgs e)
        {
        }

        private void guna2Button17_Click(object sender, EventArgs e)
        {
        }
    }
}
