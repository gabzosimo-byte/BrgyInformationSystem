
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem.DataAccess
{
    public static class DocumentRequestRepository
    {
        public const string Pending = "Pending";
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";
        public const string Processing = "Processing";
        public const string Ready = "Ready";
        public const string Released = "Released";

        private static readonly Dictionary<string, string[]> Transitions =
            new Dictionary<string, string[]>
            {
                { Pending, new[] { Approved, Rejected } },
                { Approved, new[] { Processing } },
                { Processing, new[] { Ready } },
                { Ready, new[] { Released } }
            };

        internal const string ResidentNameExpression = @"COALESCE(r.FirstName + ' ', '') +
                COALESCE(r.MiddleName + ' ', '') +
                COALESCE(r.LastName, '') +
                CASE WHEN r.Suffix IS NULL OR r.Suffix = ''
                     THEN '' ELSE ' ' + r.Suffix END";

        private const string SelectColumns = @"
            q.RequestID,
            q.ResidentID,
            " + ResidentNameExpression + @" AS ResidentName,
            q.DocumentTypeID,
            d.Name AS DocumentName,
            q.Purpose,
            q.Status,
            q.DateRequested,
            q.Remarks,
            q.RejectionReason,
            q.ProcessingNotes,
            q.CompletionNotes,
            q.DateReady,
            q.ReleasedTo,
            q.ReleaseNotes,
            q.DateReleased,
            q.ClearedAt,
            q.CertificateNo,
            q.DateIssued,
            q.ProcessedByUserID,
            q.ApprovedByUserID,
            q.School,
            q.GradeLevel,
            q.ScholarshipProgram";

        private const string FromJoins = @"
            FROM dbo.DocumentRequests q
            INNER JOIN dbo.Residents r
                ON r.ResidentID = q.ResidentID
            INNER JOIN dbo.DocumentTypes d
                ON d.DocumentTypeID = q.DocumentTypeID";

        public static List<DocumentRequest> GetAll(
            string status = null,
            string search = null)
        {
            string sql = "SELECT " + SelectColumns + FromJoins +
                         " WHERE 1 = 1";

            if (!string.IsNullOrWhiteSpace(status))
                sql += " AND q.Status = @status";

            if (!string.IsNullOrWhiteSpace(search))
            {
                sql += @"
                    AND (
                        r.FirstName LIKE @search
                        OR r.MiddleName LIKE @search
                        OR r.LastName LIKE @search
                        OR r.Suffix LIKE @search
                        OR d.Name LIKE @search
                        OR CAST(q.RequestID AS NVARCHAR(20)) = @exact
                    )";
            }

            sql += " ORDER BY q.DateRequested DESC, q.RequestID DESC";

            var list = new List<DocumentRequest>();

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                if (!string.IsNullOrWhiteSpace(status))
                    cmd.Parameters.Add("@status", SqlDbType.NVarChar, 50)
                        .Value = status.Trim();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    cmd.Parameters.Add("@search", SqlDbType.NVarChar, 255)
                        .Value = "%" + search.Trim() + "%";

                    cmd.Parameters.Add("@exact", SqlDbType.NVarChar, 20)
                        .Value = search.Trim();
                }

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        list.Add(Map(r));
                }
            }

            return list;
        }

        public static DocumentRequest GetById(int requestId)
        {
            if (requestId <= 0)
                throw new ArgumentException("Invalid request ID.");

            string sql = "SELECT " + SelectColumns + FromJoins +
                         " WHERE q.RequestID = @id";

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = requestId;

                using (var r = cmd.ExecuteReader())
                    return r.Read() ? Map(r) : null;
            }
        }

        internal static void SetCleared(int requestId, bool cleared)
        {
            const string sql = @"
                UPDATE dbo.DocumentRequests
                SET ClearedAt = CASE WHEN @cleared = 1 THEN SYSDATETIME() ELSE NULL END
                WHERE RequestID = @id AND Status IN (@released, @rejected)
                    AND ((@cleared = 1 AND ClearedAt IS NULL) OR (@cleared = 0 AND ClearedAt IS NOT NULL))";
            using (var connection = Db.Open())
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = requestId;
                command.Parameters.Add("@cleared", SqlDbType.Bit).Value = cleared;
                command.Parameters.Add("@released", SqlDbType.NVarChar, 20).Value = Released;
                command.Parameters.Add("@rejected", SqlDbType.NVarChar, 20).Value = Rejected;
                if (command.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Only released or rejected requests can be cleared. If the list changed, search again.");
            }
        }

        // Gets only the document requests belonging to one resident.
        public static List<DocumentRequest> GetByResidentId(int residentId)
        {
            if (residentId <= 0)
                throw new ArgumentException("Invalid resident ID.");

            string sql = "SELECT " + SelectColumns + FromJoins +
                         " WHERE q.ResidentID = @residentId" +
                         " ORDER BY q.DateRequested DESC, q.RequestID DESC";

            var list = new List<DocumentRequest>();

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@residentId", SqlDbType.Int).Value =
                    residentId;

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        list.Add(Map(r));
                }
            }

            return list;
        }

        public static int Create(
            int residentId,
            int documentTypeId,
            string purpose,
            int? ownerUserId = null)
        {
            if (residentId <= 0)
                throw new ArgumentException("Invalid resident ID.");

            if (documentTypeId <= 0)
                throw new ArgumentException("Invalid document type ID.");

            if (string.IsNullOrWhiteSpace(purpose))
                throw new ArgumentException("Request purpose is required.");
            if (purpose.Trim().Length > 255)
                throw new ArgumentException("Request purpose must be 255 characters or fewer.");

            const string sql = @"
                INSERT INTO dbo.DocumentRequests
                    (ResidentID, DocumentTypeID, Purpose, Status)
                OUTPUT INSERTED.RequestID
                SELECT
                    @resident,
                    @doc,
                    @purpose,
                    @pending
                WHERE EXISTS
                (
                    SELECT 1
                    FROM dbo.Residents
                    WHERE ResidentID = @resident
                      AND IsArchived = 0
                      AND (@owner IS NULL OR UserID = @owner)
                )
                AND EXISTS
                (
                    SELECT 1
                    FROM dbo.DocumentTypes
                    WHERE DocumentTypeID = @doc
                )";

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@resident", SqlDbType.Int).Value =
                    residentId;

                cmd.Parameters.Add("@doc", SqlDbType.Int).Value =
                    documentTypeId;

                cmd.Parameters.Add("@owner", SqlDbType.Int).Value = (object)ownerUserId ?? DBNull.Value;
                cmd.Parameters.Add("@purpose", SqlDbType.NVarChar, 255).Value =
                    purpose.Trim();

                cmd.Parameters.Add("@pending", SqlDbType.NVarChar, 50).Value =
                    Pending;

                object newId = cmd.ExecuteScalar();

                if (newId == null || newId == DBNull.Value)
                {
                    throw new InvalidOperationException(
                        "Request creation failed. Check the resident and document type.");
                }

                return Convert.ToInt32(newId);
            }
        }

        public static bool CanChangeStatus(string from, string to)
        {
            if (string.IsNullOrWhiteSpace(from) ||
                string.IsNullOrWhiteSpace(to))
                return false;

            string[] next;

            return Transitions.TryGetValue(from.Trim(), out next)
                && Array.IndexOf(next, to.Trim()) >= 0;
        }

        public static void UpdateStatus(
            int requestId,
            string newStatus,
            string notes,
            int? userId,
            string releasedTo = null,
            string school = null,
            string gradeLevel = null,
            string scholarshipProgram = null)
        {
            if (requestId <= 0)
                throw new ArgumentException("Invalid request ID.");

            if (string.IsNullOrWhiteSpace(newStatus))
                throw new ArgumentException("New status is required.");

            newStatus = newStatus.Trim();

            string setClause;

            switch (newStatus)
            {
                case Approved:
                    RequireUser(userId);
                    setClause =
                        "Remarks = @notes, ApprovedByUserID = @user";
                    break;

                case Rejected:
                    if (string.IsNullOrWhiteSpace(notes))
                        throw new ArgumentException(
                            "A rejection reason is required.");

                    setClause = "RejectionReason = @notes";
                    break;

                case Processing:
                    RequireUser(userId);
                    setClause =
                        "ProcessingNotes = @notes, ProcessedByUserID = @user";
                    break;

                case Ready:
                    setClause =
                        "CompletionNotes = @notes, DateReady = SYSDATETIME()";
                    break;

                case Released:
                    if (string.IsNullOrWhiteSpace(releasedTo))
                        throw new ArgumentException(
                            "The name of the recipient is required.");

                    setClause = @"
                        ReleaseNotes = @notes,
                        ReleasedTo = @releasedTo,
                        DateReleased = SYSDATETIME(),
                        CertificateNo = @certNo,
                        DateIssued = CAST(SYSDATETIME() AS DATE),
                        School = COALESCE(@school, School), GradeLevel = COALESCE(@grade, GradeLevel),
                        ScholarshipProgram = COALESCE(@program, ScholarshipProgram)";
                    break;

                default:
                    throw new ArgumentException(
                        "Unsupported document request status: " + newStatus);
            }

            string prefix = null;

            if (newStatus == Released)
            {
                prefix = SettingsRepository.GetDocumentNumberPrefix();

                if (string.IsNullOrWhiteSpace(prefix))
                    throw new InvalidOperationException(
                        "Set the document number prefix in Settings first.");

                prefix = prefix.Trim();
            }

            using (var con = Db.Open())
            using (var tx = con.BeginTransaction())
            {
                try
                {
                    if (newStatus == Released)
                    {
                        using (var issueLock = new SqlCommand(@"
                            DECLARE @result INT;
                            EXEC @result=sys.sp_getapplock @Resource=N'Barangay certificate numbering',
                                @LockMode=N'Exclusive', @LockOwner=N'Transaction', @LockTimeout=15000;
                            IF @result<0 THROW 50000, 'Certificate numbering is busy. Try releasing again.', 1;", con, tx))
                            issueLock.ExecuteNonQuery();
                    }

                    string current;

                    const string checkSql = @"
                        SELECT q.Status
                        FROM dbo.DocumentRequests q WITH (UPDLOCK, ROWLOCK)
                        WHERE q.RequestID = @id";

                    using (var check = new SqlCommand(checkSql, con, tx))
                    {
                        check.Parameters.Add("@id", SqlDbType.Int).Value =
                            requestId;

                        using (var reader = check.ExecuteReader())
                        {
                            if (!reader.Read())
                                throw new InvalidOperationException("Document request not found.");
                            current = reader.GetString(0);
                        }
                    }

                    if (!CanChangeStatus(current, newStatus))
                    {
                        throw new InvalidOperationException(
                            "Cannot change request status from '" +
                            current + "' to '" + newStatus + "'.");
                    }

                    string certNo = null;

                    if (newStatus == Released)
                    {
                        if (school?.Trim().Length > 150 || gradeLevel?.Trim().Length > 50 || scholarshipProgram?.Trim().Length > 150)
                            throw new ArgumentException("Scholarship details exceed the supported lengths.");
                        certNo = NextCertificateNo(con, tx, prefix);
                    }

                    string updateSql = @"
                        UPDATE dbo.DocumentRequests
                        SET Status = @status, " + setClause + @"
                        WHERE RequestID = @id
                          AND Status = @current";

                    using (var cmd = new SqlCommand(updateSql, con, tx))
                    {
                        cmd.Parameters.Add("@status", SqlDbType.NVarChar, 50)
                            .Value = newStatus;

                        cmd.Parameters.Add("@notes", SqlDbType.NVarChar, 500)
                            .Value = NullIfEmpty(notes);

                        cmd.Parameters.Add("@user", SqlDbType.Int).Value =
                            userId.HasValue
                                ? (object)userId.Value
                                : DBNull.Value;

                        cmd.Parameters.Add("@releasedTo", SqlDbType.NVarChar, 150)
                            .Value = NullIfEmpty(releasedTo);

                        cmd.Parameters.Add("@school", SqlDbType.NVarChar, 150).Value = NullIfEmpty(school);
                        cmd.Parameters.Add("@grade", SqlDbType.NVarChar, 50).Value = NullIfEmpty(gradeLevel);
                        cmd.Parameters.Add("@program", SqlDbType.NVarChar, 150).Value = NullIfEmpty(scholarshipProgram);

                        cmd.Parameters.Add("@certNo", SqlDbType.NVarChar, 30)
                            .Value = certNo == null
                                ? (object)DBNull.Value
                                : certNo;

                        cmd.Parameters.Add("@id", SqlDbType.Int).Value =
                            requestId;

                        cmd.Parameters.Add("@current", SqlDbType.NVarChar, 50)
                            .Value = current;

                        if (cmd.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException(
                                "The request status could not be updated.");
                    }

                    if (newStatus == Released)
                        CertificateSnapshotRepository.Capture(con, tx, requestId);

                    tx.Commit();
                }
                catch
                {
                    try
                    {
                        tx.Rollback();
                    }
                    catch
                    {
                        // Preserve the original exception.
                    }

                    throw;
                }
            }
        }

        private static void RequireUser(int? userId)
        {
            if (!userId.HasValue || userId.Value <= 0)
                throw new ArgumentException(
                    "A valid user ID is required for this action.");
        }

        private static string NextCertificateNo(
            SqlConnection con,
            SqlTransaction tx,
            string prefix)
        {
            int year = DateTime.Now.Year;
            string head = prefix + "-" + year + "-";

            const string sql = @"
                SELECT MAX(
                    TRY_CONVERT(
                        INT,
                        SUBSTRING(CertificateNo, LEN(@head) + 1, 20)
                    )
                )
                FROM dbo.DocumentRequests WITH (UPDLOCK, HOLDLOCK)
                WHERE LEFT(CertificateNo, LEN(@head)) = @head";

            using (var cmd = new SqlCommand(sql, con, tx))
            {
                cmd.Parameters.Add("@head", SqlDbType.NVarChar, 100)
                    .Value = head;

                object max = cmd.ExecuteScalar();

                int last = (max == null || max == DBNull.Value)
                    ? 0
                    : Convert.ToInt32(max);

                string number = head + (last + 1).ToString("D4");
                if (number.Length > 30)
                    throw new InvalidOperationException("The certificate number is too long. Shorten the prefix in Settings.");
                return number;
            }
        }

        private static DocumentRequest Map(SqlDataReader r)
        {
            return new DocumentRequest
            {
                RequestID = r.GetInt32(r.GetOrdinal("RequestID")),
                ResidentID = r.GetInt32(r.GetOrdinal("ResidentID")),
                ResidentName = StrOrNull(r, "ResidentName"),
                DocumentTypeID = r.GetInt32(r.GetOrdinal("DocumentTypeID")),
                DocumentName = StrOrNull(r, "DocumentName"),
                Purpose = StrOrNull(r, "Purpose"),
                Status = StrOrNull(r, "Status"),
                DateRequested = r.GetDateTime(r.GetOrdinal("DateRequested")),
                Remarks = StrOrNull(r, "Remarks"),
                RejectionReason = StrOrNull(r, "RejectionReason"),
                ProcessingNotes = StrOrNull(r, "ProcessingNotes"),
                CompletionNotes = StrOrNull(r, "CompletionNotes"),
                DateReady = DateOrNull(r, "DateReady"),
                ReleasedTo = StrOrNull(r, "ReleasedTo"),
                ReleaseNotes = StrOrNull(r, "ReleaseNotes"),
                DateReleased = DateOrNull(r, "DateReleased"),
                IsCleared = DateOrNull(r, "ClearedAt").HasValue,
                CertificateNo = StrOrNull(r, "CertificateNo"),
                School = StrOrNull(r, "School"),
                GradeLevel = StrOrNull(r, "GradeLevel"),
                ScholarshipProgram = StrOrNull(r, "ScholarshipProgram"),
                DateIssued = DateOrNull(r, "DateIssued"),
                ProcessedByUserID = IntOrNull(r, "ProcessedByUserID"),
                ApprovedByUserID = IntOrNull(r, "ApprovedByUserID")
            };
        }

        private static string StrOrNull(SqlDataReader r, string column)
        {
            int i = r.GetOrdinal(column);
            return r.IsDBNull(i) ? null : r.GetString(i);
        }

        private static DateTime? DateOrNull(
            SqlDataReader r, string column)
        {
            int i = r.GetOrdinal(column);

            return r.IsDBNull(i)
                ? (DateTime?)null
                : r.GetDateTime(i);
        }

        private static int? IntOrNull(SqlDataReader r, string column)
        {
            int i = r.GetOrdinal(column);

            return r.IsDBNull(i)
                ? (int?)null
                : r.GetInt32(i);
        }

        private static object NullIfEmpty(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? (object)DBNull.Value
                : value.Trim();
        }
    }
}
