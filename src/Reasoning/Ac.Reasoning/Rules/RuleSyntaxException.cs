using System;

namespace Ac.Reasoning.Rules
{
    /// <summary>A rule that does not parse. The message names the column (1-based) and what was expected.</summary>
    public sealed class RuleSyntaxException : Exception
    {
        public RuleSyntaxException()
        {
        }

        public RuleSyntaxException(string message)
            : base(message)
        {
        }

        public RuleSyntaxException(string message, Exception innerException)
            : base(message, innerException)
        {
        }

        public RuleSyntaxException(int position, string problem)
            : base("Column " + (position + 1) + ": " + problem)
        {
            Position = position;
        }

        /// <summary>Zero-based index of the character where parsing stopped.</summary>
        public int Position { get; }
    }
}
