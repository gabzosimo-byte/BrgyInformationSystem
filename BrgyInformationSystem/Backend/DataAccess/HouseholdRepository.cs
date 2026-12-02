using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem.DataAccess
{
    public static class HouseholdRepository
    {
        public static List<Household> GetAll()
        {
            const string sql = @"
                SELECT h.HouseholdID, h.HouseholdNumber, h.Address, h.DateCreated, h.HeadResidentID,
                       CASE WHEN r.ResidentID IS NOT NULL THEN CONCAT_WS(' ',r.FirstName,r.MiddleName,r.LastName,r.Suffix) END,
                       (SELECT COUNT(*) FROM dbo.Residents m WHERE m.HouseholdID=h.HouseholdID)
                FROM dbo.Households h LEFT JOIN dbo.Residents r ON r.ResidentID=h.HeadResidentID
                ORDER BY h.HouseholdNumber";
            var households = new List<Household>();
            using (var connection = Db.Open())
            using (var command = new SqlCommand(sql, connection))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                    households.Add(new Household
                    {
                        HouseholdID = reader.GetInt32(0), HouseholdNumber = reader.GetString(1),
                        Address = reader.IsDBNull(2) ? null : reader.GetString(2), DateCreated = reader.GetDateTime(3),
                        HeadResidentID = reader.IsDBNull(4) ? (int?)null : reader.GetInt32(4),
                        HeadName = reader.IsDBNull(5) ? null : reader.GetString(5), MemberCount = reader.GetInt32(6)
                    });
            }
            return households;
        }

        public static Household GetById(int householdId)
        {
            return GetAll().FirstOrDefault(h => h.HouseholdID == householdId);
        }

        public static bool NumberInUse(string householdNumber, int? excludeId = null)
        {
            return GetAll().Any(h => h.HouseholdID != excludeId &&
                string.Equals(h.HouseholdNumber, householdNumber?.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public static int Add(string householdNumber, string address)
        {
            return Add(householdNumber, address, null, null, null);
        }

        internal static int Add(string householdNumber, string address, DateTime? dateCreated, int? headId, int? memberId)
        {
            Validate(householdNumber, address);
            using (var connection = Db.Open())
            using (var transaction = connection.BeginTransaction())
            using (var command = new SqlCommand(@"
                INSERT INTO dbo.Households (HouseholdNumber, Address, DateCreated)
                OUTPUT INSERTED.HouseholdID VALUES (@number,@address,COALESCE(@date,SYSDATETIME()))", connection, transaction))
            {
                AddFields(command, householdNumber, address);
                command.Parameters.Add("@date", SqlDbType.DateTime2).Value = (object)dateCreated ?? DBNull.Value;
                int id = (int)command.ExecuteScalar();
                if (memberId.HasValue) ChangeMembership(connection, transaction, id, memberId.Value, false, true);
                if (headId.HasValue)
                {
                    if (headId != memberId) ChangeMembership(connection, transaction, id, headId.Value, false, true);
                    SaveHousehold(connection, transaction, new Household
                    {
                        HouseholdID = id, HouseholdNumber = householdNumber, Address = address, HeadResidentID = headId
                    });
                }
                transaction.Commit();
                return id;
            }
        }

        public static void Update(Household household)
        {
            Update(household, null, null);
        }

        internal static void Update(Household household, int? assignId, int? removeId)
        {
            Validate(household.HouseholdNumber, household.Address);
            if (removeId.HasValue && (removeId == assignId || removeId == household.HeadResidentID))
                throw new ArgumentException("A resident being removed cannot also be assigned or selected as household head.");
            using (var connection = Db.Open())
            using (var transaction = connection.BeginTransaction())
            {
                if (assignId.HasValue) ChangeMembership(connection, transaction, household.HouseholdID, assignId.Value, false, true);
                if (removeId.HasValue) ChangeMembership(connection, transaction, household.HouseholdID, removeId.Value, true, true);
                SaveHousehold(connection, transaction, household);
                transaction.Commit();
            }
        }

        private static void SaveHousehold(SqlConnection connection, SqlTransaction transaction, Household household)
        {
            const string sql = @"
                IF @head IS NOT NULL AND NOT EXISTS
                    (SELECT 1 FROM dbo.Residents WITH (UPDLOCK,HOLDLOCK)
                     WHERE ResidentID=@head AND HouseholdID=@id AND IsArchived=0)
                    THROW 50000, 'The household head must be an active member.', 1;
                UPDATE dbo.Households SET HouseholdNumber=@number, Address=@address, HeadResidentID=@head WHERE HouseholdID=@id;
                IF @@ROWCOUNT=0 THROW 50000, 'Household not found.', 1;";
            using (var command = new SqlCommand(sql, connection, transaction))
            {
                AddFields(command, household.HouseholdNumber, household.Address);
                command.Parameters.Add("@id", SqlDbType.Int).Value = household.HouseholdID;
                command.Parameters.Add("@head", SqlDbType.Int).Value = (object)household.HeadResidentID ?? DBNull.Value;
                command.ExecuteNonQuery();
            }
        }

        public static int CountMembers(int householdId)
        {
            return GetById(householdId)?.MemberCount ?? 0;
        }

        public static void AssignMember(int householdId, int residentId, bool remove)
        {
            using (var connection = Db.Open())
            using (var transaction = connection.BeginTransaction())
            {
                ChangeMembership(connection, transaction, householdId, residentId, remove, false);
                transaction.Commit();
            }
        }

        private static void ChangeMembership(SqlConnection connection, SqlTransaction transaction, int householdId,
            int residentId, bool remove, bool requireUnassigned)
        {
            const string sql = @"
                UPDATE dbo.Residents SET HouseholdID=CASE WHEN @remove=1 THEN NULL ELSE @household END
                WHERE ResidentID=@resident AND
                    ((@remove=1 AND HouseholdID=@household) OR
                     (@remove=0 AND IsArchived=0 AND
                      (@requireUnassigned=0 OR HouseholdID IS NULL OR HouseholdID=@household)));
                IF @@ROWCOUNT=0 THROW 50000, 'The resident is unavailable for this household action.', 1;
                UPDATE dbo.Households SET HeadResidentID=NULL
                WHERE HeadResidentID=@resident AND (@remove=1 OR HouseholdID<>@household);";
            using (var command = new SqlCommand(sql, connection, transaction))
            {
                command.Parameters.Add("@household", SqlDbType.Int).Value = householdId;
                command.Parameters.Add("@resident", SqlDbType.Int).Value = residentId;
                command.Parameters.Add("@remove", SqlDbType.Bit).Value = remove;
                command.Parameters.Add("@requireUnassigned", SqlDbType.Bit).Value = requireUnassigned;
                command.ExecuteNonQuery();
            }
        }

        public static void RemoveEmpty(int householdId)
        {
            const string sql = @"
                DELETE FROM dbo.Households WHERE HouseholdID=@id
                AND NOT EXISTS (SELECT 1 FROM dbo.Residents WHERE HouseholdID=@id);
                IF @@ROWCOUNT=0 THROW 50000, 'Only an empty household can be removed.', 1;";
            using (var connection = Db.Open())
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = householdId;
                command.ExecuteNonQuery();
            }
        }

        private static void Validate(string number, string address)
        {
            if (string.IsNullOrWhiteSpace(number) || number.Trim().Length > 20)
                throw new ArgumentException("Enter a household number of up to 20 characters.");
            if (address?.Trim().Length > 255)
                throw new ArgumentException("The address must be 255 characters or fewer.");
        }

        private static void AddFields(SqlCommand command, string number, string address)
        {
            command.Parameters.Add("@number", SqlDbType.NVarChar, 20).Value = number.Trim();
            command.Parameters.Add("@address", SqlDbType.NVarChar, 255).Value = (object)address?.Trim() ?? DBNull.Value;
        }
    }
}
