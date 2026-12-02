using System;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;

namespace BrgyInformationSystem
{
    public partial class FrmActivityLog : Form
    {
        public FrmActivityLog()
        {
            InitializeComponent();
            WorkflowUi.AdminLinks(this, guna2Button3, guna2Button4, guna2Button2, guna2Button1, guna2Button23);
            guna2Button2.Enabled = false;
            WorkflowUi.SetGrid(guna2DataGridView2);
            guna2TextBox1.Text = "";
            guna2TextBox1.PlaceholderText = "Search by username or activity";
            guna2DateTimePicker1.ShowCheckBox = true;
            guna2DateTimePicker1.Checked = false;
            ClientSizeChanged += (s, e) => FitLog();
            FitLog();
            Load += (s, e) => WorkflowUi.Run(this, RefreshLog);
            guna2TextBox1.TextChanged += (s, e) => WorkflowUi.Run(this, RefreshLog);
            guna2DateTimePicker1.ValueChanged += (s, e) => WorkflowUi.Run(this, RefreshLog);
        }

        private void FitLog()
        {
            int right = ClientSize.Width - 24;
            guna2DateTimePicker1.Left = Math.Max(guna2TextBox1.Left + 112, right - guna2DateTimePicker1.Width);
            guna2TextBox1.Width = guna2DateTimePicker1.Left - guna2TextBox1.Left - 12;
            guna2DataGridView2.Width = Math.Max(100, right - guna2DataGridView2.Left);
            guna2DataGridView2.Height = Math.Max(70, ClientSize.Height - guna2DataGridView2.Top - 24);
        }

        private void RefreshLog()
        {
            Navigation.RequireAdministrator();
            var date = guna2DateTimePicker1.Checked ? guna2DateTimePicker1.Value.Date : (DateTime?)null;
            var entries = ActivityLogRepository.GetFiltered(guna2TextBox1.Text, from: date, to: date, count: 1000);
            guna2DataGridView2.Rows.Clear();
            foreach (var entry in entries)
                guna2DataGridView2.Rows.Add(entry.LogTime.ToString("g"), entry.Username, entry.Action, entry.Details);
        }
    }
}
