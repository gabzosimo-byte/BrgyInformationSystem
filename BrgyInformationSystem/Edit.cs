using System;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem
{
    public partial class Edit : Form
    {
        private readonly User staff;
        private string password;

        public Edit() : this(null) { }

        internal Edit(User staff)
        {
            this.staff = staff;
            InitializeComponent();
            if (staff != null) Text = "Edit User - " + staff.Username;
            guna2TextBox6.Text = staff?.FullName ?? "";
            guna2TextBox6.MaxLength = 150;
            guna2ComboBox4.Items.Clear();
            guna2ComboBox4.Items.Add("Staff");
            guna2ComboBox4.SelectedIndex = 0;
            radioButton1.Hide();
            radioButton2.Hide();
            guna2ComboBox1.Items.Clear();
            guna2ComboBox1.Items.AddRange(new object[] { "Active", "Inactive" });
            guna2ComboBox1.SelectedIndex = staff?.IsActive == true ? 0 : 1;
            guna2Button1.Click += (s, e) => Close();
            guna2Button14.Click += (s, e) => WorkflowUi.Run(this, SaveAccount);
            WorkflowUi.AddActions(this, ("Set New Password", SetPassword));
        }

        private void SetPassword()
        {
            var fields = WorkflowUi.EditFields(this, "Reset Staff Password", ("New password", "", 128, true),
                ("Confirm password", "", 128, true));
            if (fields == null) return;
            if (fields[0].Length < 8 || fields[0] != fields[1])
                throw new ArgumentException("Enter matching passwords of at least eight characters.");
            password = fields[0];
            MessageBox.Show(this, "Save changes to apply the new password.", "Reset Staff Password");
        }

        private void SaveAccount()
        {
            Navigation.RequireAdministrator();
            if (staff == null || string.IsNullOrWhiteSpace(guna2TextBox6.Text)) throw new ArgumentException("Enter the staff member's name.");
            using (var confirmation = new EditCsOutput())
                if (confirmation.ShowDialog(this) != DialogResult.Yes) return;
            WorkflowRepository.EditStaff(staff.UserID, guna2TextBox6.Text.Trim(), guna2ComboBox1.SelectedIndex == 0, password);
            WorkflowUi.Log("Edit Staff Account", staff.Username);
            DialogResult = DialogResult.OK;
        }
    }
}
