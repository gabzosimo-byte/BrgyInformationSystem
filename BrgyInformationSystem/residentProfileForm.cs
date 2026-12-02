using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem
{
    public partial class residentProfileForm : Form
    {
        private int residentId;
        private Resident resident;
        private Image displayedPhoto;
        private int? OwnerUserId => Session.CurrentUser?.Role == "Resident" ? Session.CurrentUser.UserID : (int?)null;

        public residentProfileForm() : this(0) { }

        internal residentProfileForm(int residentId)
        {
            this.residentId = residentId;
            InitializeComponent();
            Load += (s, e) => WorkflowUi.Run(this, LoadProfile);
            Disposed += (s, e) => displayedPhoto?.Dispose();
        }

        private void LoadProfile()
        {
            if (OwnerUserId.HasValue)
                resident = ResidentRepository.GetByUserId(OwnerUserId.Value);
            else
            {
                Navigation.RequireModule("Residents");
                resident = residentId > 0 ? ResidentRepository.GetById(residentId) : null;
            }
            if (resident == null) throw new InvalidOperationException("Resident profile is unavailable.");
            residentId = resident.ResidentID;
            lblStatus.Text = resident.IsArchived ? "Archived" : "Active";
            lblResidentIDValue.Text = residentId.ToString();
            lblFirstNameValue.Text = resident.FirstName;
            iblResidentLastNameValue.Text = resident.LastName;
            lblResidentSexValue.Text = resident.Sex;
            lblResidentBirthDateValue.Text = resident.DateOfBirth?.ToString("d") ?? "—";
            lblResidentAgeValue.Text = resident.DateOfBirth.HasValue ? Age(resident.DateOfBirth.Value).ToString() : "—";
            lblVotersValue.Text = resident.IsVoter.HasValue ? (resident.IsVoter.Value ? "Yes" : "No") : "Unrecorded";
            lblCivilStatusValue.Text = resident.CivilStatus;
            lblNationalityValue.Text = resident.Nationality;
            lblOccupationValue.Text = resident.Occupation;
            lblHouseholdValue.Text = resident.HouseholdID.HasValue ? HouseholdRepository.GetById(resident.HouseholdID.Value)?.HouseholdNumber : "";
            lblEmailValue.Text = resident.Email;
            lblContactValue.Text = resident.ContactNumber;
            lblAddressValue.Text = resident.Address;
            blRegistrationDateValue.Text = resident.RegistrationDate.ToString("d");
            var photo = WorkflowUi.LoadResidentPhoto(residentId, OwnerUserId);
            if (photo != null)
            {
                var previous = displayedPhoto;
                displayedPhoto = photo;
                picResident.Image = displayedPhoto;
                picResident.SizeMode = PictureBoxSizeMode.Zoom;
                previous?.Dispose();
            }
        }

        private void btnChangePhoto_Click(object sender, EventArgs e)
        {
            WorkflowUi.Run(this, () =>
            {
                if (resident == null) throw new InvalidOperationException("Resident profile is unavailable.");
                using (var dialog = new OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp" })
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    if (new FileInfo(dialog.FileName).Length > 5 * 1024 * 1024)
                        throw new ArgumentException("Choose an image under 5 MB.");
                    var bytes = File.ReadAllBytes(dialog.FileName);
                    using (var stream = new MemoryStream(bytes))
                    using (var image = Image.FromStream(stream, true, true))
                        if (image.Width > 4096 || image.Height > 4096)
                            throw new ArgumentException("Choose an image no larger than 4096 pixels per side.");
                    WorkflowRepository.SavePhoto(residentId, OwnerUserId, bytes);
                    WorkflowUi.Log("Change Resident Photo", "Resident #" + residentId);
                    LoadProfile();
                }
            });
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            WorkflowUi.Run(this, () =>
            {
                if (resident == null) throw new InvalidOperationException("Resident profile is unavailable.");
                var fields = WorkflowUi.EditFields(this, "Edit Contact Information",
                    ("Address", resident.Address, 255, false), ("Email", resident.Email, 100, false),
                    ("Contact number", resident.ContactNumber, 20, false));
                if (fields == null) return;
                if (string.IsNullOrWhiteSpace(fields[0])) throw new ArgumentException("Enter your address.");
                WorkflowRepository.SaveResidentContact(residentId, OwnerUserId, fields[0].Trim(), fields[1].Trim(), fields[2].Trim());
                WorkflowUi.Log("Edit Resident Profile", "Resident #" + residentId);
                LoadProfile();
            });
        }

        private static int Age(DateTime dob)
        {
            DateTime today = DateTime.Today;
            int age = today.Year - dob.Year;
            return dob.Date > today.AddYears(-age) ? age - 1 : age;
        }
    }
}
