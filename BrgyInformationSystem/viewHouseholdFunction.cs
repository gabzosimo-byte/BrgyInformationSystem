using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem
{
    public partial class viewHouseholdFunction : Form
    {
        private List<Resident> residents = new List<Resident>();
        private bool loading;

        public viewHouseholdFunction() : this(null) { }

        internal viewHouseholdFunction(int? householdId)
        {
            InitializeComponent();
            ConfigureLayout();
            WorkflowUi.StaffLinks(this, guna2Button2, guna2Button4, guna2Button3, guna2Button6, guna2Button1, guna2Button23);
            WorkflowUi.SetGrid(dgvHousehold);
            txtNewHouseholdNumber.MaxLength = 20;
            guna2TextBox1.MaxLength = guna2TextBox2.MaxLength = 255;
            guna2DateTimePicker1.MaxDate = DateTime.Today;
            guna2DateTimePicker1.Value = DateTime.Today;
            guna2DateTimePicker2.Enabled = false;
            label31.Text = "(Optional member of the new household)";
            label20.Text = "(Optional unassigned resident)";
            label34.Text = "(Optional member to unassign)";
            foreach (var selector in new ComboBox[] { guna2ComboBox1, guna2ComboBox7 })
                selector.DisplayMember = nameof(Household.HouseholdNumber);

            Load += (s, e) => WorkflowUi.Run(this, () => LoadHouseholds(householdId));
            dgvHousehold.SelectionChanged += (s, e) =>
            {
                if (!loading && dgvHousehold.CurrentRow?.Tag is Household household)
                    SelectHousehold(household);
            };
            dgvHousehold.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0) WorkflowUi.Run(this, () => ViewMembers((Household)dgvHousehold.Rows[e.RowIndex].Tag));
            };
            guna2ComboBox1.SelectedIndexChanged += (s, e) => SelectHousehold(guna2ComboBox1.SelectedItem as Household);
            guna2ComboBox7.SelectedIndexChanged += (s, e) => SelectHousehold(guna2ComboBox7.SelectedItem as Household);
            guna2ComboBox5.SelectedIndexChanged += (s, e) => LoadHeadChoices();
            guna2ComboBox8.SelectedIndexChanged += (s, e) => LoadHeadChoices();
            guna2Button9.Click += (s, e) => WorkflowUi.Run(this, AddHousehold);
            guna2Button10.Click += (s, e) => WorkflowUi.Run(this, EditHousehold);
            guna2Button11.Click += (s, e) => WorkflowUi.Run(this, RemoveHousehold);
        }

        private void ConfigureLayout()
        {
            var viewport = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            var rightColumn = new Control[] { guna2Panel5, guna2Panel7 };
            var leftColumn = new Control[] { guna2Panel4, guna2Panel6 };
            foreach (var control in new Control[] { txtNewHouseholdNumber, guna2ComboBox3, guna2TextBox1, guna2ComboBox4,
                guna2ComboBox7, guna2ComboBox6, guna2TextBox2, guna2ComboBox5, guna2ComboBox8, guna2DateTimePicker2,
                guna2Panel12, guna2ComboBox1, guna2Panel13 })
                control.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            label17.Anchor = guna2DateTimePicker1.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            SuspendLayout();
            guna2Panel3.Dock = DockStyle.None;
            guna2Panel3.Location = Point.Empty;
            viewport.Controls.Add(guna2Panel3);
            Controls.Add(viewport);
            viewport.BringToFront();
            void FitColumns()
            {
                const int left = 13;
                const int gap = 6;
                int width = Math.Max(820, viewport.ClientSize.Width);
                int leftWidth = (width - left * 2 - gap) * 46 / 100;
                foreach (var card in leftColumn)
                    card.Width = leftWidth;
                foreach (var card in rightColumn)
                {
                    card.Left = left + leftWidth + gap;
                    card.Width = width - card.Left - left;
                }
                guna2Panel3.Size = new Size(width, rightColumn[1].Bottom + 6);
            }
            viewport.SizeChanged += (s, e) => FitColumns();
            ResumeLayout(true);
            FitColumns();
        }

        internal static void PopulateGrid(DataGridView grid, string search)
        {
            FillGrid(grid, HouseholdRepository.GetAll().Where(h =>
                WorkflowUi.Contains(h.HouseholdNumber, search) || WorkflowUi.Contains(h.HeadName, search) ||
                WorkflowUi.Contains(h.Address, search) || h.HouseholdID.ToString() == search?.Trim()));
        }

        private static void FillGrid(DataGridView grid, IEnumerable<Household> households)
        {
            grid.Rows.Clear();
            foreach (var household in households)
            {
                int index = grid.Rows.Add(household.HouseholdNumber, household.HeadName, household.Address, household.MemberCount);
                grid.Rows[index].Tag = household;
            }
        }

        private void LoadHouseholds(int? householdId)
        {
            var households = HouseholdRepository.GetAll();
            residents = ResidentRepository.GetAll().Concat(ResidentRepository.GetAll(true)).ToList();
            loading = true;
            try
            {
                FillGrid(dgvHousehold, households);
                foreach (var selector in new ComboBox[] { guna2ComboBox1, guna2ComboBox7 })
                {
                    selector.Items.Clear();
                    selector.Items.AddRange(households.ToArray());
                }
                var available = residents.Where(r => !r.IsArchived && r.HouseholdID == null).ToArray();
                SetResidentChoices(guna2ComboBox3, available, "(No household head)");
                SetResidentChoices(guna2ComboBox4, available, "(No additional member)");
            }
            finally { loading = false; }
            SelectHousehold(households.FirstOrDefault(h => h.HouseholdID == householdId) ?? households.FirstOrDefault());
        }

        private void SelectHousehold(Household household)
        {
            if (loading) return;
            loading = true;
            try
            {
                guna2ComboBox1.SelectedItem = guna2ComboBox7.SelectedItem = household;
                var row = dgvHousehold.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => r.Tag == household);
                if (row != null) dgvHousehold.CurrentCell = row.Cells[0];
                label26.Text = household?.HouseholdNumber ?? "";
                label25.Text = household?.HeadName ?? "";
                label19.Text = household?.MemberCount.ToString() ?? "";
                label21.Text = household?.DateCreated.ToString("d") ?? "";
                guna2TextBox2.Text = household?.Address ?? "";
                if (household != null) guna2DateTimePicker2.Value = household.DateCreated;
                guna2Button10.Enabled = guna2Button11.Enabled = household != null;

                SetResidentChoices(guna2ComboBox5, residents.Where(r => !r.IsArchived && r.HouseholdID == null), "(No assignment)");
                SetResidentChoices(guna2ComboBox8, residents.Where(r => household != null && r.HouseholdID == household.HouseholdID), "(No removal)");
                SetHeadChoices(household, household?.HeadResidentID);
            }
            finally { loading = false; }
        }

        private void LoadHeadChoices()
        {
            if (!loading) SetHeadChoices(guna2ComboBox7.SelectedItem as Household, SelectedResidentId(guna2ComboBox6));
        }

        private void SetHeadChoices(Household household, int? headId)
        {
            int? assignId = SelectedResidentId(guna2ComboBox5);
            int? removeId = SelectedResidentId(guna2ComboBox8);
            var candidates = residents.Where(r => household != null && !r.IsArchived && r.ResidentID != removeId &&
                (r.HouseholdID == household.HouseholdID || r.ResidentID == assignId));
            SetResidentChoices(guna2ComboBox6, candidates, "(No household head)", headId);
        }

        private static void SetResidentChoices(ComboBox selector, IEnumerable<Resident> choices, string emptyText, int? selectedId = null)
        {
            selector.Items.Clear();
            selector.Items.Add(new ResidentOption(null, emptyText));
            selector.Items.AddRange(choices.Select(r => new ResidentOption(r.ResidentID, r.FullName + " (#" + r.ResidentID + ")")).ToArray());
            selector.SelectedItem = selector.Items.Cast<ResidentOption>().FirstOrDefault(r => r.Id == selectedId) ?? selector.Items[0];
        }

        private static int? SelectedResidentId(ComboBox selector) => (selector.SelectedItem as ResidentOption)?.Id;

        private void AddHousehold()
        {
            Navigation.RequireModule("Households");
            DateTime date = guna2DateTimePicker1.Value.Date;
            int id = HouseholdRepository.Add(txtNewHouseholdNumber.Text, guna2TextBox1.Text,
                date == DateTime.Today ? (DateTime?)null : date, SelectedResidentId(guna2ComboBox3), SelectedResidentId(guna2ComboBox4));
            WorkflowUi.Log("Add Household", "Household #" + id);
            txtNewHouseholdNumber.Clear();
            guna2TextBox1.Clear();
            guna2DateTimePicker1.Value = DateTime.Today;
            LoadHouseholds(id);
        }

        private void EditHousehold()
        {
            Navigation.RequireModule("Households");
            var selected = guna2ComboBox7.SelectedItem as Household ?? throw new InvalidOperationException("Select a household to edit.");
            HouseholdRepository.Update(new Household
            {
                HouseholdID = selected.HouseholdID, HouseholdNumber = selected.HouseholdNumber,
                Address = guna2TextBox2.Text, HeadResidentID = SelectedResidentId(guna2ComboBox6)
            }, SelectedResidentId(guna2ComboBox5), SelectedResidentId(guna2ComboBox8));
            WorkflowUi.Log("Edit Household", "Household #" + selected.HouseholdID);
            LoadHouseholds(selected.HouseholdID);
        }

        private void ViewMembers(Household household)
        {
            var members = residents.Where(r => r.HouseholdID == household.HouseholdID)
                .Select(r => new { r.ResidentID, r.FullName, Status = r.IsArchived ? "Archived" : "Active" }).ToList();
            WorkflowUi.ShowList(this, "Members of " + household.HouseholdNumber, members);
        }

        private void RemoveHousehold()
        {
            Navigation.RequireModule("Households");
            var household = guna2ComboBox1.SelectedItem as Household ?? throw new InvalidOperationException("Select a household to remove.");
            if (household.MemberCount > 0)
                throw new InvalidOperationException("Remove the assigned residents in Household Management before removing the household.");
            if (MessageBox.Show(this, "Remove household " + household.HouseholdNumber + "?", "Remove Household",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            HouseholdRepository.RemoveEmpty(household.HouseholdID);
            WorkflowUi.Log("Remove Household", "Household #" + household.HouseholdID);
            LoadHouseholds(null);
        }

        private sealed class ResidentOption
        {
            internal ResidentOption(int? id, string text) { Id = id; Text = text; }
            internal int? Id { get; }
            private string Text { get; }
            public override string ToString() => Text;
        }
    }
}
