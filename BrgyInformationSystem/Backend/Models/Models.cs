using System;

namespace BrgyInformationSystem.Models
{
    public class User
    {
        public int UserID { get; set; }
        public string Username { get; set; }
        public string Role { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string ContactNumber { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
    }

    public class Household
    {
        public int HouseholdID { get; set; }
        public string HouseholdNumber { get; set; }
        public string Address { get; set; }
        public DateTime DateCreated { get; set; }
        public int? HeadResidentID { get; set; }
        public string HeadName { get; set; }
        public int MemberCount { get; set; }
    }

    public class Resident
    {
        public int ResidentID { get; set; }

        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string LastName { get; set; }
        public string Suffix { get; set; }

        public string Sex { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string CivilStatus { get; set; }
        public string Nationality { get; set; }
        public string Occupation { get; set; }

        public string ContactNumber { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }

        public bool IsPWD { get; set; }
        public bool? IsVoter { get; set; }

        public int? HouseholdID { get; set; }
        public int? UserID { get; set; }

        public DateTime RegistrationDate { get; set; }
        public bool IsArchived { get; set; }
        public DateTime? DateArchived { get; set; }

        public string FullName
        {
            get
            {
                string name = FirstName ?? "";

                if (!string.IsNullOrWhiteSpace(MiddleName))
                    name += " " + MiddleName;

                if (!string.IsNullOrWhiteSpace(LastName))
                    name += " " + LastName;

                if (!string.IsNullOrWhiteSpace(Suffix))
                    name += " " + Suffix;

                return name.Trim();
            }
        }
    }

    public class DocumentType
    {
        public int DocumentTypeID { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
    }

    public class DocumentRequest
    {
        public int RequestID { get; set; }

        public int ResidentID { get; set; }
        public string ResidentName { get; set; }

        public int DocumentTypeID { get; set; }
        public string DocumentName { get; set; }

        public string Purpose { get; set; }
        public string Status { get; set; }

        public DateTime DateRequested { get; set; }

        public string Remarks { get; set; }
        public string RejectionReason { get; set; }
        public string ProcessingNotes { get; set; }
        public string CompletionNotes { get; set; }

        public DateTime? DateReady { get; set; }

        public string ReleasedTo { get; set; }
        public string ReleaseNotes { get; set; }

        public DateTime? DateReleased { get; set; }
        public bool IsCleared { get; set; }
        public string CertificateNo { get; set; }
        public DateTime? DateIssued { get; set; }

        public int? ProcessedByUserID { get; set; }
        public int? ApprovedByUserID { get; set; }
        public string School { get; set; }
        public string GradeLevel { get; set; }
        public string ScholarshipProgram { get; set; }
    }

    internal sealed class CertificateSnapshot
    {
        internal string DocumentName { get; set; }
        internal string CertificateNo { get; set; }
        internal DateTime DateIssued { get; set; }
        internal string ResidentName { get; set; }
        internal string ResidentAddress { get; set; }
        internal string Purpose { get; set; }
        internal string School { get; set; }
        internal string GradeLevel { get; set; }
        internal string ScholarshipProgram { get; set; }
        internal string BarangayName { get; set; }
        internal string MunicipalityCity { get; set; }
        internal string Province { get; set; }
        internal string DocumentText { get; set; }
        internal string PaperFormat { get; set; }
        internal byte[] Logo { get; set; }
    }

    public class ActivityLogEntry
    {
        public int LogID { get; set; }
        public string Username { get; set; }
        public string Action { get; set; }
        public string Details { get; set; }
        public DateTime LogTime { get; set; }
    }

    public class DashboardCounts
    {
        public int TotalResidents { get; set; }
        public int ActiveResidents { get; set; }
        public int ArchivedResidents { get; set; }
        public int TotalHouseholds { get; set; }

        public int PendingRequests { get; set; }
        public int ProcessingRequests { get; set; }
        public int ReadyDocuments { get; set; }
        public int ReleasedDocuments { get; set; }
    }

    public class LoginActivity
    {
        public string Username { get; set; }
        public string Role { get; set; }
        public DateTime LastLogin { get; set; }
    }

    public class ResidentReportRow
    {
        public int ResidentID { get; set; }
        public string FullName { get; set; }
        public int? Age { get; set; }
        public string Sex { get; set; }
        public string CivilStatus { get; set; }
        public string Occupation { get; set; }
        public string Barangay { get; set; }
        public string Address { get; set; }
        public bool IsArchived { get; set; }
    }

    public class HouseholdReportRow
    {
        public int HouseholdID { get; set; }
        public string HouseholdNumber { get; set; }
        public string Address { get; set; }
        public int MemberCount { get; set; }
    }

    public class BarangaySettings
    {
        public int SettingID { get; set; }
        public string BarangayName { get; set; }
        public string MunicipalityCity { get; set; }
        public string Province { get; set; }
        public string ContactNumber { get; set; }
        public string Email { get; set; }
        public string DocumentNumberPrefix { get; set; }
        public string LogoPath { get; set; }
        public string OfficeAddress { get; set; }
        public string DocumentText { get; set; }
        public string PaperFormat { get; set; }
    }
}
