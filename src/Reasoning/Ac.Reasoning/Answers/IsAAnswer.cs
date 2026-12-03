using System.Collections.Generic;
using Ac.Reasoning.Derivations;

namespace Ac.Reasoning.Answers
{
    /// <summary>The answer to "is X a Y", directly or through a chain of IS A connections.</summary>
    public sealed class IsAAnswer
    {
        public IsAAnswer(string subject, string target, bool holds, IReadOnlyList<DerivationStep> derivation)
        {
            Subject = subject;
            Target = target;
            Holds = holds;
            Derivation = derivation;
        }

        public string Subject { get; }

        public string Target { get; }

        public bool Holds { get; }

        public IReadOnlyList<DerivationStep> Derivation { get; }
    }
}
