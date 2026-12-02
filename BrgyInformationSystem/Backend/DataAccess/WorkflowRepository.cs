using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem.DataAccess
{
    internal static class WorkflowRepository
    {
        internal static readonly string[] StaffModules = { "Residents", "Households", "Requests", "Reports" };

        internal static Dictionary<string, bool> GetStaffPermissions()
        {
            var permissions = new Dictionary<string, bool>();
            using (var connection = Db.Open())
            using (var command = new SqlCommand("SELECT Module, IsAllowed FROM dbo.StaffPermissions", connection))
            using (var reader = command.ExecuteReader())
                while (reader.Read())
                    permissions.Add(reader.GetString(0), reader.GetBoolean(1));
            return permissions;
        }

        internal static void SaveStaffPermissions(bool[] allowed)
        {
            using (var connection = Db.Open())
            using (var transaction = connection.BeginTransaction())
            using (var command = new SqlCommand("UPDATE dbo.StaffPermissions SET IsAllowed=@allowed WHERE Module=@module", connection, transaction))
            {
                var flag = command.Parameters.Add("@allowed", SqlDbType.Bit);
                var module = command.Parameters.Add("@module", SqlDbType.NVarChar, 30);
                for (int i = 0; i < StaffModules.Length; i++)
                {
                    flag.Value = allowed[i];
                    module.Value = StaffModules[i];
                    command.ExecuteNonQuery();
                }
                transaction.Commit();
            }
        }

        internal static bool HasAdministrator()
        {
            using (var connection = Db.Open())
            using (var command = new SqlCommand("SELECT COUNT(*) FROM dbo.Users WHERE Role=N'Administrator'", connection))
                return (int)command.ExecuteScalar() > 0;
        }

        internal static void CreateFirstAdministrator(string username, string password, string fullName)
        {
            using (var connection = Db.Open())
            using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
            {
                using (var command = new SqlCommand("SELECT COUNT(*) FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE Role=N'Administrator'", connection, transaction))
                    if ((int)command.ExecuteScalar() > 0)
                        throw new InvalidOperationException("An administrator already exists.");
                UserRepository.Create(new User { Username = username, FullName = fullName, Role = "Administrator", IsActive = true }, password, connection, transaction);
                transaction.Commit();
            }
        }

        internal static int RegisterResident(Resident resident, int residentId, string username, string password)
        {
            if (resident.IsArchived)
                throw new InvalidOperationException("An archived resident cannot be given a login.");

            using (var connection = Db.Open())
            using (var transaction = connection.BeginTransaction())
            {
                var user = new User { Username = username, FullName = resident.FullName, Role = "Resident", IsActive = true };
                int userId = UserRepository.Create(user, password, connection, transaction);
                if (residentId == 0)
                {
                    resident.UserID = userId;
                    residentId = ResidentRepository.Add(resident, connection, transaction);
                }
                else
                {
                    const string sql = "UPDATE dbo.Residents SET UserID=@user WHERE ResidentID=@resident AND UserID IS NULL AND IsArchived=0";
                    using (var command = new SqlCommand(sql, connection, transaction))
                    {
                        command.Parameters.Add("@user", SqlDbType.Int).Value = userId;
                        command.Parameters.Add("@resident", SqlDbType.Int).Value = residentId;
                        if (command.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("Select an active resident who does not already have an account.");
                    }
                }
                transaction.Commit();
                return residentId;
            }
        }

        internal static void EditStaff(int userId, string fullName, bool active, string password)
        {
            using (var connection = Db.Open())
            using (var transaction = connection.BeginTransaction())
            using (var command = new SqlCommand(@"
                UPDATE dbo.Users SET FullName=@name, IsActive=@active
                WHERE UserID=@id AND Role=N'Staff' AND RemovedAt IS NULL", connection, transaction))
            {
                command.Parameters.Add("@name", SqlDbType.NVarChar, 150).Value = fullName;
                command.Parameters.Add("@active", SqlDbType.Bit).Value = active;
                command.Parameters.Add("@id", SqlDbType.Int).Value = userId;
                if (command.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Staff account not found.");
                if (!string.IsNullOrEmpty(password))
                    UserRepository.ResetPassword(userId, password, connection, transaction);
                transaction.Commit();
            }
        }

        internal static void RemoveStaff(int userId)
        {
            const string sql = @"UPDATE dbo.Users SET IsActive=0, RemovedAt=SYSDATETIME()
                WHERE UserID=@id AND Role=N'Staff' AND RemovedAt IS NULL";
            using (var connection = Db.Open())
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = userId;
                if (command.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("This staff account is unavailable. Refresh the list and select another account.");
            }
        }

        internal static void SaveResidentContact(int residentId, int? ownerUserId, string address, string email, string contact)
        {
            const string sql = @"UPDATE dbo.Residents SET Address=@address, Email=@email, ContactNumber=@contact
                WHERE ResidentID=@id AND (@owner IS NULL OR (UserID=@owner AND IsArchived=0))";
            using (var connection = Db.Open())
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@address", SqlDbType.NVarChar, 255).Value = address;
                command.Parameters.Add("@email", SqlDbType.NVarChar, 100).Value = email;
                command.Parameters.Add("@contact", SqlDbType.NVarChar, 20).Value = contact;
                AddResidentScope(command, residentId, ownerUserId);
                if (command.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Resident profile is unavailable.");
            }
        }

        internal static byte[] GetPhoto(int residentId, int? ownerUserId)
        {
            const string sql = @"SELECT Photo FROM dbo.Residents
                WHERE ResidentID=@id AND (@owner IS NULL OR (UserID=@owner AND IsArchived=0))";
            using (var connection = Db.Open())
            using (var command = new SqlCommand(sql, connection))
            {
                AddResidentScope(command, residentId, ownerUserId);
                return command.ExecuteScalar() as byte[];
            }
        }

        internal static void SavePhoto(int residentId, int? ownerUserId, byte[] photo)
        {
            const string sql = @"UPDATE dbo.Residents SET Photo=@photo
                WHERE ResidentID=@id AND (@owner IS NULL OR (UserID=@owner AND IsArchived=0))";
            using (var connection = Db.Open())
            using (var command = new SqlCommand(sql, connection))
            {
                AddResidentScope(command, residentId, ownerUserId);
                command.Parameters.Add("@photo", SqlDbType.VarBinary, -1).Value = photo;
                if (command.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Resident profile is unavailable.");
            }
        }

        private static void AddResidentScope(SqlCommand command, int residentId, int? ownerUserId)
        {
            command.Parameters.Add("@id", SqlDbType.Int).Value = residentId;
            command.Parameters.Add("@owner", SqlDbType.Int).Value = (object)ownerUserId ?? DBNull.Value;
        }
    }
}
