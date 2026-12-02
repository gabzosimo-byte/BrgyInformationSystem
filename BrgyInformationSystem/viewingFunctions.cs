using System;
using System.Drawing;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;
using BrgyInformationSystem.Models;
using Guna.UI2.WinForms;
using Requests = BrgyInformationSystem.DataAccess.DocumentRequestRepository;

namespace BrgyInformationSystem
{
    public partial class viewingFunctions : Form
    {
        private readonly int requestId;
        private DocumentRequest request;
        private readonly Guna2Button viewCertificateButton;

        public viewingFunctions() : this(0) { }

        internal viewingFunctions(int requestId)
        {
            this.requestId = requestId;
            InitializeComponent();
            foreach (var field in new[] { txtPurpose, txtBoxResidentID, txtBoxResidentName, txtBoxAddress, documentTxtBox })
                field.ReadOnly = true;
            SetActionAvailability(null);
            // Keep release reachable on the original layout's narrower content panel.
            btnMarkReleased.Left = panel6.ClientSize.Width - btnMarkReleased.Width - 12;
            btnMarkReleased.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            WorkflowUi.StaffLinks(this, guna2Button1, guna2Button2, guna2Button3, guna2Button6, guna2Button11, guna2Button23);
            Load += (s, e) => WorkflowUi.Run(this, RefreshRequest);
            btnApprove.Click += (s, e) => ChangeStatus(Requests.Approved, txtRejectionReason.Text);
            guna2Button7.Click += (s, e) => ChangeStatus(Requests.Rejected, txtRejectionReason.Text);
            btnProcess.Click += (s, e) => ChangeStatus(Requests.Processing, txtProcessingNotes.Text);
            btnMarkReleased.Click += (s, e) => ChangeStatus(Requests.Released, txtReleaseNotes.Text, txtReleasedTo.Text);
            int firstActionTop = guna2Button11.Bottom + 8;
            AddRequestLink("btnBackToRequests", "Back to Requests", Properties.Resources.arrow, firstActionTop,
                () => Navigation.SwitchTo(this, new FrmDocumentRequestManagement()));
            viewCertificateButton = AddRequestLink("btnViewCertificate", "View Certificate", Properties.Resources.google_docs,
                firstActionTop + 40, () => CertificatePrinting.Open(this, request));
            viewCertificateButton.Enabled = false;
            guna2Separator3.Top = viewCertificateButton.Bottom + 8;
            guna2Button23.Top = guna2Separator3.Bottom + 12;
            guna2Button23.TabIndex = viewCertificateButton.TabIndex + 1;
        }

        private Guna2Button AddRequestLink(string name, string text, Image icon, int top, Action action)
        {
            var button = new Guna2Button
            {
                Name = name,
                Text = "     " + text,
                Location = new Point(guna2Button23.Left, top),
                Size = new Size(guna2Button23.Width, 36),
                BorderRadius = guna2Button23.BorderRadius,
                FillColor = guna2Button23.FillColor,
                ForeColor = guna2Button23.ForeColor,
                Font = guna2Button23.Font,
                TextAlign = guna2Button23.TextAlign,
                Image = icon,
                ImageAlign = guna2Button23.ImageAlign,
                ImageSize = new Size(26, 26),
                Cursor = Cursors.Hand,
                TabIndex = name == "btnBackToRequests" ? guna2Button23.TabIndex : guna2Button23.TabIndex + 1
            };
            button.Click += (s, e) => WorkflowUi.Run(this, action);
            guna2Panel1.Controls.Add(button);
            return button;
        }

        private void RefreshRequest()
        {
            request = Requests.GetById(requestId) ?? throw new InvalidOperationException("Request not found.");
            var resident = ResidentRepository.GetById(request.ResidentID);
            txtBoxResidentID.Text = label14.Text = request.ResidentID.ToString();
            txtBoxResidentName.Text = label15.Text = guna2HtmlLabel24.Text = guna2HtmlLabel14.Text = lblResidentName.Text = request.ResidentName;
            txtBoxAddress.Text = resident?.Address;
            documentTxtBox.Text = lblDocument.Text = guna2HtmlLabel22.Text = guna2HtmlLabel12.Text = guna2HtmlLabel5.Text = request.DocumentName;
            txtPurpose.Text = request.Purpose;
            lblStatus.Text = guna2HtmlLabel18.Text = guna2HtmlLabel8.Text = guna2HtmlLabel1.Text = request.Status;
            lblDateRequested.Text = guna2HtmlLabel20.Text = guna2HtmlLabel10.Text = guna2HtmlLabel3.Text = request.DateRequested.ToString("g");
            guna2HtmlLabel26.Text = guna2HtmlLabel16.Text = lblRequestID.Text = requestId.ToString();
            SetActionAvailability(request.Status);
            viewCertificateButton.Enabled = request.Status == Requests.Released &&
                !string.IsNullOrWhiteSpace(request.CertificateNo) && request.DateIssued.HasValue;
            txtRejectionReason.Text = request.RejectionReason ?? request.Remarks;
            txtProcessingNotes.Text = request.ProcessingNotes;
            txtCompletionNotes.Text = request.CompletionNotes;
            txtReleaseNotes.Text = request.ReleaseNotes;
            txtReleasedTo.Text = request.ReleasedTo ?? (btnMarkReleased.Enabled ? request.ResidentName : "");
        }

        private void SetActionAvailability(string status)
        {
            btnApprove.Enabled = Requests.CanChangeStatus(status, Requests.Approved);
            guna2Button7.Enabled = Requests.CanChangeStatus(status, Requests.Rejected);
            btnProcess.Enabled = Requests.CanChangeStatus(status, Requests.Processing);
            btnMarkReady.Enabled = Requests.CanChangeStatus(status, Requests.Ready);
            btnMarkReleased.Enabled = Requests.CanChangeStatus(status, Requests.Released);
            txtRejectionReason.ReadOnly = !btnApprove.Enabled && !guna2Button7.Enabled;
            txtProcessingNotes.ReadOnly = !btnProcess.Enabled;
            txtCompletionNotes.ReadOnly = !btnMarkReady.Enabled;
            txtReleasedTo.ReadOnly = txtReleaseNotes.ReadOnly = !btnMarkReleased.Enabled;
        }

        private void ChangeStatus(string status, string notes, string recipient = null)
        {
            WorkflowUi.Run(this, () =>
            {
                Navigation.RequireModule("Requests");
                if (notes?.Trim().Length > 500 || recipient?.Trim().Length > 150)
                    throw new ArgumentException("Use at most 500 characters for notes and 150 for the recipient.");
                Requests.UpdateStatus(requestId, status, notes, Session.CurrentUser.UserID, recipient);
                WorkflowUi.Log("Request " + status, "Request #" + requestId);
                RefreshRequest();
            });
        }

        private void guna2Button8_Click(object sender, EventArgs e)
        {
            ChangeStatus(Requests.Ready, txtCompletionNotes.Text);
        }
    }
}
