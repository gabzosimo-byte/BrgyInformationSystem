using System.Windows.Forms;

namespace BrgyInformationSystem
{
    public partial class FrmManageHouseholds : Form
    {
        public FrmManageHouseholds()
        {
            InitializeComponent();
            WorkflowUi.StaffLinks(this, guna2Button2, guna2Button4, guna2Button3, guna2Button6, guna2Button1, guna2Button23);
            WorkflowUi.SetGrid(dgvHousehold);
            Load += (s, e) => WorkflowUi.Run(this, RefreshHouseholds);
            searchButton.Click += (s, e) => WorkflowUi.Run(this, RefreshHouseholds);
            txtBoxSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) WorkflowUi.Run(this, RefreshHouseholds); };
            viewButton.Click += (s, e) => OpenHouseholds();
            dgvHousehold.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) OpenHouseholds(); };
        }

        private void RefreshHouseholds()
        {
            viewHouseholdFunction.PopulateGrid(dgvHousehold, txtBoxSearch.Text);
        }

        private void OpenHouseholds()
        {
            var household = dgvHousehold.CurrentRow?.Tag as Models.Household;
            Navigation.SwitchTo(this, new viewHouseholdFunction(household?.HouseholdID));
        }
    }
}
