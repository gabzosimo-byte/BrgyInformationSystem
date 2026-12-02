using System;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;

namespace BrgyInformationSystem
{
    public partial class ChangePassword : Form
    {
        public ChangePassword()
        {
            InitializeComponent();
            guna2TextBox6.Text = Session.CurrentUser?.Username ?? "";
            guna2TextBox6.ReadOnly = true;
            guna2TextBox1.UseSystemPasswordChar = guna2TextBox2.UseSystemPasswordChar = guna2TextBox3.UseSystemPasswordChar = true;
            guna2Button1.Click += (s, e) => Close();
            guna2Button14.Click += (s, e) => WorkflowUi.Run(this, SavePassword);
        }

        private void SavePassword()
        {
            if (Session.CurrentUser == null) throw new InvalidOperationException("Log in first.");
            if (guna2TextBox2.Text != guna2TextBox3.Text) throw new ArgumentException("The new passwords must match.");
            using (var confirmation = new Changepasswordcsoutput())
                if (confirmation.ShowDialog(this) != DialogResult.Yes) return;
            UserRepository.ChangePassword(Session.CurrentUser.UserID, guna2TextBox1.Text, guna2TextBox2.Text);
            WorkflowUi.Log("Change Password");
            MessageBox.Show(this, "Password changed.", "Change Password");
            DialogResult = DialogResult.OK;
        }
    }
}
