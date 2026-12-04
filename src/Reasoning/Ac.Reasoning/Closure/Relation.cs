using System.Collections.Generic;
using Ac.Knowledge.ValueObjects;

namespace Ac.Reasoning.Closure
{
    /// <summary>
    /// "From R To" for one connection type, stored or derived. Derived relations are computed on demand and never
    /// saved; <see cref="Sources"/> lists the stored connections they rest on, in path order.
    /// </summary>
    public sealed class Relation
    {
        public Relation(
            NodeId from,
            NodeId to,
            ConnectionTypeId typeId,
            Weight weight,
            RelationOrigin origin,
            IReadOnlyList<ConnectionId> sources)
        {
            From = from;
            To = to;
            TypeId = typeId;
            Weight = weight;
            Origin = origin;
            Sources = sources;
        }

        public NodeId From { get; }

        public NodeId To { get; }

        public ConnectionTypeId TypeId { get; }

        public Weight Weight { get; }

        public RelationOrigin Origin { get; }

        public IReadOnlyList<ConnectionId> Sources { get; }
    }
}
