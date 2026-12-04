using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Ac.Knowledge.Persistence.Tests.Support;
using Microsoft.Data.SqlClient;
using Xunit;

namespace Ac.Knowledge.Persistence.Tests
{
    /// <summary>
    /// The database EF Core creates must be the 2019 schema: same schemas, tables, columns, types, lengths,
    /// nullability and identity columns as the .sql files of the database project.
    /// </summary>
    public class SchemaTests
    {
        private static readonly Regex TablePattern = new Regex(
            @"CREATE\s+TABLE\s+\[(?<schema>\w+)\]\.\[(?<table>\w+)\]",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex ColumnPattern = new Regex(
            @"^\s*\[(?<column>\w+)\]\s+(?<type>\w+)\s*(\((?<args>[^)]*)\))?(?<rest>.*)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex NotNullPattern = new Regex(
            @"\bNOT\s+NULL\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        [SqlServerFact]
        public void Generated_schema_matches_the_2019_sql_files()
        {
            using TestDatabase database = new TestDatabase();

            List<string> expected = ReadExpectedColumns();
            List<string> actual = ReadActualColumns(database.ConnectionString);

            // Seven 2019 tables: AttributeDescription, ConnectionType, ConnectionTypeAttributes, Graph, Node, NodeAttribute, Connection.
            Assert.Equal(7, expected.Select(TableOf).Distinct().Count());
            Assert.Equal(expected, actual);
        }

        /// <summary>Parses every CREATE TABLE in the database project's .sql files.</summary>
        private static List<string> ReadExpectedColumns()
        {
            string sqlFolder = Path.Combine(RepositoryRoot(), "src", "Knowledge", "Ac.Database");
            List<string> columns = new List<string>();

            foreach (string file in Directory.GetFiles(sqlFolder, "*.sql", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(file);
                Match table = TablePattern.Match(text);
                if (!table.Success)
                {
                    continue;
                }

                string prefix = table.Groups["schema"].Value + "." + table.Groups["table"].Value + ".";
                foreach (string line in text.Split('\n'))
                {
                    Match column = ColumnPattern.Match(line);
                    if (!column.Success)
                    {
                        continue;
                    }

                    string type = column.Groups["type"].Value.ToUpperInvariant();
                    string args = column.Groups["args"].Success ? column.Groups["args"].Value.Replace(" ", string.Empty, StringComparison.Ordinal).ToUpperInvariant() : string.Empty;
                    string rest = column.Groups["rest"].Value;
                    bool nullable = !NotNullPattern.IsMatch(rest);
                    bool identity = rest.Contains("IDENTITY", StringComparison.OrdinalIgnoreCase);
                    columns.Add(Describe(prefix + column.Groups["column"].Value, type, args, nullable, identity));
                }
            }

            columns.Sort(StringComparer.OrdinalIgnoreCase);
            return columns;
        }

        /// <summary>Reads the same facts back from the created database.</summary>
        private static List<string> ReadActualColumns(string connectionString)
        {
            const string Query = @"
SELECT c.TABLE_SCHEMA, c.TABLE_NAME, c.COLUMN_NAME, c.DATA_TYPE, c.CHARACTER_MAXIMUM_LENGTH,
       c.NUMERIC_PRECISION, c.NUMERIC_SCALE, c.IS_NULLABLE,
       COLUMNPROPERTY(OBJECT_ID(QUOTENAME(c.TABLE_SCHEMA) + '.' + QUOTENAME(c.TABLE_NAME)), c.COLUMN_NAME, 'IsIdentity')
FROM INFORMATION_SCHEMA.COLUMNS c
JOIN INFORMATION_SCHEMA.TABLES t ON t.TABLE_SCHEMA = c.TABLE_SCHEMA AND t.TABLE_NAME = c.TABLE_NAME
WHERE t.TABLE_TYPE = 'BASE TABLE' AND c.TABLE_NAME <> '__EFMigrationsHistory'";

            List<string> columns = new List<string>();
            using SqlConnection connection = new SqlConnection(connectionString);
            connection.Open();
            using SqlCommand command = new SqlCommand(Query, connection);
            using SqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                string type = reader.GetString(3).ToUpperInvariant();
                string args = string.Empty;
                if (type is "NVARCHAR" or "VARCHAR")
                {
                    int length = reader.GetInt32(4);
                    args = length == -1 ? "MAX" : length.ToString(System.Globalization.CultureInfo.InvariantCulture);
                }
                else if (type == "DECIMAL")
                {
                    args = reader.GetByte(5) + "," + reader.GetInt32(6);
                }

                bool nullable = reader.GetString(7) == "YES";
                bool identity = !reader.IsDBNull(8) && reader.GetInt32(8) == 1;
                string name = reader.GetString(0) + "." + reader.GetString(1) + "." + reader.GetString(2);
                columns.Add(Describe(name, type, args, nullable, identity));
            }

            columns.Sort(StringComparer.OrdinalIgnoreCase);
            return columns;
        }

        private static string TableOf(string describedColumn)
        {
            string qualifiedColumn = describedColumn.Split(' ')[0];
            return qualifiedColumn.Substring(0, qualifiedColumn.LastIndexOf('.'));
        }

        private static string Describe(string column, string type, string args, bool nullable, bool identity)
        {
            string fullType = args.Length == 0 ? type : type + "(" + args + ")";
            return column + " " + fullType + (nullable ? " NULL" : " NOT NULL") + (identity ? " IDENTITY" : string.Empty);
        }

        private static string RepositoryRoot()
        {
            DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ArtificialConsciousness.sln")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
        }
    }
}
