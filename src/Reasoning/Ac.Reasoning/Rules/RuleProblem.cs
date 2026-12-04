using Ac.Knowledge.ValueObjects;

namespace Ac.Reasoning.Rules
{
    /// <summary>A rule that does not parse, or a stored connection that breaks its type's rule.</summary>
    public sealed class RuleProblem
    {
        public RuleProblem(ConnectionTypeId typeId, ConnectionId? connectionId, string description)
        {
            TypeId = typeId;
            ConnectionId = connectionId;
            Description = description;
        }

        public ConnectionTypeId TypeId { get; }

        /// <summary>The offending connection, or null when the problem is the rule text itself.</summary>
        public ConnectionId? ConnectionId { get; }

        public string Description { get; }
    }
}
