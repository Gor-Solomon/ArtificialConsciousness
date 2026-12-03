using Ac.Knowledge.ValueObjects;

namespace Ac.Knowledge.Entities
{
    /// <summary>
    /// A full-duplex connection between two nodes: one type and weight per direction (ADR 0002).
    /// <see cref="OverridesId"/> replaces an inherited connection of an ancestor graph (ADR 0003).
    /// </summary>
    /// <remarks>The persisted column for <see cref="OverridesId"/> is <c>OverwritesId</c>.</remarks>
    public sealed class Connection
    {
        public Connection(
            ConnectionId id,
            NodeId nodeAId,
            NodeId nodeBId,
            Direction aToB,
            Direction bToA,
            ConnectionId? overridesId,
            GraphId? graphId)
        {
            Id = id;
            NodeAId = nodeAId;
            NodeBId = nodeBId;
            AToB = aToB;
            BToA = bToA;
            OverridesId = overridesId;
            GraphId = graphId;
        }

        public ConnectionId Id { get; }

        public NodeId NodeAId { get; }

        public NodeId NodeBId { get; }

        public Direction AToB { get; }

        public Direction BToA { get; }

        public ConnectionId? OverridesId { get; }

        public GraphId? GraphId { get; }
    }
}
