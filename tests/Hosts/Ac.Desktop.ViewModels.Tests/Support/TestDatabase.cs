using System;
using Ac.Knowledge.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Ac.Desktop.ViewModels.Tests.Support
{
    /// <summary>
    /// A throw-away database on SQL Server LocalDB, created from the EF Core model and dropped on dispose.
    /// The real ACDatabase is never touched.
    /// </summary>
    public sealed class TestDatabase : IDisposable
    {
        public TestDatabase()
        {
            Name = "AcTest_" + Guid.NewGuid().ToString("N");
            ConnectionString = @"Server=(localdb)\MSSQLLocalDB;Database=" + Name + ";Integrated Security=true;TrustServerCertificate=true";

            DbContextOptions<AcDbContext> options = new DbContextOptionsBuilder<AcDbContext>()
                .UseSqlServer(ConnectionString)
                .Options;
            Factory = new PooledDbContextFactory<AcDbContext>(options);

            using AcDbContext context = Factory.CreateDbContext();
            context.Database.EnsureCreated();
        }

        public string Name { get; }

        public string ConnectionString { get; }

        public IDbContextFactory<AcDbContext> Factory { get; }

        public void Dispose()
        {
            using AcDbContext context = Factory.CreateDbContext();
            context.Database.EnsureDeleted();
        }
    }
}
