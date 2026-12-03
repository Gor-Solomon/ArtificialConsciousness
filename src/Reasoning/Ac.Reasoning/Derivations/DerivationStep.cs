using Ac.Knowledge.ValueObjects;

namespace Ac.Reasoning.Derivations
{
    /// <summary>One stored connection the reasoner relied on, and how it relied on it.</summary>
    public sealed class DerivationStep
    {
        public DerivationStep(StepKind kind, ConnectionId connectionId, string explanation)
        {
            Kind = kind;
            ConnectionId = connectionId;
            Explanation = explanation;
        }

        public StepKind Kind { get; }

        public ConnectionId ConnectionId { get; }

        public string Explanation { get; }
    }
}
