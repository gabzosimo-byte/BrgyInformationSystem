using System;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;

namespace BrgyInformationSystem
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                DatabaseSetup.ApplyLocalSchema();
                if (!PrepareAdministrator()) return;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database setup failed. Check the BarangayDB connection in App.config.\n\n" + ex.Message,
                    "Database Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Application.Run(new FrmLogin());
        }

        private static bool PrepareAdministrator()
        {
            while (!WorkflowRepository.HasAdministrator())
            {
                var fields = WorkflowUi.EditFields(null, "Create the First Administrator",
                    ("Full name", "", 150, false), ("Username", "", 50, false),
                    ("Password (at least 8 characters)", "", 128, true), ("Confirm password", "", 128, true));
                if (fields == null) return false;
                try
                {
                    if (string.IsNullOrWhiteSpace(fields[0]) || fields[2] != fields[3])
                        throw new ArgumentException("Enter a name and matching passwords.");
                    WorkflowRepository.CreateFirstAdministrator(fields[1], fields[2], fields[0].Trim());
                }
                catch (Exception ex)
                {
                    WorkflowUi.Error(null, ex);
                }
            }
            return true;
        }
    }
}
