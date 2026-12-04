using System.Collections.Generic;
using Ac.Knowledge.ValueObjects;
using Ac.Reasoning.Answers;
using Ac.Reasoning.Closure;

namespace Ac.Reasoning.Services
{
    /// <summary>Deterministic queries over a knowledge base.</summary>
    public interface IReasoner
    {
        /// <summary>Does <paramref name="subjectId"/> IS A <paramref name="targetId"/>, directly or transitively?</summary>
        IsAAnswer IsA(GraphId subjectId, GraphId targetId);

        /// <summary>Resolves a property of a graph, following inheritance and overrides (ADR 0003).</summary>
        PropertyAnswer GetProperty(GraphId subjectId, string propertyName);

        /// <summary>
        /// The node a graph is connected to by a connection type, for example the Mother of Theo: the target of
        /// Theo's "Mother" connection, following inheritance and overrides. Used by rules (ADR 0004: <c>x.N</c>).
        /// </summary>
        PropertyAnswer GetRelated(GraphId subjectId, string connectionTypeName);

        /// <summary>
        /// Does <paramref name="fromId"/> stand in relation <paramref name="typeId"/> to <paramref name="toId"/>, stored
        /// or derived from the type's Symmetric, Transitive and Reflexive attributes (ADR 0007)?
        /// </summary>
        RelationAnswer Relates(NodeId fromId, ConnectionTypeId typeId, NodeId toId);

        /// <summary>Every stored and derived relation of a connection type. Derived ones are never stored.</summary>
        IReadOnlyList<Relation> GetClosure(ConnectionTypeId typeId);
    }
}
