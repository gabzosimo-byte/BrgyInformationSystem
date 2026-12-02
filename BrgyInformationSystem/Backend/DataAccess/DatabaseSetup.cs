using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Text.RegularExpressions;

namespace BrgyInformationSystem.DataAccess
{
    internal static class DatabaseSetup
    {
        internal static void ApplyLocalSchema()
        {
            var settings = new SqlConnectionStringBuilder(Db.ConnectionString);
            if (!settings.DataSource.StartsWith("(localdb)\\", StringComparison.OrdinalIgnoreCase))
                return;

            string database = settings.InitialCatalog;
            if (string.IsNullOrWhiteSpace(database) || database.Length > 128 ||
                Array.Exists(new[] { "master", "model", "msdb", "tempdb" },
                    name => database.Equals(name, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Configure a user database for BarangayDB in App.config.");

            var master = new SqlConnectionStringBuilder(settings.ConnectionString) { InitialCatalog = "master", Pooling = false };
            using (var connection = new SqlConnection(master.ConnectionString))
            {
                connection.Open();
                // The session lock is held until this dedicated connection closes.
                using (var command = new SqlCommand(@"
                    DECLARE @resource NVARCHAR(255)=N'BarangayDB setup: ' + @database;
                    DECLARE @result INT;
                    EXEC @result=sys.sp_getapplock @Resource=@resource, @LockMode=N'Exclusive', @LockOwner=N'Session', @LockTimeout=15000;
                    IF @result<0 THROW 50000, 'Could not lock the database for setup.', 1;
                    IF DB_ID(@database) IS NULL
                    BEGIN
                        DECLARE @create NVARCHAR(300)=N'CREATE DATABASE ' + QUOTENAME(@database);
                        EXEC sys.sp_executesql @create;
                    END", connection))
                {
                    command.Parameters.Add("@database", SqlDbType.NVarChar, 128).Value = database;
                    command.ExecuteNonQuery();
                }

                connection.ChangeDatabase(database);
                using (var transaction = connection.BeginTransaction())
                using (var stream = typeof(DatabaseSetup).Assembly.GetManifestResourceStream("BarangayDB_Schema.sql"))
                using (var reader = new StreamReader(stream))
                {
                    foreach (var batch in Regex.Split(reader.ReadToEnd(), @"(?im)^\s*GO\s*$"))
                    {
                        if (string.IsNullOrWhiteSpace(batch) || batch.Contains("CREATE DATABASE BarangayDB;") ||
                            batch.TrimStart().StartsWith("USE BarangayDB;", StringComparison.OrdinalIgnoreCase))
                            continue;
                        using (var command = new SqlCommand(batch, connection, transaction))
                            command.ExecuteNonQuery();
                    }
                    transaction.Commit();
                }
            }
        }
    }
}
