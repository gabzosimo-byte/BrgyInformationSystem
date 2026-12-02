using System;
using System.Linq;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;

namespace BrgyInformationSystem
{
    public partial class SystemAccess : Form
    {
        private readonly CheckBox[] staffOptions;

        public SystemAccess()
        {
            InitializeComponent();
            WorkflowUi.AdminLinks(this, guna2Button3, guna2Button4, guna2Button2, guna2Button1, guna2Button23);
            guna2Button14.Click += (s, e) => Navigation.SwitchTo(this, new FrmUserManagement());
            guna2Button6.Click += (s, e) => Navigation.SwitchTo(this, new FrmUserManagement());

            var options = new[] { radioButton4, radioButton5, radioButton6, radioButton7 };
            staffOptions = options.Select(option =>
            {
                var check = new CheckBox { Text = option.Text, Location = option.Location, AutoSize = true, Font = option.Font };
                option.Parent.Controls.Add(check);
                option.Hide();
                return check;
            }).ToArray();
            foreach (var option in new[] { radioButton3, radioButton8, radioButton9 })
                option.Hide();
            radioButton2.Text = "Barangay Staff";
            radioButton1.Text = "Administrator (full access)";
            radioButton2.Checked = true;
            radioButton1.CheckedChanged += (s, e) => SetRoleDisplay();
            Load += (s, e) => WorkflowUi.Run(this, LoadOptions);
            guna2Button5.Click += (s, e) => WorkflowUi.Run(this, SaveOptions);
        }

        private void SetRoleDisplay()
        {
            foreach (var check in staffOptions) check.Enabled = radioButton2.Checked;
            guna2Button5.Enabled = radioButton2.Checked;
            label3.Text = radioButton2.Checked ? "Staff Module Permissions" : "Administrators have access to all modules";
        }

        private void LoadOptions()
        {
            Navigation.RequireAdministrator();
            var permissions = WorkflowRepository.GetStaffPermissions();
            for (int i = 0; i < staffOptions.Length; i++)
                staffOptions[i].Checked = permissions[WorkflowRepository.StaffModules[i]];
            SetRoleDisplay();
        }

        private void SaveOptions()
        {
            Navigation.RequireAdministrator();
            WorkflowRepository.SaveStaffPermissions(staffOptions.Select(check => check.Checked).ToArray());
            WorkflowUi.Log("Update Staff Permissions");
            MessageBox.Show(this, "Staff permissions saved.", "System Access");
        }
    }
}
