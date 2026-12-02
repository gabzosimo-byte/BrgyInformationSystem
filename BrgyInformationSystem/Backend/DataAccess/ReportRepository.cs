using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem.DataAccess
{
    public static class ReportRepository
    {
        public static List<ResidentReportRow> GetResidentsReport(
            string search = null,
            bool includeArchived = false)
        {
            const string sql = @"
                SELECT
                    r.ResidentID,
                    r.FirstName,
                    r.MiddleName,
                    r.LastName,
                    r.Suffix,
                    r.DateOfBirth,
                    r.Sex,
                    r.CivilStatus,
                    r.Occupation,
                    r.Address,
                    r.IsArchived
                FROM dbo.Residents r
                WHERE
                    (@includeArchived = 1 OR r.IsArchived = 0)
                    AND
                    (
                        @search IS NULL
                        OR r.FirstName LIKE @search
                        OR r.MiddleName LIKE @search
                        OR r.LastName LIKE @search
                        OR r.Suffix LIKE @search
                        OR r.Address LIKE @search
                        OR r.ContactNumber LIKE @search
                    )
                ORDER BY r.LastName, r.FirstName";

            var list = new List<ResidentReportRow>();

            // Fetch barangay settings only once.
            BarangaySettings settings = SettingsRepository.Get();

            string barangayName = settings == null
                ? null
                : settings.BarangayName;

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@includeArchived", SqlDbType.Bit).Value =
                    includeArchived;

                cmd.Parameters.Add("@search", SqlDbType.NVarChar, 255).Value =
                    string.IsNullOrWhiteSpace(search)
                        ? (object)DBNull.Value
                        : "%" + search.Trim() + "%";

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        DateTime? birthDate = r.IsDBNull(5)
                            ? (DateTime?)null
                            : r.GetDateTime(5);

                        list.Add(new ResidentReportRow
                        {
                            ResidentID = r.GetInt32(0),

                            FullName = BuildFullName(
                                StrOrNull(r, 1),
                                StrOrNull(r, 2),
                                StrOrNull(r, 3),
                                StrOrNull(r, 4)),

                            Age = birthDate.HasValue
                                ? AgeOn(birthDate.Value, DateTime.Today)
                                : (int?)null,

                            Sex = StrOrNull(r, 6),
                            CivilStatus = StrOrNull(r, 7),
                            Occupation = StrOrNull(r, 8),
                            Barangay = barangayName,
                            Address = StrOrNull(r, 9),
                            IsArchived = r.GetBoolean(10)
                        });
                    }
                }
            }

            return list;
        }

        public static List<HouseholdReportRow> GetHouseholdsReport(
            string search = null)
        {
            const string sql = @"
                SELECT
                    h.HouseholdID,
                    h.HouseholdNumber,
                    h.Address,
                    COUNT(r.ResidentID) AS MemberCount
                FROM dbo.Households h
                LEFT JOIN dbo.Residents r
                    ON h.HouseholdID = r.HouseholdID
                WHERE
                    (
                        @search IS NULL
                        OR h.HouseholdNumber LIKE @search
                        OR h.Address LIKE @search
                    )
                GROUP BY
                    h.HouseholdID,
                    h.HouseholdNumber,
                    h.Address
                ORDER BY h.HouseholdNumber";

            var list = new List<HouseholdReportRow>();

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@search", SqlDbType.NVarChar, 255).Value =
                    string.IsNullOrWhiteSpace(search)
                        ? (object)DBNull.Value
                        : "%" + search.Trim() + "%";

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new HouseholdReportRow
                        {
                            HouseholdID = r.GetInt32(0),
                            HouseholdNumber = r.GetString(1),
                            Address = StrOrNull(r, 2),
                            MemberCount = r.GetInt32(3)
                        });
                    }
                }
            }

            return list;
        }

        public static List<DocumentRequest> GetDocumentsReport(
            string status = null,
            string search = null)
        {
            return DocumentRequestRepository.GetAll(
                string.IsNullOrWhiteSpace(status) ? null : status.Trim(),
                search);
        }

        private static string BuildFullName(
            string firstName,
            string middleName,
            string lastName,
            string suffix)
        {
            string name = firstName ?? "";

            if (!string.IsNullOrWhiteSpace(middleName))
                name += " " + middleName;

            if (!string.IsNullOrWhiteSpace(lastName))
                name += " " + lastName;

            if (!string.IsNullOrWhiteSpace(suffix))
                name += " " + suffix;

            return name.Trim();
        }

        private static int? AgeOn(DateTime birthDate, DateTime referenceDate)
        {
            if (birthDate.Date > referenceDate.Date)
                return null;

            int age = referenceDate.Year - birthDate.Year;

            if (birthDate.Date > referenceDate.AddYears(-age).Date)
                age--;

            return age;
        }

        private static string StrOrNull(SqlDataReader r, int index)
        {
            return r.IsDBNull(index) ? null : r.GetString(index);
        }
    }
}
