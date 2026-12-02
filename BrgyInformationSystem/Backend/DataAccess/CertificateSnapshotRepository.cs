using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem.DataAccess
{
    internal static class CertificateSnapshotRepository
    {
        internal static CertificateSnapshot Get(int requestId)
        {
            using (var connection = Db.Open())
                return Get(connection, null, requestId);
        }

        internal static CertificateSnapshot CaptureLegacy(int requestId)
        {
            using (var connection = Db.Open())
            using (var transaction = connection.BeginTransaction())
            {
                // Serialize the first print of this request across workstations.
                using (var command = new SqlCommand(@"
                    SELECT RequestID FROM dbo.DocumentRequests WITH (UPDLOCK)
                    WHERE RequestID = @id AND Status = N'Released'", connection, transaction))
                {
                    command.Parameters.Add("@id", SqlDbType.Int).Value = requestId;
                    if (command.ExecuteScalar() == null)
                        throw new InvalidOperationException("The released request is unavailable.");
                }

                var snapshot = Get(connection, transaction, requestId);
                if (snapshot == null)
                {
                    Capture(connection, transaction, requestId);
                    snapshot = Get(connection, transaction, requestId);
                }
                transaction.Commit();
                return snapshot;
            }
        }

        internal static void Capture(SqlConnection connection, SqlTransaction transaction, int requestId)
        {
            byte[] logo;
            using (var command = new SqlCommand("SELECT TOP (1) LogoPath FROM dbo.Settings WITH (HOLDLOCK) ORDER BY SettingID",
                connection, transaction))
            {
                logo = ReadLogo(command.ExecuteScalar() as string);
            }

            const string sql = @"
                INSERT INTO dbo.CertificateSnapshots
                    (RequestID, DocumentName, CertificateNo, DateIssued, ResidentName, ResidentAddress, Purpose,
                     School, GradeLevel, ScholarshipProgram, BarangayName, MunicipalityCity, Province,
                     DocumentText, PaperFormat, Logo)
                SELECT q.RequestID, d.Name, q.CertificateNo, q.DateIssued,
                    " + DocumentRequestRepository.ResidentNameExpression + @", r.Address, q.Purpose,
                    q.School, q.GradeLevel, q.ScholarshipProgram,
                    s.BarangayName, s.MunicipalityCity, s.Province, s.DocumentText, s.PaperFormat, @logo
                FROM dbo.DocumentRequests q
                JOIN dbo.Residents r ON r.ResidentID = q.ResidentID
                JOIN dbo.DocumentTypes d ON d.DocumentTypeID = q.DocumentTypeID
                OUTER APPLY (SELECT TOP (1) BarangayName, MunicipalityCity, Province, DocumentText, PaperFormat
                             FROM dbo.Settings WITH (HOLDLOCK) ORDER BY SettingID) s
                WHERE q.RequestID = @id AND q.Status = N'Released'
                    AND NULLIF(LTRIM(RTRIM(q.CertificateNo)), N'') IS NOT NULL AND q.DateIssued IS NOT NULL;";

            using (var command = new SqlCommand(sql, connection, transaction))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = requestId;
                command.Parameters.Add("@logo", SqlDbType.VarBinary, -1).Value = (object)logo ?? DBNull.Value;
                if (command.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Certificate details are incomplete. Verify the issue number and issue date.");
            }
        }

        private static CertificateSnapshot Get(SqlConnection connection, SqlTransaction transaction, int requestId)
        {
            const string sql = @"
                SELECT DocumentName, CertificateNo, DateIssued, ResidentName, ResidentAddress, Purpose,
                    School, GradeLevel, ScholarshipProgram, BarangayName, MunicipalityCity, Province,
                    DocumentText, PaperFormat, Logo
                FROM dbo.CertificateSnapshots WHERE RequestID = @id;";
            using (var command = new SqlCommand(sql, connection, transaction))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = requestId;
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read()) return null;
                    return new CertificateSnapshot
                    {
                        DocumentName = reader.GetString(0),
                        CertificateNo = reader.GetString(1),
                        DateIssued = reader.GetDateTime(2),
                        ResidentName = reader.GetString(3),
                        ResidentAddress = ReadText(reader, 4),
                        Purpose = ReadText(reader, 5),
                        School = ReadText(reader, 6),
                        GradeLevel = ReadText(reader, 7),
                        ScholarshipProgram = ReadText(reader, 8),
                        BarangayName = ReadText(reader, 9),
                        MunicipalityCity = ReadText(reader, 10),
                        Province = ReadText(reader, 11),
                        DocumentText = ReadText(reader, 12),
                        PaperFormat = ReadText(reader, 13),
                        Logo = reader[14] as byte[]
                    };
                }
            }
        }

        private static string ReadText(SqlDataReader reader, int index)
        {
            return reader.IsDBNull(index) ? null : reader.GetString(index);
        }

        private static byte[] ReadLogo(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                using (var stream = new MemoryStream(bytes))
                using (var image = System.Drawing.Image.FromStream(stream, false, true))
                    return bytes;
            }
            catch (FileNotFoundException)
            {
                return null;
            }
            catch (DirectoryNotFoundException)
            {
                return null;
            }
            catch (ArgumentException ex)
            {
                throw new InvalidOperationException("The configured certificate logo is invalid. Choose a valid image in Settings.", ex);
            }
        }
    }
}
