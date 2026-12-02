using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem
{
    public partial class Form11 : Form
    {
        private BarangaySettings settings;
        private bool selectBarangayNameOnClick = true;

        public Form11()
        {
            InitializeComponent();
            WorkflowUi.AdminLinks(this, guna2Button4, guna2Button5, guna2Button3, guna2Button1, guna2Button23);
            guna2Button7.Click += (s, e) => Navigation.SwitchTo(this, new FrmUserManagement());
            guna2Button2.Click += (s, e) => WorkflowUi.Run(this, SaveSettings);
            label23.Cursor = Cursors.Hand;
            label13.Hide();
            label23.Click += (s, e) => OpenPassword();
            guna2TextBox6.ReadOnly = true;
            foreach (Control control in new Control[] { guna2TextBox10, guna2TextBox11, guna2TextBox12, label16 })
                control.Hide();
            label12.Text = "Document Number Prefix";
            label6.Text = "Certificate Paper Size";
            guna2ComboBox2.Items.Clear();
            guna2ComboBox2.Items.AddRange(new object[] { "Printer default", "A4", "Letter" });
            guna2TextBox5.MaxLength = 500;
            guna2TextBox8.MaxLength = 20;
            txtMunicipalityCity.MaxLength = txtProvince.MaxLength = 100;
            guna2TextBox1.MaxLength = 100;
            guna2TextBox1.Enter += (s, e) =>
            {
                selectBarangayNameOnClick = true;
                BeginInvoke((Action)(() =>
                {
                    if (selectBarangayNameOnClick && guna2TextBox1.ContainsFocus)
                        guna2TextBox1.SelectAll();
                }));
            };
            guna2TextBox1.KeyDown += (s, e) => selectBarangayNameOnClick = false;
            guna2TextBox1.MouseUp += SelectBarangayNameAfterClick;
            // The inner editor can handle the click without raising MouseUp on the outer control.
            foreach (var editor in guna2TextBox1.Controls.OfType<TextBoxBase>())
                editor.MouseUp += SelectBarangayNameAfterClick;
            EnableContentScrolling();
        }

        private void SelectBarangayNameAfterClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || !selectBarangayNameOnClick) return;
            selectBarangayNameOnClick = false;
            guna2TextBox1.SelectAll();
        }

        private void EnableContentScrolling()
        {
            var content = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            var controls = Controls.Cast<Control>().Where(control => control.Dock == DockStyle.None).ToArray();
            var origin = new Point(guna2Panel1.Width, guna2Panel2.Height);
            SuspendLayout();
            content.SuspendLayout();
            Controls.Add(content);
            content.BringToFront();
            foreach (var control in controls)
            {
                var location = control.Location;
                content.Controls.Add(control);
                control.Location = new Point(location.X - origin.X, location.Y - origin.Y);
            }
            content.ResumeLayout(true);
            ResumeLayout(true);
        }

        private void Form11_Load(object sender, EventArgs e)
        {
            WorkflowUi.Run(this, () =>
            {
                Navigation.RequireAdministrator();
                settings = SettingsRepository.Get() ?? throw new InvalidOperationException("Apply the database schema first.");
                guna2TextBox1.Text = SettingsFieldValue(settings.BarangayName, label7.Text, guna2TextBox1.PlaceholderText);
                txtMunicipalityCity.Text = SettingsFieldValue(settings.MunicipalityCity, label8.Text, txtMunicipalityCity.PlaceholderText);
                txtProvince.Text = SettingsFieldValue(settings.Province, label19.Text, txtProvince.PlaceholderText);
                guna2TextBox2.Text = settings.OfficeAddress;
                guna2TextBox3.Text = settings.ContactNumber;
                guna2TextBox4.Text = settings.Email;
                guna2TextBox5.Text = settings.DocumentText;
                guna2ComboBox2.SelectedItem = settings.PaperFormat ?? "Printer default";
                guna2TextBox8.Text = settings.DocumentNumberPrefix;
                guna2TextBox6.Text = Session.CurrentUser.Username;
                LoadLogo();
            });
        }

        private static string SettingsFieldValue(string value, string label, string hint)
        {
            // Older versions could save the field label or hint as the setting.
            return string.Equals(value?.Trim(), label, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value?.Trim(), hint, StringComparison.OrdinalIgnoreCase) ? "" : value ?? "";
        }

        private void SaveSettings()
        {
            Navigation.RequireAdministrator();
            if (settings == null) throw new InvalidOperationException("Settings could not be loaded.");
            settings.BarangayName = guna2TextBox1.Text;
            settings.MunicipalityCity = txtMunicipalityCity.Text;
            settings.Province = txtProvince.Text;
            settings.OfficeAddress = guna2TextBox2.Text;
            settings.ContactNumber = guna2TextBox3.Text;
            settings.Email = guna2TextBox4.Text;
            settings.DocumentText = guna2TextBox5.Text;
            settings.PaperFormat = guna2ComboBox2.SelectedIndex > 0 ? guna2ComboBox2.SelectedItem.ToString() : null;
            settings.DocumentNumberPrefix = guna2TextBox8.Text;
            SettingsRepository.Update(settings);
            WorkflowUi.Log("Update Settings");
            MessageBox.Show(this, "Settings saved.", "Settings");
        }

        private void LoadLogo()
        {
            label9.Text = File.Exists(settings.LogoPath) ? "Logo: " + Path.GetFileName(settings.LogoPath) : "Logo";
        }

        private void OpenPassword()
        {
            using (var dialog = new ChangePassword()) dialog.ShowDialog(this);
        }
    }
}
