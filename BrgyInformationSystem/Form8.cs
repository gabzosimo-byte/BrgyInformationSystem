using System;
using BrgyInformationSystem.DataAccess;
using System.Windows.Forms;

namespace BrgyInformationSystem
{
    // Staff dashboard: the "home" window for the Staff role.
    // Other staff pages open from here and return here when closed.
    public partial class FrmStaffDashboard : Form
    {
        public FrmStaffDashboard()
        {
            InitializeComponent();

            Navigation.SetHome(this);
            WorkflowUi.SetGrid(guna2DataGridView2);
            VisibleChanged += (s, e) => { if (Visible) WorkflowUi.Run(this, RefreshDashboard); };
            guna2Button1.Click += (s, e) => WorkflowUi.Run(this, RefreshDashboard);
            guna2Button3.Click += (s, e) => Navigation.OpenFromHome(new FrmManageHouseholds());
            guna2Button2.Click += (s, e) => Navigation.OpenFromHome(new FrmManageResidents());
            guna2Button6.Click += (s, e) => Navigation.OpenFromHome(new FrmDocumentRequestManagement());
            guna2Button11.Click += (s, e) => Navigation.OpenFromHome(new FrmReport());
            guna2Button4.Click += (s, e) => Navigation.OpenFromHome(new FrmDocumentRequestManagement()); // View All
            guna2Button23.Click += (s, e) => Navigation.Logout(this);                                     // Log out
        }

        private void RefreshDashboard()
        {
            var permissions = WorkflowRepository.GetStaffPermissions();
            guna2Button2.Enabled = permissions["Residents"];
            guna2Button3.Enabled = permissions["Households"];
            guna2Button6.Enabled = guna2Button4.Enabled = permissions["Requests"];
            guna2Button11.Enabled = permissions["Reports"];
            var counts = DashboardRepository.GetDashboardCounts();
            label3.Text = Session.CurrentUser?.Username ?? "Staff";
            label6.Text = permissions["Residents"] ? counts.TotalResidents.ToString() : "—";
            label7.Text = permissions["Households"] ? counts.TotalHouseholds.ToString() : "—";
            label11.Text = permissions["Requests"] ? counts.ProcessingRequests.ToString() : "—";
            label13.Text = permissions["Requests"] ? counts.ReadyDocuments.ToString() : "—";
            guna2DataGridView2.Rows.Clear();
            if (permissions["Requests"])
                foreach (var request in DashboardRepository.GetRecentDocuments(10))
                    guna2DataGridView2.Rows.Add(request.RequestID, request.DocumentName, request.Status, request.DateRequested.ToString("g"));
        }

        private void guna2Panel3_Paint(object sender, PaintEventArgs e)
        {
        }
    }
}
