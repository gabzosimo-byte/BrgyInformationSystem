using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;
using BrgyInformationSystem.Models;
using Guna.UI2.WinForms;

namespace BrgyInformationSystem
{
    public partial class ManageStaffAccounts : Form
    {
        private readonly Guna2Button removeBtn;

        public ManageStaffAccounts()
        {
            InitializeComponent();
            removeBtn = new Guna2Button
            {
                Name = "removeBtn",
                Text = "Remove User",
                Size = addBtn.Size,
                Top = addBtn.Top,
                BorderRadius = addBtn.BorderRadius,
                Font = addBtn.Font,
                FillColor = Color.Firebrick,
                ForeColor = addBtn.ForeColor
            };
            panel1.Controls.Add(removeBtn);
            var rightMargin = ClientSize.Width - panel1.Right;
            var panelMargin = panel1.Width - addBtn.Right;
            var buttonGap = addBtn.Left - editBtn.Right;
            var searchGap = editBtn.Left - guna2TextBox1.Right;
            var bottomMargin = ClientSize.Height - (panel1.Top + guna2DataGridView2.Bottom);
            void FitStaffControls()
            {
                panel1.Width = Math.Max(addBtn.Width + editBtn.Width + removeBtn.Width + panelMargin + 2 * buttonGap +
                    searchGap + guna2TextBox1.Left + 100,
                    ClientSize.Width - panel1.Left - rightMargin);
                removeBtn.Left = panel1.Width - panelMargin - removeBtn.Width;
                addBtn.Left = removeBtn.Left - buttonGap - addBtn.Width;
                editBtn.Left = addBtn.Left - buttonGap - editBtn.Width;
                guna2TextBox1.Width = editBtn.Left - searchGap - guna2TextBox1.Left;
                guna2Button7.Left = panel1.Right - guna2Button7.Width;
                guna2DataGridView2.Width = removeBtn.Right - guna2DataGridView2.Left;
                guna2DataGridView2.Height = Math.Max(70, ClientSize.Height - panel1.Top - guna2DataGridView2.Top - bottomMargin);
                panel1.Height = guna2DataGridView2.Bottom + bottomMargin;
            }
            ClientSizeChanged += (s, e) => FitStaffControls();
            FitStaffControls();
            WorkflowUi.AdminLinks(this, guna2Button3, guna2Button4, guna2Button2, guna2Button1, guna2Button23);
            guna2Button7.Click += (s, e) => Navigation.SwitchTo(this, new FrmUserManagement());
            WorkflowUi.SetGrid(guna2DataGridView2);
            guna2DataGridView2.Columns.Insert(1, new DataGridViewTextBoxColumn
            {
                Name = "UsernameColumn", HeaderText = "Username"
            });
            guna2DataGridView2.SelectionChanged += (s, e) => UpdateSelectionActions();
            guna2DataGridView2.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0)
                    guna2Button6_Click(s, e);
            };
            removeBtn.Click += (s, e) => WorkflowUi.Run(this, RemoveSelectedStaff);
            UpdateSelectionActions();
            Load += (s, e) => WorkflowUi.Run(this, RefreshUsers);
            guna2TextBox1.TextChanged += (s, e) => WorkflowUi.Run(this, RefreshUsers);
            addBtn.Click += (s, e) =>
            {
                using (var dialog = new Add())
                    if (dialog.ShowDialog(this) == DialogResult.OK) WorkflowUi.Run(this, RefreshUsers);
            };
        }

        private void RefreshUsers()
        {
            guna2DataGridView2.Rows.Clear();
            foreach (var user in UserRepository.GetAll().Where(u => u.Role == "Staff" &&
                (WorkflowUi.Contains(u.FullName, guna2TextBox1.Text) || WorkflowUi.Contains(u.Username, guna2TextBox1.Text))))
            {
                int index = guna2DataGridView2.Rows.Add();
                var row = guna2DataGridView2.Rows[index];
                row.Cells["Column5"].Value = user.FullName ?? user.Username;
                row.Cells["UsernameColumn"].Value = user.Username;
                row.Cells["Column6"].Value = user.Role;
                row.Cells["Column7"].Value = user.IsActive ? "Active" : "Inactive";
                row.Tag = user;
            }
            guna2DataGridView2.CurrentCell = null;
            guna2DataGridView2.ClearSelection();
            UpdateSelectionActions();
        }

        private User SelectedStaff => guna2DataGridView2.SelectedRows.Count == 1
            ? guna2DataGridView2.SelectedRows[0].Tag as User : null;

        private void UpdateSelectionActions()
        {
            editBtn.Enabled = removeBtn.Enabled = SelectedStaff != null;
        }

        private void RemoveSelectedStaff()
        {
            Navigation.RequireAdministrator();
            var user = SelectedStaff;
            if (user == null) return;
            if (MessageBox.Show(this, "Remove staff account @" + user.Username + "? This account will be unable to sign in.",
                "Remove Staff Account", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

            WorkflowRepository.RemoveStaff(user.UserID);
            WorkflowUi.Log("Remove Staff Account", user.Username);
            RefreshUsers();
        }

        private void guna2Button6_Click(object sender, EventArgs e)
        {
            WorkflowUi.Run(this, () =>
            {
                var user = SelectedStaff;
                if (user == null) return;
                using (var dialog = new Edit(user))
                    if (dialog.ShowDialog(this) == DialogResult.OK) RefreshUsers();
            });
        }
    }
}
