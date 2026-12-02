using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem.DataAccess
{
    public static class ActivityLogRepository
    {
        public static void Log(int? userId, string action, string details = null)
        {
            if (string.IsNullOrWhiteSpace(action))
                throw new ArgumentException("Activity action is required.");

            const string sql = @"
                INSERT INTO dbo.ActivityLog
                    (UserID, Action, Details, LogTime)
                VALUES
                    (@userID, @action, @details, SYSDATETIME())";

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@userID", SqlDbType.Int).Value =
                    userId.HasValue ? (object)userId.Value : DBNull.Value;

                cmd.Parameters.Add("@action", SqlDbType.NVarChar, 50).Value =
                    action.Trim();

                cmd.Parameters.Add("@details", SqlDbType.NVarChar, 500).Value =
                    string.IsNullOrWhiteSpace(details)
                        ? (object)DBNull.Value
                        : details.Trim();

                cmd.ExecuteNonQuery();
            }
        }

        public static int Count()
        {
            using (var connection = Db.Open())
            using (var command = new SqlCommand("SELECT COUNT(*) FROM dbo.ActivityLog", connection))
                return (int)command.ExecuteScalar();
        }

        public static List<ActivityLogEntry> GetRecent(int count = 20)
        {
            return GetFiltered(null, null, null, null, count);
        }

        public static List<ActivityLogEntry> GetFiltered(
            string search = null,
            string action = null,
            DateTime? from = null,
            DateTime? to = null,
            int count = 100)
        {
            if (count < 1)
                throw new ArgumentException("Count must be greater than zero.");

            if (to.HasValue && to.Value.Date == DateTime.MaxValue.Date)
                throw new ArgumentException("Invalid ending date.");

            const string sql = @"
                SELECT TOP (@count)
                    al.LogID,
                    u.Username,
                    al.Action,
                    al.Details,
                    al.LogTime
                FROM dbo.ActivityLog al
                LEFT JOIN dbo.Users u ON al.UserID = u.UserID
                WHERE
                    (
                        @search IS NULL
                        OR u.Username LIKE @search
                        OR al.Action LIKE @search
                        OR al.Details LIKE @search
                    )
                    AND (@action IS NULL OR al.Action = @action)
                    AND (@from IS NULL OR al.LogTime >= @from)
                    AND (@to IS NULL OR al.LogTime < @to)
                ORDER BY al.LogTime DESC, al.LogID DESC";

            var list = new List<ActivityLogEntry>();

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@count", SqlDbType.Int).Value = count;

                cmd.Parameters.Add("@search", SqlDbType.NVarChar, 255).Value =
                    string.IsNullOrWhiteSpace(search)
                        ? (object)DBNull.Value
                        : "%" + search.Trim() + "%";

                cmd.Parameters.Add("@action", SqlDbType.NVarChar, 50).Value =
                    string.IsNullOrWhiteSpace(action)
                        ? (object)DBNull.Value
                        : action.Trim();

                cmd.Parameters.Add("@from", SqlDbType.DateTime2).Value =
                    from.HasValue ? (object)from.Value.Date : DBNull.Value;

                cmd.Parameters.Add("@to", SqlDbType.DateTime2).Value =
                    to.HasValue
                        ? (object)to.Value.Date.AddDays(1)
                        : DBNull.Value;

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new ActivityLogEntry
                        {
                            LogID = r.GetInt32(0),
                            Username = r.IsDBNull(1) ? "(system)" : r.GetString(1),
                            Action = r.GetString(2),
                            Details = r.IsDBNull(3) ? null : r.GetString(3),
                            LogTime = r.GetDateTime(4)
                        });
                    }
                }
            }

            return list;
        }

        public static List<string> GetActions()
        {
            const string sql = @"
                SELECT DISTINCT Action
                FROM dbo.ActivityLog
                ORDER BY Action";

            var list = new List<string>();

            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                    list.Add(r.GetString(0));
            }

            return list;
        }
    }
}