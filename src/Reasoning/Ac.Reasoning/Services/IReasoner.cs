using Ac.Knowledge.ValueObjects;
using Ac.Reasoning.Answers;

namespace Ac.Reasoning.Services
{
    /// <summary>Deterministic queries over a knowledge base.</summary>
    public interface IReasoner
    {
        /// <summary>Does <paramref name="subjectId"/> IS A <paramref name="targetId"/>, directly or transitively?</summary>
        IsAAnswer IsA(GraphId subjectId, GraphId targetId);

        /// <summary>Resolves a property of a graph, following inheritance and overrides (ADR 0003).</summary>
        PropertyAnswer GetProperty(GraphId subjectId, string propertyName);
    }
}
