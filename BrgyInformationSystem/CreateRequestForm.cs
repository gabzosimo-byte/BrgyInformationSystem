using System;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;

namespace BrgyInformationSystem
{
    public partial class CreateRequestForm : Form
    {
        private Models.Resident resident;

        public CreateRequestForm()
        {
            InitializeComponent();
            Load += (s, e) => WorkflowUi.Run(this, LoadRequest);
            btnSubmit.Click += (s, e) => WorkflowUi.Run(this, SubmitRequest);
            btnCancel.Click += (s, e) => Close();
        }

        private void LoadRequest()
        {
            var user = Session.CurrentUser;
            resident = user != null && user.Role == "Resident" ? ResidentRepository.GetByUserId(user.UserID) : null;
            btnSubmit.Enabled = resident != null;
            if (resident == null) throw new InvalidOperationException("An active resident record is required.");
            txtBoxResidentID.Text = resident.ResidentID.ToString();
            txtBoxResidentName.Text = resident.FullName;
            txtBoxAddress.Text = resident.Address;
            cmbDocumentType.DisplayMember = "Name";
            cmbDocumentType.ValueMember = "DocumentTypeID";
            cmbDocumentType.DataSource = DocumentTypeRepository.GetAll();
            cmbDocumentType.SelectedIndex = -1;
        }

        private void SubmitRequest()
        {
            if (resident == null || !(cmbDocumentType.SelectedValue is int type))
                throw new InvalidOperationException("Select a document type.");
            int id = DocumentRequestRepository.Create(resident.ResidentID, type, txtPurpose.Text, Session.CurrentUser.UserID);
            WorkflowUi.Log("Submit Request", "Request #" + id);
            MessageBox.Show(this, "Request #" + id + " was submitted.", "Request Submitted");
            DialogResult = DialogResult.OK;
        }
    }
}
