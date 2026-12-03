namespace Ac.Cli
{
    /// <summary>Process exit codes, so scripts can tell failures apart.</summary>
    public static class ExitCodes
    {
        public const int Success = 0;
        public const int UsageError = 2;
        public const int DomainError = 3;
        public const int DatabaseError = 4;
    }
}
