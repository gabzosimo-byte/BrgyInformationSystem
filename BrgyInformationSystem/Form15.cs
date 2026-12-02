using System;
using System.Linq;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;

namespace BrgyInformationSystem
{
    public partial class FrmTotalHouseholds : Form
    {
        public FrmTotalHouseholds()
        {
            InitializeComponent();
            WorkflowUi.AdminLinks(this, guna2Button3, guna2Button4, guna2Button2, guna2Button1, guna2Button23);
            guna2Button14.Click += (s, e) => Navigation.ReturnHome(this);
            WorkflowUi.SetGrid(guna2DataGridView2);
            Load += (s, e) => WorkflowUi.Run(this, RefreshRows);
            guna2TextBox1.Text = "";
            guna2TextBox1.PlaceholderText = "Search";
            guna2TextBox1.TextChanged += (s, e) => WorkflowUi.Run(this, RefreshRows);

        }

        private void RefreshRows()
        {
            string search = guna2TextBox1.Text.Trim();
            var items = HouseholdRepository.GetAll().Where(h => WorkflowUi.Contains(h.HouseholdNumber, search) || WorkflowUi.Contains(h.HeadName, search) || WorkflowUi.Contains(h.Address, search)).ToList();
            label3.Text = items.Count.ToString();
            guna2DataGridView2.Rows.Clear();
            foreach (var item in items)
                guna2DataGridView2.Rows.Add(item.HouseholdNumber, item.HeadName, item.Address, item.MemberCount);
        }

    }
}
