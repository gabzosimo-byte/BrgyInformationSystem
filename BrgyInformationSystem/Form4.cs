using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;
using BrgyInformationSystem.Models;
using Guna.UI2.WinForms;

namespace BrgyInformationSystem
{
    // Manage Residents: add a new resident profile, or look up one by Resident ID and edit it.
    // Login accounts are created on the separate "Create Resident Account" form.
    public partial class FrmManageResidents : Form
    {
        private string _middleName;
        private DateTime? _birthDate;
        private DateTime _displayedBirthDate;
        private int _residentId = 0;          // 0 = new resident, otherwise the ID being edited

        // Household dropdown item. Id is null for "(none)".
        private class HouseholdItem
        {
            public int? Id;
            public string Text;
            public override string ToString() { return Text; }
        }

        public FrmManageResidents()
        {
            InitializeComponent();
            KeyPreview = true;
            guna2TextBox5.MaxLength = guna2TextBox6.MaxLength = 50;
            guna2TextBox9.MaxLength = 20;
            guna2TextBox8.MaxLength = 255;
            guna2TextBox3.MaxLength = guna2TextBox2.MaxLength = 100;
            guna2DateTimePicker2.Enabled = false;
            KeyDown += ResidentShortcuts;

            guna2Button1.Click += (s2, e2) => Navigation.ReturnHome(this);                // Dashboard
            guna2Button3.Click += (s2, e2) => Navigation.SwitchTo(this, new FrmManageHouseholds());
            guna2Button6.Click += (s2, e2) => Navigation.SwitchTo(this, new FrmDocumentRequestManagement());
            guna2Button11.Click += (s2, e2) => Navigation.SwitchTo(this, new FrmReport());
            guna2Button23.Click += (s2, e2) => Navigation.Logout(this);                   // Log out

            guna2TextBox1.KeyDown += guna2TextBox1_KeyDown;
            guna2ToggleSwitch2.Click += (s, e) => guna2ToggleSwitch2.Tag = guna2ToggleSwitch2.Checked;
            guna2DateTimePicker1.ValueChanged += guna2DateTimePicker1_ValueChanged;
            guna2Panel9.Click += OpenCreateAccount;
            label34.Click += OpenCreateAccount;
            guna2Panel7.Click += OpenResidentProfile;
            label32.Click += OpenResidentProfile;
            var saveStatusButton = new Guna2Button
            {
                Name = "btnSaveResidentStatus",
                Text = "Save Status",
                Location = new Point(guna2ComboBox6.Left, guna2ComboBox6.Bottom + 8),
                Size = new Size(guna2ComboBox6.Width, 32),
                FillColor = guna2Panel7.BackColor,
                ForeColor = Color.Black,
                Font = label31.Font,
                Cursor = Cursors.Hand,
                Enabled = false,
                TabIndex = guna2ComboBox6.TabIndex + 1
            };
            saveStatusButton.Click += (s, e) => WorkflowUi.Run(this, SaveResidentStatus);
            void UpdateStatusButton() => saveStatusButton.Enabled = _residentId > 0 &&
                int.TryParse(guna2TextBox1.Text, out int id) && id == _residentId;
            guna2ComboBox6.SelectedIndexChanged += (s, e) => UpdateStatusButton();
            guna2TextBox1.TextChanged += (s, e) => UpdateStatusButton();
            guna2Panel4.Controls.Add(saveStatusButton);
            saveStatusButton.BringToFront();
        }

        // ---------- Form load ----------

        private void Form4_Load(object sender, EventArgs e)
        {
            guna2DateTimePicker1.MinDate = new DateTime(1900, 1, 1);
            guna2DateTimePicker1.MaxDate = DateTime.Today;

            FillStaticLists();

            try
            {
                LoadHouseholds();
                LoadCounts();
            }
            catch (SqlException ex)
            {
                ShowDbError(ex);
            }

            ClearForm();
        }

        private void FillStaticLists()
        {
            guna2ComboBox5.Items.Clear();                       // Sex
            guna2ComboBox5.Items.AddRange(new object[] { "Male", "Female" });

            guna2ComboBox2.Items.Clear();                       // Civil Status
            guna2ComboBox2.Items.AddRange(new object[] { "Single", "Married", "Widowed", "Separated" });

            guna2ComboBox1.Items.Clear();                       // Nationality
            guna2ComboBox1.Items.AddRange(new object[] { "Filipino", "Others" });

            guna2ComboBox4.Items.Clear();                       // Suffix
            guna2ComboBox4.Items.AddRange(new object[] { "None", "Jr.", "Sr.", "II", "III", "IV" });

            guna2ComboBox6.Items.Clear();                       // Status
            guna2ComboBox6.Items.AddRange(new object[] { "Active", "Archived" });
        }

        private void LoadHouseholds()
        {
            guna2ComboBox3.Items.Clear();
            guna2ComboBox3.Items.Add(new HouseholdItem { Id = null, Text = "(none)" });

            foreach (Household h in HouseholdRepository.GetAll())
            {
                guna2ComboBox3.Items.Add(new HouseholdItem
                {
                    Id = h.HouseholdID,
                    Text = h.HouseholdNumber + " - " + (h.Address ?? "")
                });
            }
            guna2ComboBox3.SelectedIndex = 0;
        }

        // Fills the dashboard numbers at the top of this screen.
        private void LoadCounts()
        {
            label6.Text = CountScalar("SELECT COUNT(*) FROM dbo.Residents").ToString();
            label9.Text = DashboardRepository.CountResidents().ToString();
            label11.Text = CountScalar("SELECT COUNT(*) FROM dbo.DocumentRequests WHERE Status = 'Processing'").ToString();
            label15.Text = DashboardRepository.CountHouseholds().ToString();
        }

        private static int CountScalar(string sql)
        {
            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        // ---------- Keyboard actions (preserve existing layout) ----------

        private void ResidentShortcuts(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.S) { e.SuppressKeyPress = true; SaveResident(); }
            else if (e.Control && e.KeyCode == Keys.N) { e.SuppressKeyPress = true; ClearForm(); }
            else if (e.Control && e.KeyCode == Keys.M) { e.SuppressKeyPress = true; EditMiddleName(); }
        }

        // ---------- Search by Resident ID (type the ID, press Enter) ----------

        private void guna2TextBox1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;

            string text = guna2TextBox1.Text.Trim();
            if (text.Length == 0)
            {
                ClearForm();
                return;
            }

            int id;
            if (!int.TryParse(text, out id))
            {
                Warn("Resident ID must be a number.", guna2TextBox1);
                return;
            }

            try
            {
                Resident r = ResidentRepository.GetById(id);
                if (r == null)
                {
                    Warn("No resident found with ID " + id + ".", guna2TextBox1);
                    return;
                }
                ShowResident(r);
            }
            catch (SqlException ex)
            {
                ShowDbError(ex);
            }
        }

        private void ShowResident(Resident r)
        {
            _residentId = r.ResidentID;
            _middleName = r.MiddleName;

            guna2TextBox1.Text = r.ResidentID.ToString();
            guna2TextBox5.Text = r.FirstName;
            guna2TextBox6.Text = r.LastName;
            SelectCombo(guna2ComboBox4, r.Suffix ?? "None");
            guna2DateTimePicker1.Value = r.DateOfBirth.HasValue && r.DateOfBirth.Value >= guna2DateTimePicker1.MinDate &&
                r.DateOfBirth.Value <= guna2DateTimePicker1.MaxDate ? r.DateOfBirth.Value : DateTime.Today;
            _birthDate = r.DateOfBirth;
            _displayedBirthDate = guna2DateTimePicker1.Value.Date;
            guna2TextBox7.Text = _birthDate.HasValue ? CalculateAge(_birthDate.Value).ToString() : "";
            SelectCombo(guna2ComboBox5, r.Sex);
            SelectCombo(guna2ComboBox2, r.CivilStatus);
            SelectCombo(guna2ComboBox1, r.Nationality);
            guna2TextBox9.Text = r.ContactNumber ?? "";
            guna2TextBox8.Text = r.Address ?? "";
            guna2TextBox3.Text = r.Email ?? "";
            guna2TextBox2.Text = r.Occupation ?? "";
            guna2ToggleSwitch1.Checked = r.IsPWD;
            guna2ToggleSwitch2.Checked = r.IsVoter == true;
            guna2ToggleSwitch2.Tag = r.IsVoter;
            SelectHousehold(r.HouseholdID);
            guna2DateTimePicker2.Value = r.RegistrationDate;
            guna2ComboBox6.SelectedIndex = r.IsArchived ? 1 : 0;
        }

        // ---------- Save (add new, or update the one being edited) ----------

        private void SaveResident()
        {
            WorkflowUi.Run(this, SaveResidentRecord);
        }

        private void SaveResidentStatus()
        {
            Navigation.RequireModule("Residents");
            if (_residentId <= 0 || ReadTargetResidentId() != _residentId)
                throw new InvalidOperationException("Enter the Resident ID and press Enter to load the record.");
            var resident = ResidentRepository.GetById(_residentId) ?? throw new InvalidOperationException("Resident not found.");
            bool archive = guna2ComboBox6.SelectedIndex == 1;
            if (resident.IsArchived == archive) return;
            var action = archive ? "Archive" : "Restore";
            if (MessageBox.Show(this, action + " " + resident.FullName + "?", action + " Resident",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            ResidentRepository.SetArchived(resident.ResidentID, archive);
            Log(action + " Resident", "Resident #" + resident.ResidentID);
            LoadCounts();
        }

        private void EditMiddleName()
        {
            var fields = WorkflowUi.EditFields(this, "Resident Middle Name", ("Middle name (optional)", _middleName, 50, false));
            if (fields != null)
                _middleName = NullIfEmpty(fields[0]);
        }

        private void SaveResidentRecord()
        {
            Navigation.RequireModule("Residents");
            if (ReadTargetResidentId() != _residentId)
                throw new InvalidOperationException("Press Enter to load that resident before saving changes.");

            var r = ReadResidentFields();
            if (r.FirstName.Length == 0) { Warn("First name is required.", guna2TextBox5); return; }
            if (r.LastName.Length == 0) { Warn("Last name is required.", guna2TextBox6); return; }
            if (r.Sex.Length == 0) { Warn("Please select a sex.", guna2ComboBox5); return; }
            if (r.Address.Length == 0) { Warn("Address is required.", guna2TextBox8); return; }

            try
            {
                if (_residentId == 0)
                {
                    int newId = ResidentRepository.Add(r);
 

                    Log("Add Resident", "Added resident #" + newId + " (" + r.FullName + ").");
                    _residentId = newId;
                }
                else
                {
                    r.ResidentID = _residentId;
                    ResidentRepository.Update(r);
 

                    Log("Update Resident", "Updated resident #" + _residentId + " (" + r.FullName + ").");
                }

                Resident saved = ResidentRepository.GetById(_residentId);
                if (saved != null) ShowResident(saved);

                LoadCounts();
                MessageBox.Show("Resident saved.", "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (SqlException ex)
            {
                ShowDbError(ex);
            }
        }

        // ---------- Clear the form for a new resident ----------

        private void ClearForm()
        {
            _residentId = 0;
            _middleName = null;

            guna2TextBox1.Text = "";
            guna2TextBox5.Text = "";
            guna2TextBox6.Text = "";
            guna2TextBox8.Text = "";
            guna2TextBox9.Text = "";
            guna2TextBox3.Text = "";
            guna2TextBox2.Text = "";
            guna2TextBox7.Text = "";

            guna2ComboBox4.SelectedIndex = 0;     // None
            guna2ComboBox5.SelectedIndex = -1;    // Sex
            guna2ComboBox2.SelectedIndex = -1;    // Civil status
            guna2ComboBox1.SelectedIndex = 0;     // Filipino
            guna2ComboBox3.SelectedIndex = 0;     // (none)
            guna2ComboBox6.SelectedIndex = 0;     // Active

            guna2DateTimePicker1.Value = DateTime.Today.AddYears(-18);
            _birthDate = null;
            _displayedBirthDate = guna2DateTimePicker1.Value.Date;
            guna2TextBox7.Text = CalculateAge(guna2DateTimePicker1.Value).ToString();
            guna2DateTimePicker2.Value = DateTime.Now;

            guna2ToggleSwitch1.Checked = false;
            guna2ToggleSwitch2.Checked = false;
            guna2ToggleSwitch2.Tag = null;
        }

        // ---------- Age updates when the date of birth changes ----------

        private void guna2DateTimePicker1_ValueChanged(object sender, EventArgs e)
        {
            _birthDate = guna2DateTimePicker1.Value.Date;
            guna2TextBox7.Text = CalculateAge(_birthDate.Value).ToString();
        }

        private static int CalculateAge(DateTime dob)
        {
            DateTime today = DateTime.Today;
            int age = today.Year - dob.Year;
            return dob.Date > today.AddYears(-age) ? age - 1 : age;
        }

        // ---------- Opens the Create Resident Account form (the panel at the bottom-left) ----------

        private void OpenCreateAccount(object sender, EventArgs e)
        {
            WorkflowUi.Run(this, () =>
            {
                Navigation.RequireModule("Residents");
                int residentId = ReadTargetResidentId();
                var draft = residentId == 0 ? ReadResidentFields() : null;
                if (draft?.IsArchived == true)
                    throw new InvalidOperationException("Set the resident status to Active to create a login.");

                using (var dialog = new CreateResidentAccountForm(residentId, draft))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    ShowResident(ResidentRepository.GetById(dialog.RegisteredResidentId));
                    LoadCounts();
                }
            });
        }

        private void OpenResidentProfile(object sender, EventArgs e)
        {
            WorkflowUi.Run(this, () =>
            {
                Navigation.RequireModule("Residents");
                int residentId = ReadTargetResidentId();
                if (residentId == 0)
                    throw new InvalidOperationException("Save the resident with Ctrl+S or enter an existing Resident ID.");
                using (var profile = new residentProfileForm(residentId)) profile.ShowDialog(this);
                var resident = ResidentRepository.GetById(residentId);
                if (resident != null) ShowResident(resident);
            });
        }

        private int ReadTargetResidentId()
        {
            string text = guna2TextBox1.Text.Trim();
            if (text.Length == 0)
            {
                if (_residentId != 0)
                    throw new InvalidOperationException("Enter the resident's ID or press Ctrl+N to start a new record.");
                return 0;
            }
            if (!int.TryParse(text, out int residentId) || residentId <= 0)
                throw new ArgumentException("Enter a valid Resident ID.");
            return residentId;
        }

        private Resident ReadResidentFields()
        {
            string suffix = guna2ComboBox4.Text.Trim();
            DateTime displayedDate = guna2DateTimePicker1.Value.Date;
            return new Resident
            {
                FirstName = guna2TextBox5.Text.Trim(), MiddleName = _middleName,
                LastName = guna2TextBox6.Text.Trim(), Suffix = suffix == "None" ? null : NullIfEmpty(suffix),
                Sex = guna2ComboBox5.Text.Trim(), DateOfBirth = displayedDate == _displayedBirthDate ? _birthDate : displayedDate,
                CivilStatus = NullIfEmpty(guna2ComboBox2.Text), Nationality = NullIfEmpty(guna2ComboBox1.Text),
                Occupation = NullIfEmpty(guna2TextBox2.Text), ContactNumber = NullIfEmpty(guna2TextBox9.Text),
                Email = NullIfEmpty(guna2TextBox3.Text), Address = guna2TextBox8.Text.Trim(),
                IsPWD = guna2ToggleSwitch1.Checked, IsVoter = (bool?)guna2ToggleSwitch2.Tag,
                IsArchived = guna2ComboBox6.SelectedIndex == 1,
                HouseholdID = (guna2ComboBox3.SelectedItem as HouseholdItem)?.Id
            };
        }

        // ---------- Helpers ----------

        private void SelectCombo(ComboBox cb, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                cb.SelectedIndex = -1;
                return;
            }

            int index = cb.Items.IndexOf(value);
            if (index < 0)
                index = cb.Items.Add(value);
            cb.SelectedIndex = index;
        }

        private void SelectHousehold(int? householdId)
        {
            guna2ComboBox3.SelectedIndex = 0;
            for (int i = 0; i < guna2ComboBox3.Items.Count; i++)
            {
                HouseholdItem item = guna2ComboBox3.Items[i] as HouseholdItem;
                if (item != null && item.Id == householdId)
                {
                    guna2ComboBox3.SelectedIndex = i;
                    return;
                }
            }
        }

        private static string NullIfEmpty(string s)
        {
            s = (s ?? "").Trim();
            return s.Length == 0 ? null : s;
        }

        private void Log(string action, string details)
        {
            WorkflowUi.Log(action, details);
        }

        private void Warn(string message, Control control)
        {
            MessageBox.Show(message, "Check the form", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            control.Focus();
        }

        private void ShowDbError(SqlException ex)
        {
            MessageBox.Show("Database error:\n" + ex.Message, "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        // ---------- Handlers already wired in the designer (kept so the designer still compiles) ----------

        private void label3_Click(object sender, EventArgs e) { }
        private void guna2Button11_Click(object sender, EventArgs e) { }
        private void guna2TextBox9_TextChanged(object sender, EventArgs e) { }
        private void label14_Click(object sender, EventArgs e) { }
        private void guna2Button5_Click(object sender, EventArgs e) { }
    }
}
