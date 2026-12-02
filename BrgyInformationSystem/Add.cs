using System;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem
{
    public partial class Add : Form
    {
        public Add()
        {
            InitializeComponent();
            guna2ComboBox4.Items.Clear();
            guna2ComboBox4.Items.Add("Staff");
            guna2ComboBox4.SelectedIndex = 0;
            guna2ComboBox1.Items.Clear();
            guna2ComboBox1.Items.AddRange(new object[] { "Active", "Inactive" });
            guna2ComboBox1.SelectedIndex = 0;
            guna2TextBox6.MaxLength = 150;
            guna2Button1.Click += (s, e) => Close();
            guna2Button14.Click += (s, e) => WorkflowUi.Run(this, SaveAccount);
        }

        private void SaveAccount()
        {
            Navigation.RequireAdministrator();
            if (string.IsNullOrWhiteSpace(guna2TextBox6.Text)) throw new ArgumentException("Enter the staff member's full name.");
            var fields = WorkflowUi.EditFields(this, "Staff Login", ("Username", "", 50, false),
                ("Password", "", 128, true), ("Confirm password", "", 128, true));
            if (fields == null) return;
            if (fields[1] != fields[2]) throw new ArgumentException("Passwords must match.");
            using (var confirmation = new AddCsOutput())
                if (confirmation.ShowDialog(this) != DialogResult.Yes) return;
            UserRepository.Create(new User { Username = fields[0], FullName = guna2TextBox6.Text.Trim(),
                Role = "Staff", IsActive = guna2ComboBox1.SelectedIndex == 0 }, fields[1]);
            WorkflowUi.Log("Add Staff Account", fields[0].Trim());
            DialogResult = DialogResult.OK;
        }
    }
}
