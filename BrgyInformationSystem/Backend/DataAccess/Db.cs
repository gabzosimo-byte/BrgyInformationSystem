using System.Configuration;
using System.Data.SqlClient;

namespace BrgyInformationSystem.DataAccess
{
    // All repositories use this one connection method.
    public static class Db
    {
        internal static string ConnectionString
        {
            get
            {
                var settings = ConfigurationManager.ConnectionStrings["BarangayDB"];
                if (settings == null || string.IsNullOrWhiteSpace(settings.ConnectionString))
                    throw new ConfigurationErrorsException("The BarangayDB connection string is missing from App.config.");
                return settings.ConnectionString;
            }
        }

        public static SqlConnection Open()
        {
            var connection = new SqlConnection(ConnectionString);
            try
            {
                connection.Open();
                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }
    }
}
