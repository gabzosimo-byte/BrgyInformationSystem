
using System;
using System.Drawing;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;
using BrgyInformationSystem.Models;
using Guna.UI2.WinForms;

namespace BrgyInformationSystem
{
    public partial class ResidentDashboard : Form
    {
        private readonly Image defaultResidentPhoto;
        private Bitmap displayedResidentPhoto;

        public ResidentDashboard()
        {
            InitializeComponent();
            defaultResidentPhoto = picResident.Image;
            Disposed += (s, e) => displayedResidentPhoto?.Dispose();
            Navigation.SetHome(this);

            this.Load += LoadResidentInformation;
            btnCreateRequest.Click += btnCreateRequest_Click;
            AddResidentMenu();
        }

        private void AddResidentMenu()
        {
            var profileButton = new Guna2Button
            {
                Name = "btnMyProfile",
                Text = "My Profile",
                FillColor = btnCreateRequest.FillColor,
                ForeColor = btnCreateRequest.ForeColor,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                BorderRadius = 8,
                Cursor = Cursors.Hand,
                Size = new Size(132, 42)
            };
            var logoutButton = new Guna2Button
            {
                Name = "btnResidentLogout",
                Text = "Log Out",
                FillColor = Color.White,
                ForeColor = btnCreateRequest.FillColor,
                BorderColor = pnlCreateRequest.BorderColor,
                BorderThickness = 1,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                BorderRadius = 8,
                Cursor = Cursors.Hand,
                Size = new Size(110, 42),
                TabIndex = 1
            };
            profileButton.Click += (s, e) => WorkflowUi.Run(this, () =>
            {
                using (var profile = new residentProfileForm()) profile.ShowDialog(this);
                LoadResidentInformation(this, EventArgs.Empty);
            });
            logoutButton.Click += (s, e) => Navigation.Logout(this);
            var menu = new Panel
            {
                Name = "pnlResidentMenu",
                BackColor = BackColor,
                Size = new Size(profileButton.Width + logoutButton.Width + 8, profileButton.Height)
            };
            logoutButton.Left = profileButton.Width + 8;
            menu.Controls.Add(profileButton);
            menu.Controls.Add(logoutButton);
            Controls.Add(menu);
            menu.BringToFront();

            void PositionMenu()
            {
                int right = Math.Min(picBarangayHall.Right, ClientSize.Width) - guna2Panel1.Left;
                menu.Location = new Point(Math.Max(0, right - menu.Width), guna2Panel1.Top + 18);
            }

            ClientSizeChanged += (s, e) => PositionMenu();
            PositionMenu();
        }

        private void LoadResidentInformation(object sender, EventArgs e)
        {
            var user = Session.CurrentUser;
            if (user == null)
            {
                DisplayResidentPhoto(null);
                MessageBox.Show("Your session has expired. Please log in again.");
                Navigation.Logout(this);
                return;
            }

            try
            {
                Resident resident = ResidentRepository.GetByUserId(
                    user.UserID
                );

                if (resident == null)
                {
                    DisplayResidentPhoto(null);
                    lblResidentName.Text = "Resident Name: Not Found";
                    lblResidentID.Text = "Resident ID: Not Found";

                    MessageBox.Show(
                        "Your account is not linked to a resident record. Please contact the administrator.",
                        "Resident Record Not Found",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );

                    return;
                }

                lblResidentName.Text = resident.FullName;
                lblResidentID.Text = "Resident ID: " + resident.ResidentID;
                DisplayResidentPhoto(WorkflowUi.LoadResidentPhoto(resident.ResidentID, user.UserID));
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to load resident information:\n" + ex.Message,
                    "Dashboard Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private void DisplayResidentPhoto(Bitmap photo)
        {
            var previous = displayedResidentPhoto;
            displayedResidentPhoto = photo;
            picResident.Image = photo ?? defaultResidentPhoto;
            previous?.Dispose();
        }

        private void btnCreateRequest_Click(object sender, EventArgs e)
        {
            using (CreateRequestForm requestForm = new CreateRequestForm())
            {
                requestForm.ShowDialog(this);
            }
        }
    }
}
