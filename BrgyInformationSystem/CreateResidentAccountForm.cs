using System;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem
{
    public partial class CreateResidentAccountForm : Form
    {
        private readonly int residentId;
        private readonly Resident draft;
        internal int RegisteredResidentId { get; private set; }

        public CreateResidentAccountForm() : this(0) { }

        internal CreateResidentAccountForm(int residentId, Resident draft = null)
        {
            this.residentId = residentId;
            this.draft = draft;
            InitializeComponent();
            txtPassword.UseSystemPasswordChar = true;
            txtUsername.MaxLength = 50;
            txtFirstName.MaxLength = txtMiddleName.MaxLength = txtLastName.MaxLength = 50;
            txtAddress.MaxLength = 255;
            dtpBirthDate.MaxDate = DateTime.Today;
            dtpBirthDate.ShowCheckBox = true;
            dtpBirthDate.Checked = false;
            AcceptButton = btnCreateAccount;
            CancelButton = btnCancel;
            Load += (s, e) => WorkflowUi.Run(this, LoadResident);
            btnCancel.Click += (s, e) => Close();
            btnCreateAccount.Click += (s, e) => WorkflowUi.Run(this, CreateAccount);
        }

        private void LoadResident()
        {
            if (residentId != 0) btnCreateAccount.Enabled = false;
            var resident = residentId == 0 ? draft : ResidentRepository.GetById(residentId);
            if (resident == null)
            {
                if (residentId != 0)
                    throw new InvalidOperationException("No resident found with ID " + residentId + ".");
                return;
            }
            txtFirstName.Text = resident.FirstName;
            txtMiddleName.Text = resident.MiddleName;
            txtLastName.Text = resident.LastName;
            cmbSuffix.SelectedIndex = cmbSuffix.Items.IndexOf(resident.Suffix ?? "None");
            cmbSex.SelectedIndex = resident.Sex == null ? -1 : cmbSex.Items.IndexOf(resident.Sex);
            txtAddress.Text = resident.Address;
            if (resident.DateOfBirth is DateTime birthDate && birthDate >= dtpBirthDate.MinDate && birthDate <= dtpBirthDate.MaxDate)
            {
                dtpBirthDate.Value = birthDate;
                dtpBirthDate.Checked = true;
            }
            if (residentId == 0) return;
            txtFirstName.Enabled = txtMiddleName.Enabled = txtLastName.Enabled =
                cmbSuffix.Enabled = cmbSex.Enabled = txtAddress.Enabled = dtpBirthDate.Enabled = false;
            btnCreateAccount.Enabled = !resident.IsArchived && resident.UserID == null;
            lblSubtitle.Text = btnCreateAccount.Enabled ? "Link a login to resident #" + residentId :
                "Select an active resident without an existing login.";
        }

        private void CreateAccount()
        {
            Navigation.RequireModule("Residents");
            var resident = residentId > 0 ? ResidentRepository.GetById(residentId) : draft ?? new Resident();
            if (resident == null) throw new InvalidOperationException("Resident not found.");
            if (residentId == 0)
            {
                resident.FirstName = txtFirstName.Text.Trim();
                resident.MiddleName = Optional(txtMiddleName.Text);
                resident.LastName = txtLastName.Text.Trim();
                resident.Suffix = cmbSuffix.Text == "None" ? null : Optional(cmbSuffix.Text);
                resident.Sex = Optional(cmbSex.Text);
                resident.Address = txtAddress.Text.Trim();
                resident.DateOfBirth = dtpBirthDate.Checked ? dtpBirthDate.Value.Date : (DateTime?)null;
                if (string.IsNullOrEmpty(resident.FirstName) || string.IsNullOrEmpty(resident.LastName) ||
                    string.IsNullOrEmpty(resident.Address) || resident.Sex == null || resident.DateOfBirth == null)
                    throw new ArgumentException("Enter the resident's name, address, sex, and birth date.");
            }
            RegisteredResidentId = WorkflowRepository.RegisterResident(resident, residentId, txtUsername.Text, txtPassword.Text);
            WorkflowUi.Log("Create Resident Account", "Created login for resident #" + RegisteredResidentId);
            MessageBox.Show(this, "Resident account created.", "Resident Account");
            DialogResult = DialogResult.OK;
        }

        private static string Optional(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
