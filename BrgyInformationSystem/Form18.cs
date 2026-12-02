using System;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;

namespace BrgyInformationSystem
{
    public partial class FrmReadyDocuments : Form
    {
        public FrmReadyDocuments()
        {
            InitializeComponent();
            WorkflowUi.AdminLinks(this, guna2Button3, guna2Button4, guna2Button2, guna2Button1, guna2Button23);
            guna2Button14.Click += (s, e) => Navigation.ReturnHome(this);
            WorkflowUi.SetGrid(guna2DataGridView2);
            Load += (s, e) => WorkflowUi.Run(this, RefreshRows);
            guna2TextBox1.Text = "";
            guna2TextBox1.PlaceholderText = "Search";
            guna2TextBox1.TextChanged += (s, e) => WorkflowUi.Run(this, RefreshRows);
            guna2DataGridView2.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && guna2DataGridView2.Rows[e.RowIndex].Tag is int id)
                    Navigation.SwitchTo(this, new viewingFunctions(id));
            };
        }

        private void RefreshRows()
        {
            string search = guna2TextBox1.Text.Trim();
            var items = DocumentRequestRepository.GetAll("Ready", search);
            label3.Text = items.Count.ToString();
            guna2DataGridView2.Rows.Clear();
            foreach (var item in items)
            {
                int index = guna2DataGridView2.Rows.Add(item.RequestID, item.ResidentName, item.DocumentName, item.DateReady?.ToString("g"));
                guna2DataGridView2.Rows[index].Tag = item.RequestID;
            }
        }

        private void FrmReadyDocuments_Load(object sender, EventArgs e) { }

    }
}
