using System;
using System.Data;
using System.Data.SqlClient;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem.DataAccess
{
    public static class SettingsRepository
    {
        public static BarangaySettings Get()
        {
            const string sql = @"
                SELECT TOP 1
                    SettingID,
                    BarangayName,
                    MunicipalityCity,
                    Province,
                    ContactNumber,
                    Email,
                    DocumentNumberPrefix,
                    LogoPath,
                    OfficeAddress,
                    DocumentText,
                    PaperFormat
                FROM dbo.Settings
                ORDER BY SettingID";

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            using (var r = cmd.ExecuteReader())
            {
                if (!r.Read())
                    return null;

                return new BarangaySettings
                {
                    SettingID = r.GetInt32(0),
                    BarangayName = StrOrNull(r, 1),
                    MunicipalityCity = StrOrNull(r, 2),
                    Province = StrOrNull(r, 3),
                    ContactNumber = StrOrNull(r, 4),
                    Email = StrOrNull(r, 5),
                    DocumentNumberPrefix = StrOrNull(r, 6),
                    LogoPath = StrOrNull(r, 7),
                    OfficeAddress = StrOrNull(r, 8),
                    DocumentText = StrOrNull(r, 9),
                    PaperFormat = StrOrNull(r, 10)
                };
            }
        }

        public static string GetDocumentNumberPrefix()
        {
            BarangaySettings settings = Get();

            if (settings == null ||
                string.IsNullOrWhiteSpace(settings.DocumentNumberPrefix))
                return "BRGY";

            return settings.DocumentNumberPrefix.Trim();
        }

        public static void Update(BarangaySettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            if (settings.SettingID <= 0)
                throw new ArgumentException("Invalid settings ID.");

            ValidateLength(settings.BarangayName, 100, "Barangay name");
            ValidateLength(settings.MunicipalityCity, 100, "Municipality/City");
            ValidateLength(settings.Province, 100, "Province");
            ValidateLength(settings.ContactNumber, 20, "Contact number");
            ValidateLength(settings.Email, 100, "Email");
            ValidateLength(settings.DocumentNumberPrefix, 20, "Document prefix");
            ValidateLength(settings.LogoPath, 255, "Logo path");
            ValidateLength(settings.OfficeAddress, 255, "Office address");
            ValidateLength(settings.DocumentText, 500, "Document text");
            if (!string.IsNullOrEmpty(settings.PaperFormat) && settings.PaperFormat != "A4" && settings.PaperFormat != "Letter")
                throw new ArgumentException("Choose A4, Letter, or the printer default.");

            const string sql = @"
                UPDATE dbo.Settings
                SET
                    BarangayName = @barangayName,
                    MunicipalityCity = @municipalityCity,
                    Province = @province,
                    ContactNumber = @contactNumber,
                    Email = @email,
                    DocumentNumberPrefix = @prefix,
                    LogoPath = @logoPath,
                    OfficeAddress = @address,
                    DocumentText = @documentText,
                    PaperFormat = @paperFormat
                WHERE SettingID = @id";

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@barangayName", SqlDbType.NVarChar, 100).Value =
                    OrNull(settings.BarangayName);

                cmd.Parameters.Add("@municipalityCity", SqlDbType.NVarChar, 100).Value =
                    OrNull(settings.MunicipalityCity);

                cmd.Parameters.Add("@province", SqlDbType.NVarChar, 100).Value =
                    OrNull(settings.Province);

                cmd.Parameters.Add("@contactNumber", SqlDbType.NVarChar, 20).Value =
                    OrNull(settings.ContactNumber);

                cmd.Parameters.Add("@email", SqlDbType.NVarChar, 100).Value =
                    OrNull(settings.Email);

                cmd.Parameters.Add("@prefix", SqlDbType.NVarChar, 20).Value =
                    OrNull(settings.DocumentNumberPrefix);

                cmd.Parameters.Add("@logoPath", SqlDbType.NVarChar, 255).Value =
                    OrNull(settings.LogoPath);

                cmd.Parameters.Add("@address", SqlDbType.NVarChar, 255).Value = OrNull(settings.OfficeAddress);
                cmd.Parameters.Add("@documentText", SqlDbType.NVarChar, 500).Value = OrNull(settings.DocumentText);
                cmd.Parameters.Add("@paperFormat", SqlDbType.NVarChar, 20).Value = OrNull(settings.PaperFormat);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value =
                    settings.SettingID;

                if (cmd.ExecuteNonQuery() == 0)
                    throw new InvalidOperationException("Settings record not found.");
            }
        }

        private static void ValidateLength(string value, int maxLength, string field)
        {
            if (value != null && value.Trim().Length > maxLength)
                throw new ArgumentException(
                    field + " cannot exceed " + maxLength + " characters.");
        }

        private static string StrOrNull(SqlDataReader r, int index)
        {
            return r.IsDBNull(index) ? null : r.GetString(index);
        }

        private static object OrNull(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? (object)DBNull.Value
                : value.Trim();
        }
    }
}