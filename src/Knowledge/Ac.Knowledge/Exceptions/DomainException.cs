using System;

namespace Ac.Knowledge.Exceptions
{
    /// <summary>Thrown when an operation would put the knowledge base into a state the ADRs forbid.</summary>
    public sealed class DomainException : Exception
    {
        public DomainException(DomainError error, string message)
            : base(message)
        {
            Error = error;
        }

        public DomainError Error { get; }
    }
}
