using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;

namespace BrgyInformationSystem
{
    internal static class WorkflowUi
    {
        internal static void Run(IWin32Window owner, Action action)
        {
            try { action(); }
            catch (Exception ex) { Error(owner, ex); }
        }

        internal static void Error(IWin32Window owner, Exception ex)
        {
            MessageBox.Show(owner, ex.Message, "Barangay Information Management System",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        internal static Bitmap LoadResidentPhoto(int residentId, int? ownerUserId)
        {
            var photo = WorkflowRepository.GetPhoto(residentId, ownerUserId);
            if (photo == null) return null;

            using (var stream = new System.IO.MemoryStream(photo))
            using (var image = Image.FromStream(stream, true, true))
                return new Bitmap(image);
        }

        internal static void Log(string action, string details = null)
        {
            try { ActivityLogRepository.Log(Session.CurrentUser?.UserID, action, details); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Could not record {0}: {1}", action, ex.Message); }
        }

        internal static void AddActions(Form form, params (string Title, Action Execute)[] actions)
        {
            var strip = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom, Height = 42, BackColor = Color.WhiteSmoke,
                Padding = new Padding(8, 3, 0, 0), WrapContents = false, AutoScroll = true
            };
            foreach (var action in actions)
            {
                var button = new Button { Text = action.Title, AutoSize = true, Height = 29 };
                button.Click += (s, e) => Run(form, action.Execute);
                strip.Controls.Add(button);
            }
            form.Controls.Add(strip);
            strip.BringToFront();
        }

        internal static void ShowList(IWin32Window owner, string title, object rows)
        {
            using (var dialog = new Form { Text = title, Size = new Size(850, 480), StartPosition = FormStartPosition.CenterParent })
            {
                var grid = new DataGridView { Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
                SetGrid(grid);
                grid.DataSource = rows;
                dialog.Controls.Add(grid);
                dialog.ShowDialog(owner);
            }
        }

        internal static void ExportGrid(Form owner, DataGridView grid, string filename)
        {
            using (var dialog = new SaveFileDialog { Filter = "CSV files (*.csv)|*.csv", FileName = filename + ".csv" })
            {
                if (dialog.ShowDialog(owner) != DialogResult.OK) return;
                var columns = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).OrderBy(c => c.DisplayIndex).ToArray();
                using (var writer = new System.IO.StreamWriter(dialog.FileName, false, new System.Text.UTF8Encoding(true)))
                {
                    writer.WriteLine(string.Join(",", columns.Select(column => EscapeCsv(column.HeaderText))));
                    foreach (DataGridViewRow row in grid.Rows)
                        if (row.Visible && !row.IsNewRow)
                            writer.WriteLine(string.Join(",", columns.Select(column => EscapeCsv(row.Cells[column.Index].Value))));
                }
            }
        }

        private static string EscapeCsv(object value)
        {
            string text = Convert.ToString(value) ?? "";
            string trimmed = text.TrimStart();
            if (trimmed.Length > 0 && "=+-@".Contains(trimmed[0])) text = "'" + text;
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }

        internal static void SetGrid(DataGridView grid)
        {
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        }

        internal static bool Contains(string value, string search)
        {
            return string.IsNullOrWhiteSpace(search) ||
                (value ?? "").IndexOf(search.Trim(), StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        internal static void AdminLinks(Form page, Control dashboard, Control users, Control logs, Control settings, Control logout)
        {
            dashboard.Click += (s, e) => Navigation.ReturnHome(page);
            users.Click += (s, e) => Navigation.SwitchTo(page, new FrmUserManagement());
            logs.Click += (s, e) => Navigation.SwitchTo(page, new FrmActivityLog());
            settings.Click += (s, e) => Navigation.SwitchTo(page, new Form11());
            logout.Click += (s, e) => Navigation.Logout(page);
        }

        internal static void StaffLinks(Form page, Control dashboard, Control residents, Control households, Control requests, Control reports, Control logout)
        {
            dashboard.Click += (s, e) => Navigation.ReturnHome(page);
            residents.Click += (s, e) => Navigation.SwitchTo(page, new FrmManageResidents());
            households.Click += (s, e) => Navigation.SwitchTo(page, new FrmManageHouseholds());
            requests.Click += (s, e) => Navigation.SwitchTo(page, new FrmDocumentRequestManagement());
            reports.Click += (s, e) => Navigation.SwitchTo(page, new FrmReport());
            logout.Click += (s, e) => Navigation.Logout(page);
        }

        internal static string[] EditFields(IWin32Window owner, string title, params (string Label, string Value, int MaxLength, bool Secret)[] fields)
        {
            using (var dialog = new Form { Text = title, StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog, MinimizeBox = false, MaximizeBox = false,
                ClientSize = new Size(460, fields.Length * 58 + 64) })
            {
                var inputs = new TextBox[fields.Length];
                for (int i = 0; i < fields.Length; i++)
                {
                    var field = fields[i];
                    var label = new Label { Text = field.Label, Left = 16, Top = 12 + i * 58, AutoSize = true };
                    inputs[i] = new TextBox { Left = 16, Top = label.Top + 21, Width = 428,
                        Text = field.Value ?? "", MaxLength = field.MaxLength, UseSystemPasswordChar = field.Secret };
                    dialog.Controls.Add(label);
                    dialog.Controls.Add(inputs[i]);
                }
                var ok = new Button { Text = "Save", DialogResult = DialogResult.OK, Left = 282, Top = fields.Length * 58 + 14 };
                var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Left = 369, Top = ok.Top };
                dialog.Controls.Add(ok);
                dialog.Controls.Add(cancel);
                dialog.AcceptButton = ok;
                dialog.CancelButton = cancel;
                return dialog.ShowDialog(owner) == DialogResult.OK ? inputs.Select(input => input.Text).ToArray() : null;
            }
        }
    }
}
