using System.Collections.Generic;
using System.Data.SqlClient;
using BrgyInformationSystem.Models;

namespace BrgyInformationSystem.DataAccess
{
    public static class DocumentTypeRepository
    {
        // Returns all document types in their table order (used for the Create Request dropdown).
        public static List<DocumentType> GetAll()
        {
            const string sql = @"
                SELECT DocumentTypeID, Name, Description
                FROM dbo.DocumentTypes
                ORDER BY DocumentTypeID";

            var list = new List<DocumentType>();
            using (var con = Db.Open())
            using (var cmd = new SqlCommand(sql, con))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    list.Add(new DocumentType
                    {
                        DocumentTypeID = r.GetInt32(0),
                        Name = r.GetString(1),
                        Description = r.IsDBNull(2) ? null : r.GetString(2)
                    });
                }
            }
            return list;
        }
    }
}