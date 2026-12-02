using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem.DataAccess
{
    public static class DashboardRepository
    {
        public static int CountResidents()
        {
            const string sql = @"
                SELECT COUNT(*)
                FROM dbo.Residents
                WHERE IsArchived = 0";

            return ExecuteCount(sql);
        }

        public static int CountAllResidents()
        {
            const string sql = @"
                SELECT COUNT(*)
                FROM dbo.Residents";

            return ExecuteCount(sql);
        }

        public static int CountArchivedResidents()
        {
            const string sql = @"
                SELECT COUNT(*)
                FROM dbo.Residents
                WHERE IsArchived = 1";

            return ExecuteCount(sql);
        }

        public static int CountHouseholds()
        {
            const string sql = @"
                SELECT COUNT(*)
                FROM dbo.Households";

            return ExecuteCount(sql);
        }

        public static int CountPendingRequests()
        {
            return CountRequestsByStatus("Pending");
        }

        public static int CountRequestsByStatus(string status)
        {
            if (string.IsNullOrWhiteSpace(status))
                throw new ArgumentException("Status is required.");

            const string sql = @"
                SELECT COUNT(*)
                FROM dbo.DocumentRequests
                WHERE Status = @status";

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@status", SqlDbType.NVarChar, 50).Value =
                    status.Trim();

                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public static DashboardCounts GetDashboardCounts()
        {
            const string sql = @"
                SELECT
                    (SELECT COUNT(*) FROM dbo.Residents) AS TotalResidents,
                    (SELECT COUNT(*) FROM dbo.Residents WHERE IsArchived = 0) AS ActiveResidents,
                    (SELECT COUNT(*) FROM dbo.Residents WHERE IsArchived = 1) AS ArchivedResidents,
                    (SELECT COUNT(*) FROM dbo.Households) AS TotalHouseholds,
                    (SELECT COUNT(*) FROM dbo.DocumentRequests WHERE Status = 'Pending') AS PendingRequests,
                    (SELECT COUNT(*) FROM dbo.DocumentRequests WHERE Status = 'Processing') AS ProcessingRequests,
                    (SELECT COUNT(*) FROM dbo.DocumentRequests WHERE Status = 'Ready') AS ReadyDocuments,
                    (SELECT COUNT(*) FROM dbo.DocumentRequests WHERE Status = 'Released') AS ReleasedDocuments";

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            using (var r = cmd.ExecuteReader())
            {
                if (!r.Read())
                    return new DashboardCounts();

                return new DashboardCounts
                {
                    TotalResidents = r.GetInt32(0),
                    ActiveResidents = r.GetInt32(1),
                    ArchivedResidents = r.GetInt32(2),
                    TotalHouseholds = r.GetInt32(3),
                    PendingRequests = r.GetInt32(4),
                    ProcessingRequests = r.GetInt32(5),
                    ReadyDocuments = r.GetInt32(6),
                    ReleasedDocuments = r.GetInt32(7)
                };
            }
        }

        public static List<Resident> GetRecentResidents(int count = 5)
        {
            if (count < 1)
                throw new ArgumentException("Count must be greater than zero.");

            const string sql = @"
                SELECT TOP (@count)
                    ResidentID,
                    FirstName,
                    MiddleName,
                    LastName,
                    Suffix,
                    Sex,
                    DateOfBirth,
                    CivilStatus,
                    Nationality,
                    Occupation,
                    ContactNumber,
                    Email,
                    Address,
                    IsPWD,
                    HouseholdID,
                    UserID,
                    RegistrationDate,
                    IsArchived
                FROM dbo.Residents
                WHERE IsArchived = 0
                ORDER BY RegistrationDate DESC, ResidentID DESC";

            var list = new List<Resident>();

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@count", SqlDbType.Int).Value = count;

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new Resident
                        {
                            ResidentID = r.GetInt32(0),
                            FirstName = r.GetString(1),
                            MiddleName = StrOrNull(r, 2),
                            LastName = r.GetString(3),
                            Suffix = StrOrNull(r, 4),
                            Sex = StrOrNull(r, 5),
                            DateOfBirth = r.IsDBNull(6)
                                ? (DateTime?)null : r.GetDateTime(6),
                            CivilStatus = StrOrNull(r, 7),
                            Nationality = StrOrNull(r, 8),
                            Occupation = StrOrNull(r, 9),
                            ContactNumber = StrOrNull(r, 10),
                            Email = StrOrNull(r, 11),
                            Address = StrOrNull(r, 12),
                            IsPWD = r.GetBoolean(13),
                            HouseholdID = r.IsDBNull(14)
                                ? (int?)null : r.GetInt32(14),
                            UserID = r.IsDBNull(15)
                                ? (int?)null : r.GetInt32(15),
                            RegistrationDate = r.GetDateTime(16),
                            IsArchived = r.GetBoolean(17)
                        });
                    }
                }
            }

            return list;
        }

        public static List<DocumentRequest> GetRecentDocuments(int count = 5)
        {
            if (count < 1)
                throw new ArgumentException("Count must be greater than zero.");

            const string sql = @"
                SELECT TOP (@count)
                    dr.RequestID,
                    dr.ResidentID,
                    r.FirstName + ' ' + r.LastName AS ResidentName,
                    dr.DocumentTypeID,
                    dt.Name AS DocumentName,
                    dr.Purpose,
                    dr.Status,
                    dr.DateRequested,
                    dr.Remarks,
                    dr.RejectionReason,
                    dr.ProcessingNotes,
                    dr.CompletionNotes,
                    dr.DateReady,
                    dr.ReleasedTo,
                    dr.ReleaseNotes,
                    dr.DateReleased,
                    dr.CertificateNo,
                    dr.DateIssued,
                    dr.ProcessedByUserID,
                    dr.ApprovedByUserID
                FROM dbo.DocumentRequests dr
                INNER JOIN dbo.Residents r
                    ON dr.ResidentID = r.ResidentID
                INNER JOIN dbo.DocumentTypes dt
                    ON dr.DocumentTypeID = dt.DocumentTypeID
                ORDER BY dr.DateRequested DESC, dr.RequestID DESC";

            var list = new List<DocumentRequest>();

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@count", SqlDbType.Int).Value = count;

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new DocumentRequest
                        {
                            RequestID = r.GetInt32(0),
                            ResidentID = r.GetInt32(1),
                            ResidentName = StrOrNull(r, 2),
                            DocumentTypeID = r.GetInt32(3),
                            DocumentName = StrOrNull(r, 4),
                            Purpose = StrOrNull(r, 5),
                            Status = StrOrNull(r, 6),
                            DateRequested = r.GetDateTime(7),
                            Remarks = StrOrNull(r, 8),
                            RejectionReason = StrOrNull(r, 9),
                            ProcessingNotes = StrOrNull(r, 10),
                            CompletionNotes = StrOrNull(r, 11),
                            DateReady = r.IsDBNull(12)
                                ? (DateTime?)null : r.GetDateTime(12),
                            ReleasedTo = StrOrNull(r, 13),
                            ReleaseNotes = StrOrNull(r, 14),
                            DateReleased = r.IsDBNull(15)
                                ? (DateTime?)null : r.GetDateTime(15),
                            CertificateNo = StrOrNull(r, 16),
                            DateIssued = r.IsDBNull(17)
                                ? (DateTime?)null : r.GetDateTime(17),
                            ProcessedByUserID = r.IsDBNull(18)
                                ? (int?)null : r.GetInt32(18),
                            ApprovedByUserID = r.IsDBNull(19)
                                ? (int?)null : r.GetInt32(19)
                        });
                    }
                }
            }

            return list;
        }

        public static List<LoginActivity> GetRecentLogins(int count = 5)
        {
            if (count < 1)
                throw new ArgumentException("Count must be greater than zero.");

            const string sql = @"
        SELECT TOP (@count)
            u.Username,
            u.Role,
            MAX(al.LogTime) AS LastLogin
        FROM dbo.ActivityLog al
        INNER JOIN dbo.Users u
            ON al.UserID = u.UserID
        WHERE al.Action = 'Login'
        GROUP BY u.Username, u.Role
        ORDER BY LastLogin DESC";

            var list = new List<LoginActivity>();

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@count", SqlDbType.Int).Value = count;

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new LoginActivity
                        {
                            Username = r.GetString(0),
                            Role = r.GetString(1),
                            LastLogin = r.GetDateTime(2)
                        });
                    }
                }
            }

            return list;
        }

        private static int ExecuteCount(string sql)
        {
            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private static string StrOrNull(SqlDataReader r, int index)
        {
            return r.IsDBNull(index) ? null : r.GetString(index);
        }
    }
}