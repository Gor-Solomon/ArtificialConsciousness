using System;
using Xunit;

namespace Ac.Knowledge.Persistence.Tests.Support
{
    /// <summary>
    /// A test that needs SQL Server LocalDB. It runs on Windows and is skipped elsewhere (the Linux CI has no
    /// LocalDB), or when the environment variable AC_SKIP_SQL_TESTS is set to 1.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class SqlServerFactAttribute : FactAttribute
    {
        public SqlServerFactAttribute()
        {
            if (!OperatingSystem.IsWindows())
            {
                Skip = "Needs SQL Server LocalDB, which exists only on Windows.";
            }
            else if (Environment.GetEnvironmentVariable("AC_SKIP_SQL_TESTS") == "1")
            {
                Skip = "AC_SKIP_SQL_TESTS=1";
            }
        }
    }
}
