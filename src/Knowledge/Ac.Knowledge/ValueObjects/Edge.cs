using Ac.Knowledge.Entities;

namespace Ac.Knowledge.ValueObjects
{
    /// <summary>A connection read in one direction, as traversal sees it.</summary>
    public sealed class Edge
    {
        public Edge(Connection connection, NodeId fromNodeId, NodeId toNodeId, ConnectionType type, Weight weight)
        {
            Connection = connection;
            FromNodeId = fromNodeId;
            ToNodeId = toNodeId;
            Type = type;
            Weight = weight;
        }

        public Connection Connection { get; }

        public NodeId FromNodeId { get; }

        public NodeId ToNodeId { get; }

        public ConnectionType Type { get; }

        public Weight Weight { get; }
    }
}
