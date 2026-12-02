using System;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem
{
    public partial class FrmLogin : Form
    {
        public FrmLogin()
        {
            InitializeComponent();

            txtPassword.UseSystemPasswordChar = true;

            btnLogin.Click -= btnLogin_Click;
            btnLogin.Click -= btnLogin_Click_1;
            btnLogin.Click += btnLogin_Click_1;
            AcceptButton = btnLogin;
        }

        private void FrmLogin_Load(object sender, EventArgs e)
        {
            txtUsername.Clear();
            txtPassword.Clear();
            txtUsername.Focus();
        }

        private void btnLogin_Click_1(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show(
                    "Please enter your username and password.",
                    "Login Required",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            Session.CurrentUser = null;

            try
            {
                User user = UserRepository.Authenticate(username, password);

                if (user == null)
                {
                    MessageBox.Show(
                        "Invalid username or password.",
                        "Login Failed",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error
                    );

                    txtPassword.Clear();
                    txtPassword.Focus();
                    return;
                }

                if (string.IsNullOrWhiteSpace(user.Role))
                {
                    MessageBox.Show(
                        "Your account has no assigned role. Please contact the administrator.",
                        "Access Denied",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );
                    return;
                }

                Form dashboard;

                switch (user.Role.Trim().ToLowerInvariant())
                {
                    case "administrator":
                        dashboard = new FrmAdminDashboard();
                        break;

                    case "staff":
                        dashboard = new FrmStaffDashboard();
                        break;

                    case "resident":
                        dashboard = new ResidentDashboard();
                        break;

                    default:
                        MessageBox.Show(
                            "Unknown user role: " + user.Role,
                            "Access Denied",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning
                        );
                        return;
                }

                Session.CurrentUser = user;

                // Record login without blocking authentication.
                try
                {
                    ActivityLogRepository.Log(
                        user.UserID,
                        "Login",
                        "User logged in."
                    );
                }
                catch (Exception)
                {
                    // Login can continue even if activity logging fails.
                }

                MessageBox.Show(
                    "Welcome to Barangay Information Management System, "
                    + user.Username + "!",
                    "Login Successful",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );

                dashboard.FormClosed += (s, args) =>
                {
                    if (!Visible) Close();
                };

                txtUsername.Clear();
                txtPassword.Clear();

                dashboard.Show();
                this.Hide();
            }
            catch (Exception ex)
            {
                Session.CurrentUser = null;

                MessageBox.Show(
                    "Login Error: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
        }

        private void label1_Click(object sender, EventArgs e)
        {
        }

        private void guna2Panel1_Paint(object sender, PaintEventArgs e)
        {
        }

        private void txtUsername_TextChanged(object sender, EventArgs e)
        {
        }
    }
}