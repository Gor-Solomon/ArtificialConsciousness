using System;

namespace Ac.Desktop.ViewModels.Workspace
{
    /// <summary>The database could not be read or written. The knowledge base on screen is unchanged.</summary>
    public sealed class PersistenceFailedException : Exception
    {
        public PersistenceFailedException()
        {
        }

        public PersistenceFailedException(string message)
            : base(message)
        {
        }

        public PersistenceFailedException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
