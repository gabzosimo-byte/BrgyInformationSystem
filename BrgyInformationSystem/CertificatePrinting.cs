using System;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using BrgyInformationSystem.DataAccess;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem
{
    internal static class CertificatePrinting
    {
        internal static void Open(Form owner, DocumentRequest request)
        {
            Navigation.RequireModule("Requests");
            if (request == null || request.Status != DocumentRequestRepository.Released ||
                string.IsNullOrWhiteSpace(request.CertificateNo) || !request.DateIssued.HasValue)
                throw new InvalidOperationException("An issued certificate is available after the request is released.");

            var snapshot = CertificateSnapshotRepository.Get(request.RequestID)
                ?? CertificateSnapshotRepository.CaptureLegacy(request.RequestID);

            using (var certificate = CreateTemplate(snapshot.DocumentName))
            {
                Set(certificate, snapshot.ResidentName, "txtBoxCertify", "txtBoxStudentName");
                Set(certificate, snapshot.CertificateNo, "txtBoxCertificateNum", "txtBoxNum");
                Set(certificate, snapshot.DateIssued.ToString("MMMM d, yyyy"), "textBoxDateIssue", "txtBoxDateIssue");
                Set(certificate, snapshot.BarangayName, "textBoxBarangay", "textBoxBarangay2", "txtBoxBarangay",
                    "txtBoxBarangay2", "txtBarangay", "TxtBoxBarangay", "textBox3");
                Set(certificate, snapshot.MunicipalityCity, "txtBoxMunicipality", "txtBoxMunicipality2", "textBox2");
                Set(certificate, snapshot.Province, "txtBoxProvince", "txtBoxProvince2", "textBoxProvince2", "textBox1");
                Set(certificate, snapshot.ResidentAddress, "txtBoxResidentOf");
                Set(certificate, snapshot.Purpose, "txtBoxPurpose");
                if (!string.IsNullOrWhiteSpace(snapshot.DocumentText) && certificate.Controls.Find("label7", true).FirstOrDefault() is Label text &&
                    !(certificate is CertificateScholarship) && !(certificate is CertificatePendingCaseForm))
                {
                    text.AutoSize = false;
                    text.Width = Math.Max(text.Width, 560);
                    text.Height = Math.Max(text.Height, 65);
                    text.Text = snapshot.DocumentText;
                }
                var logo = certificate.Controls.Find("guna2PictureBox3", true).FirstOrDefault() as PictureBox;
                using (var image = logo != null && snapshot.Logo != null ? LoadImage(snapshot.Logo) : null)
                {
                    if (image != null) logo.Image = image;
                    if (certificate is CertificateScholarship)
                    {
                        Set(certificate, snapshot.School, "txtBoxSchool");
                        Set(certificate, snapshot.GradeLevel, "txtBoxGradeYear");
                        Set(certificate, snapshot.ScholarshipProgram, "txtScholarship");
                    }
                    certificate.Text = snapshot.DocumentName;
                    certificate.Tag = snapshot.PaperFormat;
                    certificate.ShowDialog(owner);
                }
            }
        }

        private static Form CreateTemplate(string name)
        {
            switch (name)
            {
                case "Barangay Clearance": return new BarangayClearanceForm();
                case "Certificate of Residency": return new CertificateOfResidency();
                case "Certificate of Indigency": return new CertificateOfIndigency();
                case "Certificate of Scholarship": return new CertificateScholarship();
                case "Certificate of No Pending Case": return new CertificatePendingCaseForm();
                case "Certificate of Pending Case": return new CertificatePendingCaseForm();
                default: throw new InvalidOperationException("This document type has no certificate template.");
            }
        }

        private static void Set(Form template, string value, params string[] names)
        {
            foreach (string name in names)
                if (template.Controls.Find(name, true).FirstOrDefault() is TextBox box)
                {
                    box.Text = value ?? "";
                    box.ReadOnly = true;
                }
        }

        private static Image LoadImage(byte[] bytes)
        {
            using (var stream = new MemoryStream(bytes))
            using (var source = Image.FromStream(stream))
                return new Bitmap(source);
        }

        internal static void Print(Form certificate)
        {
            using (var snapshot = CapturePage(certificate))
            using (var document = CreatePrintDocument(snapshot, certificate.Text))
            using (var dialog = new PrintDialog { Document = document, UseEXDialog = true })
            {
                if (dialog.ShowDialog(certificate) != DialogResult.OK) return;
                if (certificate.Tag is string format)
                {
                    PaperKind kind = format == "A4" ? PaperKind.A4 : PaperKind.Letter;
                    var size = document.PrinterSettings.PaperSizes.Cast<PaperSize>().FirstOrDefault(paper => paper.Kind == kind);
                    if (size == null) throw new InvalidOperationException("The selected printer does not support " + format + " paper.");
                    document.DefaultPageSettings.PaperSize = size;
                }
                document.Print();
            }
        }

        private static Bitmap CapturePage(Form certificate)
        {
            var page = certificate.Controls.Find("guna2Panel1", true).First();
            var image = new Bitmap(page.Width, page.Height);
            try
            {
                page.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                return image;
            }
            catch
            {
                image.Dispose();
                throw;
            }
        }

        private static PrintDocument CreatePrintDocument(Bitmap snapshot, string title)
        {
            var document = new PrintDocument { DocumentName = title };
            document.PrintPage += (s, e) =>
            {
                float scale = Math.Min((float)e.MarginBounds.Width / snapshot.Width, (float)e.MarginBounds.Height / snapshot.Height);
                var bounds = new RectangleF(e.MarginBounds.X + (e.MarginBounds.Width - snapshot.Width * scale) / 2,
                    e.MarginBounds.Y, snapshot.Width * scale, snapshot.Height * scale);
                e.Graphics.DrawImage(snapshot, bounds);
                e.HasMorePages = false;
            };
            return document;
        }
    }
}
