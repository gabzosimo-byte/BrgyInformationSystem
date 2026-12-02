using System;
using System.Windows.Forms;

namespace BrgyInformationSystem
{

    public partial class FrmReport : Form
    {
        public FrmReport()
        {
            InitializeComponent();
            guna2Button2.Click += (s, e) => Navigation.SwitchTo(this, new ResidentsReport());
            guna2Button4.Click += (s, e) => Navigation.SwitchTo(this, new DocumentReports());
            guna2Button5.Click += (s, e) => Navigation.SwitchTo(this, new HouseholdReports());

            guna2Button1.Click += (s, e) => Navigation.ReturnHome(this);                              // Dashboard
            guna2Button3.Click += (s, e) => Navigation.SwitchTo(this, new FrmManageHouseholds());
            guna2Button6.Click += (s, e) => Navigation.SwitchTo(this, new FrmDocumentRequestManagement());
            guna2Button7.Click += (s, e) => Navigation.SwitchTo(this, new FrmManageResidents());
            guna2Button23.Click += (s, e) => Navigation.Logout(this);                                 // Log out
        }

        private void guna2Panel5_Paint(object sender, PaintEventArgs e)
        {
        }

        private void guna2Button2_Click(object sender, EventArgs e)
        {
        }
    }
}