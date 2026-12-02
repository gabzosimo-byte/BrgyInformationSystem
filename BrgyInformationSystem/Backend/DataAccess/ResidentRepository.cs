using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem.DataAccess
{
    public static class ResidentRepository
    {
        private const string SelectColumns = @"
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
            IsArchived,
            IsVoter,
            DateArchived";

        public static List<Resident> GetAll(
            bool archived = false, string search = null)
        {
            const string sql = @"
                SELECT " + SelectColumns + @"
                FROM dbo.Residents
                WHERE IsArchived = @archived
                  AND (
                        @search IS NULL
                        OR CONVERT(NVARCHAR(20), ResidentID) = @exact
                        OR CONCAT(FirstName, N' ', LastName) LIKE @search
                        OR FirstName LIKE @search
                        OR MiddleName LIKE @search
                        OR LastName LIKE @search
                        OR Suffix LIKE @search
                        OR ContactNumber LIKE @search
                        OR Email LIKE @search
                        OR Address LIKE @search
                  )
                ORDER BY LastName, FirstName, ResidentID";

            var list = new List<Resident>();

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@archived", SqlDbType.Bit)
                    .Value = archived;

                cmd.Parameters.Add("@exact", SqlDbType.NVarChar, 255).Value = (object)search ?? DBNull.Value;
                cmd.Parameters.Add("@search", SqlDbType.NVarChar, 255)
                    .Value = string.IsNullOrWhiteSpace(search)
                        ? (object)DBNull.Value
                        : "%" + search.Trim() + "%";

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        list.Add(Map(r));
                }
            }

            return list;
        }

        public static Resident GetById(int residentId)
        {
            if (residentId <= 0)
                throw new ArgumentException("Invalid resident ID.");

            const string sql = @"
                SELECT " + SelectColumns + @"
                FROM dbo.Residents
                WHERE ResidentID = @id";

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value =
                    residentId;

                using (var r = cmd.ExecuteReader())
                    return r.Read() ? Map(r) : null;
            }
        }

        public static Resident GetByUserId(int userId)
        {
            if (userId <= 0)
                throw new ArgumentException("Invalid user ID.");

            const string sql = @"
                SELECT " + SelectColumns + @"
                FROM dbo.Residents
                WHERE UserID = @userId
                  AND IsArchived = 0";

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@userId", SqlDbType.Int).Value =
                    userId;

                using (var r = cmd.ExecuteReader())
                    return r.Read() ? Map(r) : null;
            }
        }

        public static int Add(Resident resident)
        {
            using (var connection = Db.Open())
                return Add(resident, connection, null);
        }

        internal static int Add(Resident resident, SqlConnection connection, SqlTransaction transaction)
        {
            ValidateResident(resident);

            const string sql = @"
                INSERT INTO dbo.Residents
                (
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
                    IsArchived,
                    IsVoter,
                    DateArchived
                )
                OUTPUT INSERTED.ResidentID
                VALUES
                (
                    @firstName,
                    @middleName,
                    @lastName,
                    @suffix,
                    @sex,
                    @dateOfBirth,
                    @civilStatus,
                    @nationality,
                    @occupation,
                    @contactNumber,
                    @email,
                    @address,
                    @isPWD,
                    @householdID,
                    @userID,
                    @archived,
                    @voter,
                    CASE WHEN @archived=1 THEN SYSDATETIME() END
                )";

            using (var cmd = new SqlCommand(sql, connection, transaction))
            {
                AddParameters(cmd, resident);
                cmd.Parameters.Add("@archived", SqlDbType.Bit).Value = resident.IsArchived;
                cmd.Parameters.Add("@voter", SqlDbType.Bit).Value = (object)resident.IsVoter ?? DBNull.Value;

                object result = cmd.ExecuteScalar();

                if (result == null || result == DBNull.Value)
                    throw new InvalidOperationException(
                        "Resident registration failed.");

                return Convert.ToInt32(result);
            }
        }

        public static void Update(Resident resident)
        {
            ValidateResident(resident);

            if (resident.ResidentID <= 0)
                throw new ArgumentException("Invalid resident ID.");

            const string sql = @"
                UPDATE dbo.Residents
                SET
                    FirstName = @firstName,
                    MiddleName = @middleName,
                    LastName = @lastName,
                    Suffix = @suffix,
                    Sex = @sex,
                    DateOfBirth = @dateOfBirth,
                    CivilStatus = @civilStatus,
                    Nationality = @nationality,
                    Occupation = @occupation,
                    ContactNumber = @contactNumber,
                    Email = @email,
                    Address = @address,
                    IsPWD = @isPWD,
                    HouseholdID = @householdID,
                    IsArchived = @archived,
                    DateArchived = CASE WHEN @archived=0 THEN NULL WHEN IsArchived=0 THEN SYSDATETIME() ELSE DateArchived END,
                    IsVoter = @voter
                WHERE ResidentID = @residentID;
                IF @@ROWCOUNT = 0 THROW 50000, 'Resident not found.', 1;
                UPDATE dbo.Households SET HeadResidentID = NULL
                WHERE HeadResidentID = @residentID
                  AND (@archived = 1 OR @householdID IS NULL OR HouseholdID <> @householdID);";

            using (var connection = Db.Open())
            using (var transaction = connection.BeginTransaction())
            using (var cmd = new SqlCommand(sql, connection, transaction))
            {
                AddParameters(cmd, resident);
                cmd.Parameters.Add("@archived", SqlDbType.Bit).Value = resident.IsArchived;
                cmd.Parameters.Add("@voter", SqlDbType.Bit).Value = (object)resident.IsVoter ?? DBNull.Value;

                cmd.Parameters.Add("@residentID", SqlDbType.Int)
                    .Value = resident.ResidentID;

                cmd.ExecuteNonQuery();
                transaction.Commit();
            }
        }

        public static void SetArchived(int residentId, bool archived)
        {
            if (residentId <= 0)
                throw new ArgumentException("Invalid resident ID.");

            const string sql = @"
                UPDATE dbo.Residents
                SET IsArchived = @archived,
                    DateArchived = CASE WHEN @archived=0 THEN NULL WHEN IsArchived=0 THEN SYSDATETIME() ELSE DateArchived END
                WHERE ResidentID = @id;
                IF @@ROWCOUNT=0 THROW 50000, 'Resident not found.', 1;
                IF @archived=1 UPDATE dbo.Households SET HeadResidentID=NULL WHERE HeadResidentID=@id;";

            using (var connection = Db.Open())
            using (var transaction = connection.BeginTransaction())
            using (var command = new SqlCommand(sql, connection, transaction))
            {
                command.Parameters.Add("@archived", SqlDbType.Bit).Value = archived;
                command.Parameters.Add("@id", SqlDbType.Int).Value = residentId;
                command.ExecuteNonQuery();
                transaction.Commit();
            }
        }

        internal static void Remove(int residentId)
        {
            const string sql = @"
                DECLARE @userId INT;
                SELECT @userId = UserID FROM dbo.Residents WITH (XLOCK, HOLDLOCK) WHERE ResidentID = @id;
                IF @@ROWCOUNT = 0 THROW 50000, 'Resident not found. Refresh the list and try again.', 1;

                DELETE s FROM dbo.CertificateSnapshots s
                INNER JOIN dbo.DocumentRequests q ON q.RequestID = s.RequestID
                WHERE q.ResidentID = @id;

                DELETE FROM dbo.DocumentRequests WHERE ResidentID = @id;
                UPDATE dbo.Households SET HeadResidentID = NULL WHERE HeadResidentID = @id;
                DELETE FROM dbo.Residents WHERE ResidentID = @id;

                UPDATE dbo.Users SET IsActive = 0, RemovedAt = COALESCE(RemovedAt, SYSDATETIME())
                WHERE UserID = @userId AND Role = N'Resident'
                  AND NOT EXISTS (SELECT 1 FROM dbo.Residents WHERE UserID = @userId);";

            using (var connection = Db.Open())
            using (var transaction = connection.BeginTransaction())
            using (var command = new SqlCommand(sql, connection, transaction))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = residentId;
                command.ExecuteNonQuery();
                transaction.Commit();
            }
        }

        public static bool IsHouseholdInUse(int householdId)
        {
            if (householdId <= 0)
                return false;

            const string sql = @"
                SELECT COUNT(*)
                FROM dbo.Residents
                WHERE HouseholdID = @householdID
                  AND IsArchived = 0";

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@householdID", SqlDbType.Int)
                    .Value = householdId;

                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private static void AddParameters(
            SqlCommand cmd, Resident resident)
        {
            cmd.Parameters.Add("@firstName", SqlDbType.NVarChar, 100)
                .Value = resident.FirstName.Trim();

            cmd.Parameters.Add("@middleName", SqlDbType.NVarChar, 100)
                .Value = OrNull(resident.MiddleName);

            cmd.Parameters.Add("@lastName", SqlDbType.NVarChar, 100)
                .Value = resident.LastName.Trim();

            cmd.Parameters.Add("@suffix", SqlDbType.NVarChar, 20)
                .Value = OrNull(resident.Suffix);

            cmd.Parameters.Add("@sex", SqlDbType.NVarChar, 20)
                .Value = OrNull(resident.Sex);

            cmd.Parameters.Add("@dateOfBirth", SqlDbType.Date)
                .Value = resident.DateOfBirth.HasValue
                    ? (object)resident.DateOfBirth.Value.Date
                    : DBNull.Value;

            cmd.Parameters.Add("@civilStatus", SqlDbType.NVarChar, 30)
                .Value = OrNull(resident.CivilStatus);

            cmd.Parameters.Add("@nationality", SqlDbType.NVarChar, 100)
                .Value = OrNull(resident.Nationality);

            cmd.Parameters.Add("@occupation", SqlDbType.NVarChar, 100)
                .Value = OrNull(resident.Occupation);

            cmd.Parameters.Add("@contactNumber", SqlDbType.NVarChar, 30)
                .Value = OrNull(resident.ContactNumber);

            cmd.Parameters.Add("@email", SqlDbType.NVarChar, 255)
                .Value = OrNull(resident.Email);

            cmd.Parameters.Add("@address", SqlDbType.NVarChar, 255)
                .Value = OrNull(resident.Address);

            cmd.Parameters.Add("@isPWD", SqlDbType.Bit)
                .Value = resident.IsPWD;

            cmd.Parameters.Add("@householdID", SqlDbType.Int)
                .Value = resident.HouseholdID.HasValue
                    ? (object)resident.HouseholdID.Value
                    : DBNull.Value;

            cmd.Parameters.Add("@userID", SqlDbType.Int)
                .Value = resident.UserID.HasValue
                    ? (object)resident.UserID.Value
                    : DBNull.Value;
        }

        private static Resident Map(SqlDataReader r)
        {
            return new Resident
            {
                ResidentID = r.GetInt32(0),
                FirstName = r.GetString(1),
                MiddleName = StrOrNull(r, 2),
                LastName = r.GetString(3),
                Suffix = StrOrNull(r, 4),
                Sex = StrOrNull(r, 5),
                DateOfBirth = r.IsDBNull(6)
                    ? (DateTime?)null
                    : r.GetDateTime(6),
                CivilStatus = StrOrNull(r, 7),
                Nationality = StrOrNull(r, 8),
                Occupation = StrOrNull(r, 9),
                ContactNumber = StrOrNull(r, 10),
                Email = StrOrNull(r, 11),
                Address = StrOrNull(r, 12),
                IsPWD = r.GetBoolean(13),
                HouseholdID = r.IsDBNull(14)
                    ? (int?)null
                    : r.GetInt32(14),
                UserID = r.IsDBNull(15)
                    ? (int?)null
                    : r.GetInt32(15),
                RegistrationDate = r.GetDateTime(16),
                IsArchived = r.GetBoolean(17),
                IsVoter = r.IsDBNull(18) ? (bool?)null : r.GetBoolean(18),
                DateArchived = r.IsDBNull(19) ? (DateTime?)null : r.GetDateTime(19)
            };
        }

        private static void ValidateResident(Resident resident)
        {
            if (resident == null)
                throw new ArgumentNullException(nameof(resident));

            if (string.IsNullOrWhiteSpace(resident.FirstName))
                throw new ArgumentException("First name is required.");

            if (string.IsNullOrWhiteSpace(resident.LastName))
                throw new ArgumentException("Last name is required.");

            if (resident.FirstName.Trim().Length > 50)
                throw new ArgumentException(
                    "First name cannot exceed 50 characters.");

            if (resident.LastName.Trim().Length > 50)
                throw new ArgumentException(
                    "Last name cannot exceed 50 characters.");

            if (resident.MiddleName != null &&
                resident.MiddleName.Trim().Length > 50)
                throw new ArgumentException(
                    "Middle name cannot exceed 50 characters.");

            if (resident.DateOfBirth.HasValue &&
                resident.DateOfBirth.Value.Date > DateTime.Today)
                throw new ArgumentException(
                    "Date of birth cannot be in the future.");

            if (resident.HouseholdID.HasValue &&
                resident.HouseholdID.Value <= 0)
                throw new ArgumentException("Invalid household ID.");

            if (resident.UserID.HasValue &&
                resident.UserID.Value <= 0)
                throw new ArgumentException("Invalid user ID.");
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
