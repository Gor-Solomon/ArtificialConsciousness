using System;
using Microsoft.Data.SqlClient;

namespace Ac.Desktop
{
    /// <summary>Names the database for the window title and error messages, for example "ACDatabase on .".</summary>
    public static class DatabaseLabel
    {
        public static string From(string connectionString)
        {
            try
            {
                SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(connectionString);
                return builder.InitialCatalog + " on " + builder.DataSource;
            }
            catch (ArgumentException)
            {
                return "the database";
            }
        }
    }
}
