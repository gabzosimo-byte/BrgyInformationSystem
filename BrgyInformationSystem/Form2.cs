using System;
using System.Drawing;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem
{
    public partial class FrmAdminDashboard : Form
    {
        public FrmAdminDashboard()
        {
            InitializeComponent();

            WorkflowUi.SetGrid(guna2DataGridView1);
            WorkflowUi.SetGrid(guna2DataGridView2);
            WorkflowUi.SetGrid(guna2DataGridView3);
            ConfigureDashboardLayout();

            Navigation.SetHome(this);

            this.Load += FrmAdminDashboard_Load;
            VisibleChanged += (s, e) => { if (Visible && Session.CurrentUser != null) LoadDashboard(); };

            guna2Button3.Click += guna2Button3_Click;
            guna2Button23.Click += guna2Button23_Click;

            guna2Button1.Click += guna2Button1_Click;
            guna2Button2.Click += guna2Button2_Click;
            guna2Button4.Click += guna2Button4_Click;

            guna2Button14.Click += guna2Button14_Click;
            guna2Button15.Click += (s, e) => Navigation.OpenFromHome(new FrmTotalHouseholds());
            guna2Button16.Click += (s, e) => Navigation.OpenFromHome(new FrmActiveResidents());
            guna2Button17.Click += (s, e) => Navigation.OpenFromHome(new FrmProcessingRequest());
            guna2Button18.Click += (s, e) => Navigation.OpenFromHome(new FrmReadyDocuments());
            guna2Button19.Click += (s, e) => Navigation.OpenFromHome(new FrmReleasedDocuments());
            guna2Button20.Click += (s, e) => Navigation.OpenFromHome(new FrmArchivedResidents());
            guna2Button9.Click += guna2Button9_Click;
            guna2Button10.Click += guna2Button10_Click;
            guna2Button21.Click += guna2Button21_Click;
        }

        private void ConfigureDashboardLayout()
        {
            var viewport = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            var content = new Panel();
            SuspendLayout();
            viewport.Controls.Add(content);
            Controls.Add(viewport);
            // Fill the space left by the docked header and sidebar.
            viewport.BringToFront();

            var headers = new Control[] { guna2Panel9, guna2Panel11, guna2Panel4 };
            var buttons = new Control[] { guna2Button9, guna2Button10, guna2Button21 };
            var grids = new DataGridView[] { guna2DataGridView2, guna2DataGridView1, guna2DataGridView3 };
            content.Controls.Add(guna2Panel10);
            content.Controls.Add(guna2Panel3);
            for (int index = 0; index < headers.Length; index++)
            {
                content.Controls.Add(headers[index]);
                content.Controls.Add(grids[index]);
                buttons[index].Anchor = AnchorStyles.Top | AnchorStyles.Right;
                grids[index].AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            }

            void LayoutDashboard()
            {
                const int margin = 12;
                const int gap = 8;
                const int minGridHeight = 70;
                int bannerHeight = guna2Panel10.Height;
                int headerHeight = guna2Panel9.Height;
                int summaryWidth = guna2Panel3.Width;
                int firstSection = bannerHeight + margin * 2;
                int minHeight = Math.Max(firstSection + guna2Panel3.Height + margin,
                    firstSection + 3 * (headerHeight + minGridHeight + gap * 2) + margin);
                int height = Math.Max(viewport.ClientSize.Height, minHeight);
                int width = Math.Max(viewport.ClientSize.Width, summaryWidth + margin * 3 + 360);
                content.Size = new Size(width, height);
                guna2Panel10.SetBounds(margin, margin, width - margin * 2, bannerHeight);
                guna2Panel3.Location = new Point(margin, firstSection);

                int left = guna2Panel3.Right + margin;
                int sectionWidth = width - left - margin;
                int top = firstSection;
                int gridSpace = height - firstSection - margin - 3 * (headerHeight + gap * 2);
                for (int index = 0; index < grids.Length; index++)
                {
                    int gridHeight = gridSpace / (grids.Length - index);
                    gridSpace -= gridHeight;
                    headers[index].SetBounds(left, top, sectionWidth, headerHeight);
                    buttons[index].Left = sectionWidth - buttons[index].Width - margin;
                    grids[index].SetBounds(left, top + headerHeight + gap, sectionWidth, gridHeight);
                    top = grids[index].Bottom + gap;
                }
            }

            viewport.SizeChanged += (s, e) => LayoutDashboard();
            ResumeLayout(true);
            LayoutDashboard();
        }

        private void FrmAdminDashboard_Load(object sender, EventArgs e)
        {
            if (Session.CurrentUser != null)
            {
                label3.Text = "Welcome, " +
                    (Session.CurrentUser.FullName ??
                    Session.CurrentUser.Username) + "!";

                label1.Text = Session.CurrentUser.Username;
            }
        }

        private void LoadDashboard()
        {
            try
            {
                DashboardCounts counts =
                    DashboardRepository.GetDashboardCounts();

                guna2Button14.Text =
                    "    Total Residents: " + counts.TotalResidents;

                guna2Button15.Text =
                    "    Total Households: " + counts.TotalHouseholds;

                guna2Button16.Text =
                    "    Active Residents: " + counts.ActiveResidents;

                guna2Button17.Text =
                    "    Processing Requests: " + counts.ProcessingRequests;

                guna2Button18.Text =
                    "    Ready Documents: " + counts.ReadyDocuments;

                guna2Button19.Text =
                    "    Released Documents: " + counts.ReleasedDocuments;

                guna2Button20.Text =
                    "    Archived Residents: " + counts.ArchivedResidents;

                LoadRecentResidents();
                LoadRecentDocuments();
                LoadRecentLogins();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to load dashboard data:\n" + ex.Message,
                    "Dashboard Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private void LoadRecentResidents()
        {
            guna2DataGridView1.Rows.Clear();

            var residents = DashboardRepository.GetRecentResidents(10);

            foreach (Resident resident in residents)
            {
                guna2DataGridView1.Rows.Add(
                    resident.ResidentID,
                    resident.FullName,
                    resident.Address,
                    resident.IsArchived ? "Archived" : "Active",
                    resident.RegistrationDate.ToString("MMM dd, yyyy")
                );
            }
        }

        private void LoadRecentDocuments()
        {
            guna2DataGridView2.Rows.Clear();

            var documents = DashboardRepository.GetRecentDocuments(10);

            foreach (DocumentRequest document in documents)
            {
                guna2DataGridView2.Rows.Add(
                    document.RequestID,
                    document.DocumentName,
                    document.Status,
                    document.DateRequested.ToString("MMM dd, yyyy")
                );
            }
        }

        private void LoadRecentLogins()
        {
            guna2DataGridView3.Rows.Clear();

            var logins = DashboardRepository.GetRecentLogins(10);

            foreach (LoginActivity login in logins)
            {
                guna2DataGridView3.Rows.Add(
                    login.Username,
                    login.Role,
                    login.LastLogin.ToString("MMM dd, yyyy hh:mm tt")
                );
            }

            label5.Text = "Recent Login Activity";
        }

        private void guna2Button3_Click(object sender, EventArgs e)
        {
            LoadDashboard();
        }

        private void guna2Button14_Click(object sender, EventArgs e)
        {
            Navigation.OpenFromHome(new FrmTotalResidents());
        }

        private void guna2Button2_Click(object sender, EventArgs e)
        {
            Navigation.OpenFromHome(new FrmActivityLog());
        }

        private void guna2Button4_Click(object sender, EventArgs e)
        {
            Navigation.OpenFromHome(new FrmUserManagement());
        }

        private void guna2Button1_Click(object sender, EventArgs e)
        {
            Navigation.OpenFromHome(new Form11());
        }

        private void guna2Button23_Click(object sender, EventArgs e)
        {
            Navigation.Logout(this);
        }

        private void guna2Button9_Click(object sender, EventArgs e)
        {
            Navigation.OpenFromHome(new FrmDocumentRequestManagement());
        }

        private void guna2Button10_Click(object sender, EventArgs e)
        {
            Navigation.OpenFromHome(new FrmTotalResidents());
        }

        private void guna2Button21_Click(object sender, EventArgs e)
        {
            Navigation.OpenFromHome(new FrmActivityLog());
        }

        private void label27_Click(object sender, EventArgs e) { }
        private void label15_Click(object sender, EventArgs e) { }
        private void guna2Button5_Click(object sender, EventArgs e) { }
        private void guna2Button7_Click(object sender, EventArgs e) { }
        private void guna2Separator3_Click(object sender, EventArgs e) { }
        private void guna2Separator2_Click(object sender, EventArgs e) { }
    }
}
