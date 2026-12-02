using System;
using System.Linq;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;

namespace BrgyInformationSystem
{
    internal static class Navigation
    {
        private static Form _home;
        private static Form _active;
        private static bool _isLoggingOut;

        public static void SetHome(Form home)
        {
            _home = home;
            _active = null;
            _isLoggingOut = false;
        }

        public static void OpenFromHome(Form page)
        {
            if (!CanOpen(page, _home)) return;
            if (_home != null && !_home.IsDisposed)
                _home.Hide();

            Attach(page);
            page.Show();
        }

        public static void SwitchTo(Form current, Form page)
        {
            if (!CanOpen(page, current)) return;
            Attach(page);
            page.Show();
            current.Close();
        }

        public static void ReturnHome(Form current)
        {
            _active = null;
            current.Close();

            if (!_isLoggingOut &&
                _home != null &&
                !_home.IsDisposed)
            {
                _home.Show();
            }
        }

        public static void Logout(Form current)
        {
            if (_isLoggingOut) return;
            if (Session.CurrentUser != null)
            {
                using (var confirmation = new Logout())
                    if (confirmation.ShowDialog(current) != DialogResult.Yes) return;
            }

            _isLoggingOut = true;

            try
            {
                if (Session.CurrentUser != null)
                {
                    try
                    {
                        ActivityLogRepository.Log(
                            Session.CurrentUser.UserID,
                            "Logout",
                            "User logged out."
                        );
                    }
                    catch (Exception)
                    {
                        // Logging failure must not prevent logout.
                    }
                }

                Session.CurrentUser = null;
                _active = null;

                FrmLogin login = Application.OpenForms.OfType<FrmLogin>().FirstOrDefault();
                if (login == null) login = new FrmLogin();
                login.Show();
                login.Activate();

                var pages = Application.OpenForms.Cast<Form>().Where(f => f != login && !(f is FrmLogin)).ToList();
                _home = null;
                foreach (Form page in pages)
                    if (!page.IsDisposed) page.Close();
            }
            finally
            {
                _isLoggingOut = false;
            }
        }

        internal static void RequireAdministrator()
        {
            if (Session.CurrentUser?.Role != "Administrator")
                throw new UnauthorizedAccessException("An administrator account is required.");
        }

        internal static void RequireModule(string module)
        {
            string role = Session.CurrentUser?.Role;
            if (role == "Administrator") return;
            if (role != "Staff" || !WorkflowRepository.GetStaffPermissions().TryGetValue(module, out bool allowed) || !allowed)
                throw new UnauthorizedAccessException("Your account does not have access to " + module.ToLowerInvariant() + ".");
        }

        private static bool CanOpen(Form page, Form owner)
        {
            try
            {
                if (page is Form11 || page is FrmActivityLog || page is FrmUserManagement ||
                    page is ManageStaffAccounts || page is SystemAccess)
                    RequireAdministrator();
                else if (page is FrmManageResidents || page is FrmTotalResidents || page is FrmActiveResidents || page is FrmArchivedResidents)
                    RequireModule("Residents");
                else if (page is FrmManageHouseholds || page is viewHouseholdFunction || page is FrmTotalHouseholds)
                    RequireModule("Households");
                else if (page is FrmDocumentRequestManagement || page is viewingFunctions ||
                    page is FrmProcessingRequest || page is FrmReadyDocuments || page is FrmReleasedDocuments)
                    RequireModule("Requests");
                else if (page is FrmReport || page is ResidentsReport || page is HouseholdReports || page is DocumentReports)
                    RequireModule("Reports");
                return true;
            }
            catch (Exception ex)
            {
                page.Dispose();
                WorkflowUi.Error(owner, ex);
                return false;
            }
        }

        private static void Attach(Form page)
        {
            _active = page;

            page.FormClosed += (s, e) =>
            {
                if (_active == page)
                {
                    _active = null;

                    if (!_isLoggingOut &&
                        _home != null &&
                        !_home.IsDisposed)
                    {
                        _home.Show();
                    }
                }
            };
        }
    }
}