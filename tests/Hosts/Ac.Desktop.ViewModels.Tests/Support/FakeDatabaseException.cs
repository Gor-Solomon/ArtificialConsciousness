using System.Data.Common;

namespace Ac.Desktop.ViewModels.Tests.Support
{
    /// <summary>Stands for a SqlException: the database is down or refused the write.</summary>
    public sealed class FakeDatabaseException : DbException
    {
        public FakeDatabaseException(string message)
            : base(message)
        {
        }
    }
}
