using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem.DataAccess
{
    public static class UserRepository
    {
        public const string RoleAdministrator = "Administrator";
        public const string RoleStaff = "Staff";
        public const string RoleResident = "Resident";

        private const int MinPasswordLength = 8;
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 150000;

        private const string SelectColumns =
            "UserID, Username, Role, FullName, Email, ContactNumber, IsActive, CreatedAt";

        // ---------- Authentication ----------

        public static User Authenticate(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrEmpty(password))
                return null;

            const string sql = @"
                SELECT u.UserID, u.Username, u.Password, u.Role, u.FullName, u.IsActive
                FROM dbo.Users u
                WHERE u.Username = @username AND u.IsActive = 1 AND u.RemovedAt IS NULL
                  AND (u.Role <> N'Resident' OR EXISTS (
                      SELECT 1 FROM dbo.Residents r
                      WHERE r.UserID = u.UserID AND r.IsArchived = 0
                  ))";

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@username", SqlDbType.NVarChar, 100)
                    .Value = username.Trim();

                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read())
                        return null;

                    int userId = r.GetInt32(0);
                    string storedPassword = r.GetString(2);

                    bool valid;
                    bool needsUpgrade;

                    VerifyPassword(
                        storedPassword,
                        password,
                        out valid,
                        out needsUpgrade);

                    if (!valid)
                        return null;

                    User user = new User
                    {
                        UserID = userId,
                        Username = r.GetString(1),
                        Role = r.GetString(3),
                        FullName = r.IsDBNull(4) ? null : r.GetString(4),
                        IsActive = r.GetBoolean(5)
                    };

                    r.Close();

                    if (needsUpgrade)
                    {
                        UpdatePasswordHash(
                            con,
                            userId,
                            storedPassword,
                            HashPassword(password));
                    }

                    return user;
                }
            }
        }

        // ---------- User retrieval ----------

        public static List<User> GetAll()
        {
            string sql = "SELECT " + SelectColumns +
                         " FROM dbo.Users WHERE RemovedAt IS NULL ORDER BY Username";

            var list = new List<User>();

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                    list.Add(Map(r));
            }

            return list;
        }

        public static User GetById(int userId)
        {
            if (userId <= 0)
                throw new ArgumentException("Invalid user ID.");

            string sql = "SELECT " + SelectColumns +
                         " FROM dbo.Users WHERE UserID = @id";

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = userId;

                using (var r = cmd.ExecuteReader())
                    return r.Read() ? Map(r) : null;
            }
        }

        public static bool UsernameExists(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return false;

            const string sql =
                "SELECT COUNT(*) FROM dbo.Users WHERE Username = @username";

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@username", SqlDbType.NVarChar, 100)
                    .Value = username.Trim();

                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // ---------- Account creation ----------

        public static int Create(User user, string password)
        {
            using (var connection = Db.Open())
                return Create(user, password, connection, null);
        }

        internal static int Create(User user, string password, SqlConnection connection, SqlTransaction transaction)
        {
            if (user == null)
                throw new ArgumentNullException(nameof(user));

            if (string.IsNullOrWhiteSpace(user.Username))
                throw new ArgumentException("Username is required.");

            string username = user.Username.Trim();

            if (username.Length > 50)
                throw new ArgumentException("Username cannot exceed 50 characters.");

            if (!IsValidRole(user.Role))
                throw new ArgumentException(
                    "Role must be Administrator, Staff, or Resident.");

            ValidateNewPassword(password);

            const string sql = @"
                INSERT INTO dbo.Users
                    (Username, Password, Role, FullName, Email, ContactNumber, IsActive)
                OUTPUT INSERTED.UserID
                VALUES
                    (@username, @password, @role, @fullName, @email, @contact, @active)";

            using (var cmd = new SqlCommand(sql, connection, transaction))
            {
                cmd.Parameters.Add("@username", SqlDbType.NVarChar, 100)
                    .Value = username;

                cmd.Parameters.Add("@password", SqlDbType.NVarChar, 255)
                    .Value = HashPassword(password);
                cmd.Parameters.Add("@active", SqlDbType.Bit).Value = user.IsActive;

                cmd.Parameters.Add("@role", SqlDbType.NVarChar, 50)
                    .Value = user.Role.Trim();

                cmd.Parameters.Add("@fullName", SqlDbType.NVarChar, 255)
                    .Value = OrNull(user.FullName);

                cmd.Parameters.Add("@email", SqlDbType.NVarChar, 255)
                    .Value = OrNull(user.Email);

                cmd.Parameters.Add("@contact", SqlDbType.NVarChar, 50)
                    .Value = OrNull(user.ContactNumber);

                try
                {
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
                catch (SqlException ex)
                {
                    if (ex.Number == 2601 || ex.Number == 2627)
                    {
                        throw new InvalidOperationException(
                            "That username is already taken.");
                    }

                    throw;
                }
            }
        }

        // ---------- Profile management ----------

        public static void UpdateProfile(
            int userId,
            string fullName,
            string email,
            string contactNumber)
        {
            if (userId <= 0)
                throw new ArgumentException("Invalid user ID.");

            const string sql = @"
                UPDATE dbo.Users
                SET FullName = @fullName,
                    Email = @email,
                    ContactNumber = @contact
                WHERE UserID = @id";

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@fullName", SqlDbType.NVarChar, 255)
                    .Value = OrNull(fullName);

                cmd.Parameters.Add("@email", SqlDbType.NVarChar, 255)
                    .Value = OrNull(email);

                cmd.Parameters.Add("@contact", SqlDbType.NVarChar, 50)
                    .Value = OrNull(contactNumber);

                cmd.Parameters.Add("@id", SqlDbType.Int).Value = userId;

                EnsureUpdated(
                    cmd.ExecuteNonQuery(),
                    "User not found.");
            }
        }

        // ---------- Password management ----------

        public static void ChangePassword(
            int userId,
            string currentPassword,
            string newPassword)
        {
            if (userId <= 0)
                throw new ArgumentException("Invalid user ID.");

            if (string.IsNullOrEmpty(currentPassword))
                throw new ArgumentException(
                    "Current password is required.");

            ValidateNewPassword(newPassword);

            using (var con = Db.Open())
            using (var tx = con.BeginTransaction())
            {
                try
                {
                    string storedPassword;

                    const string checkSql = @"
                        SELECT Password
                        FROM dbo.Users WITH (UPDLOCK, ROWLOCK)
                        WHERE UserID = @id";

                    using (var check = new SqlCommand(checkSql, con, tx))
                    {
                        check.Parameters.Add("@id", SqlDbType.Int)
                            .Value = userId;

                        object result = check.ExecuteScalar();

                        if (result == null || result == DBNull.Value)
                            throw new InvalidOperationException(
                                "User not found.");

                        storedPassword = Convert.ToString(result);
                    }

                    bool valid;
                    bool needsUpgrade;

                    VerifyPassword(
                        storedPassword,
                        currentPassword,
                        out valid,
                        out needsUpgrade);

                    if (!valid)
                        throw new InvalidOperationException(
                            "The current password is incorrect.");

                    const string updateSql = @"
                        UPDATE dbo.Users
                        SET Password = @password
                        WHERE UserID = @id";

                    using (var update = new SqlCommand(updateSql, con, tx))
                    {
                        update.Parameters.Add(
                            "@password",
                            SqlDbType.NVarChar,
                            255).Value = HashPassword(newPassword);

                        update.Parameters.Add("@id", SqlDbType.Int)
                            .Value = userId;

                        EnsureUpdated(
                            update.ExecuteNonQuery(),
                            "User not found.");
                    }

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

        public static void ResetPassword(int userId, string newPassword)
        {
            using (var connection = Db.Open())
                ResetPassword(userId, newPassword, connection, null);
        }

        internal static void ResetPassword(int userId, string newPassword, SqlConnection connection, SqlTransaction transaction)
        {
            if (userId <= 0)
                throw new ArgumentException("Invalid user ID.");

            ValidateNewPassword(newPassword);

            const string sql = @"
                UPDATE dbo.Users
                SET Password = @password
                WHERE UserID = @id";

            using (var cmd = new SqlCommand(sql, connection, transaction))
            {
                cmd.Parameters.Add("@password", SqlDbType.NVarChar, 255)
                    .Value = HashPassword(newPassword);

                cmd.Parameters.Add("@id", SqlDbType.Int).Value = userId;

                EnsureUpdated(
                    cmd.ExecuteNonQuery(),
                    "User not found.");
            }
        }

        // ---------- Account activation ----------

        public static void SetActive(int userId, bool isActive)
        {
            if (userId <= 0)
                throw new ArgumentException("Invalid user ID.");

            const string sql = @"
                UPDATE dbo.Users
                SET IsActive = @active
                WHERE UserID = @id AND RemovedAt IS NULL";

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@active", SqlDbType.Bit)
                    .Value = isActive;

                cmd.Parameters.Add("@id", SqlDbType.Int)
                    .Value = userId;

                EnsureUpdated(
                    cmd.ExecuteNonQuery(),
                    "User not found.");
            }
        }

        public static bool IsValidRole(string role)
        {
            if (string.IsNullOrWhiteSpace(role))
                return false;

            role = role.Trim();

            return role == RoleAdministrator ||
                   role == RoleStaff ||
                   role == RoleResident;
        }

        // ---------- Password hashing ----------

        private static string HashPassword(string password)
        {
            byte[] salt = new byte[SaltSize];

            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);

            using (var derive = new Rfc2898DeriveBytes(
                password,
                salt,
                Iterations,
                HashAlgorithmName.SHA256))
            {
                byte[] hash = derive.GetBytes(HashSize);

                return "PBKDF2-SHA256$" +
                       Iterations + "$" +
                       Convert.ToBase64String(salt) + "$" +
                       Convert.ToBase64String(hash);
            }
        }

        private static void VerifyPassword(
            string storedPassword,
            string enteredPassword,
            out bool valid,
            out bool needsUpgrade)
        {
            valid = false;
            needsUpgrade = false;

            if (storedPassword == null || enteredPassword == null)
                return;

            // New PBKDF2-SHA256 passwords and old PBKDF2-SHA1 passwords.
            bool sha256 = storedPassword.StartsWith(
                "PBKDF2-SHA256$",
                StringComparison.Ordinal);

            bool sha1 = storedPassword.StartsWith(
                "PBKDF2$",
                StringComparison.Ordinal);

            if (sha256 || sha1)
            {
                string[] parts = storedPassword.Split('$');

                if (parts.Length != 4)
                    return;

                int iterations;

                if (!int.TryParse(parts[1], out iterations) ||
                    iterations < 1 ||
                    iterations > 1000000)
                    return;

                try
                {
                    byte[] salt = Convert.FromBase64String(parts[2]);
                    byte[] expected = Convert.FromBase64String(parts[3]);

                    if (salt.Length != SaltSize ||
                        expected.Length != HashSize)
                        return;

                    using (var derive = new Rfc2898DeriveBytes(
                        enteredPassword,
                        salt,
                        iterations,
                        sha256
                            ? HashAlgorithmName.SHA256
                            : HashAlgorithmName.SHA1))
                    {
                        byte[] actual = derive.GetBytes(expected.Length);

                        valid = FixedTimeEquals(actual, expected);
                    }

                    // Upgrade older PBKDF2-SHA1 hashes after successful login.
                    needsUpgrade = valid && sha1;
                }
                catch (FormatException)
                {
                    valid = false;
                }
                catch (ArgumentException)
                {
                    valid = false;
                }
                catch (CryptographicException)
                {
                    valid = false;
                }

                return;
            }

            // Support existing plaintext accounts.
            valid = string.Equals(
                storedPassword,
                enteredPassword,
                StringComparison.Ordinal);

            needsUpgrade = valid;
        }

        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;

            int difference = 0;

            for (int i = 0; i < a.Length; i++)
                difference |= a[i] ^ b[i];

            return difference == 0;
        }

        private static void UpdatePasswordHash(
            SqlConnection con,
            int userId,
            string oldPassword,
            string newHash)
        {
            const string sql = @"
                UPDATE dbo.Users
                SET Password = @newPassword
                WHERE UserID = @id
                  AND Password = @oldPassword";

            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@newPassword", SqlDbType.NVarChar, 255)
                    .Value = newHash;

                cmd.Parameters.Add("@id", SqlDbType.Int)
                    .Value = userId;

                cmd.Parameters.Add("@oldPassword", SqlDbType.NVarChar, 255)
                    .Value = oldPassword;

                cmd.ExecuteNonQuery();
            }
        }

        // ---------- Helpers ----------

        private static void ValidateNewPassword(string password)
        {
            if (string.IsNullOrEmpty(password) ||
                password.Length < MinPasswordLength)
            {
                throw new ArgumentException(
                    "Password must be at least 8 characters.");
            }
        }

        private static void EnsureUpdated(int rows, string message)
        {
            if (rows == 0)
                throw new InvalidOperationException(message);
        }

        private static User Map(SqlDataReader r)
        {
            return new User
            {
                UserID = r.GetInt32(0),
                Username = r.GetString(1),
                Role = r.GetString(2),
                FullName = r.IsDBNull(3) ? null : r.GetString(3),
                Email = r.IsDBNull(4) ? null : r.GetString(4),
                ContactNumber = r.IsDBNull(5) ? null : r.GetString(5),
                IsActive = r.GetBoolean(6),
                CreatedAt = r.GetDateTime(7)
            };
        }

        private static object OrNull(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? (object)DBNull.Value
                : value.Trim();
        }
    }
}
