using System;
using System.Linq;
using BrgyInformationSystem.DataAccess;
using System.Windows.Forms;

namespace BrgyInformationSystem
{

    public partial class FrmUserManagement : Form
    {
        public FrmUserManagement()
        {
            InitializeComponent();

            guna2Button3.Click += (s, e) => Navigation.ReturnHome(this);     // Dashboard
            guna2Button2.Click += (s, e) => Navigation.SwitchTo(this, new FrmActivityLog());
            guna2Button1.Click += (s, e) => Navigation.SwitchTo(this, new Form11());
            guna2Button12.Click += (s, e) => Navigation.SwitchTo(this, new SystemAccess());
            guna2Button13.Click += (s, e) => Navigation.SwitchTo(this, new ManageStaffAccounts());
            guna2Button14.Click += (s, e) => Navigation.SwitchTo(this, new Form11());
            guna2Button15.Click += (s, e) => Navigation.SwitchTo(this, new FrmActivityLog());
            guna2Button23.Click += (s, e) => Navigation.Logout(this);        // Log out
        }

        private void label26_Click(object sender, EventArgs e)
        {

        }

        private void FrmUserManagement_Load(object sender, EventArgs e)
        {
            WorkflowUi.Run(this, () =>
            {
                var users = UserRepository.GetAll();
                label6.Text = users.Count.ToString();
                label9.Text = users.Count(u => u.IsActive).ToString();
                label11.Text = users.Count(u => !u.IsActive).ToString();
                label15.Text = ActivityLogRepository.Count().ToString();
            });
        }
    }
}