using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Ac.Knowledge.Persistence
{
    /// <summary>Opens the ACDatabase for hosts (the CLI, later the desktop app) without them touching EF Core setup.</summary>
    public static class AcDatabase
    {
        /// <summary>The local default SQL Server instance with the 2019 database name, Windows authentication.</summary>
        public const string DefaultConnectionString = "Server=.;Database=ACDatabase;Integrated Security=true;TrustServerCertificate=true";

        /// <summary>Name of the environment variable that overrides <see cref="DefaultConnectionString"/>.</summary>
        public const string ConnectionStringVariable = "AC_CONNECTION_STRING";

        /// <summary>The connection string from the environment variable, or the default.</summary>
        public static string ResolveConnectionString()
        {
            string? fromEnvironment = Environment.GetEnvironmentVariable(ConnectionStringVariable);
            return string.IsNullOrWhiteSpace(fromEnvironment) ? DefaultConnectionString : fromEnvironment;
        }

        public static IDbContextFactory<AcDbContext> CreateFactory(string connectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

            DbContextOptions<AcDbContext> options = new DbContextOptionsBuilder<AcDbContext>()
                .UseSqlServer(connectionString)
                .Options;
            return new PooledDbContextFactory<AcDbContext>(options);
        }
    }
}
