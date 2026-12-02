using System;
using System.Linq;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;

namespace BrgyInformationSystem
{
    public partial class DocumentReports : Form
    {
        public DocumentReports()
        {
            InitializeComponent();
            WorkflowUi.StaffLinks(this, guna2Button1, guna2Button7, guna2Button3, guna2Button6, guna2Button11, guna2Button23);
            guna2Button14.Click += (s, e) => Navigation.SwitchTo(this, new FrmReport());
            WorkflowUi.SetGrid(guna2DataGridView2);
            guna2TextBox1.Text = "";
            guna2TextBox1.PlaceholderText = "Search this report";
            Load += (s, e) => WorkflowUi.Run(this, RefreshRows);
            guna2TextBox1.TextChanged += (s, e) => WorkflowUi.Run(this, RefreshRows);
        }

        private void RefreshRows()
        {
            string search = guna2TextBox1.Text.Trim();
            var items = ReportRepository.GetDocumentsReport().Where(r =>
                (WorkflowUi.Contains(r.ResidentName, search) || WorkflowUi.Contains(r.DocumentName, search) ||
                 WorkflowUi.Contains(r.Status, search) || r.RequestID.ToString() == search)).ToList();
            label4.Text = items.Count.ToString();
            guna2DataGridView2.Rows.Clear();
            foreach (var item in items)
                guna2DataGridView2.Rows.Add(item.ResidentName, item.DocumentName, item.DateRequested.ToString("g"), item.Status);
        }

    }
}
