using System.Collections.Generic;
using Ac.Knowledge.ValueObjects;

namespace Ac.Knowledge.Entities
{
    /// <summary>An atomic datum owned by exactly one graph. <see cref="Data"/> holds its value, if any.</summary>
    public sealed class Node
    {
        public Node(NodeId id, string name, GraphId graphId, string? data, IReadOnlySet<AttributeId> attributeIds)
        {
            Id = id;
            Name = name;
            GraphId = graphId;
            Data = data;
            AttributeIds = attributeIds;
        }

        public NodeId Id { get; }

        public string Name { get; }

        public GraphId GraphId { get; }

        public string? Data { get; }

        public IReadOnlySet<AttributeId> AttributeIds { get; }

        /// <summary>Returns a copy of this node with new name, data and attributes; its graph is kept.</summary>
        public Node WithDetails(string name, string? data, IReadOnlySet<AttributeId> attributeIds)
        {
            return new Node(Id, name, GraphId, data, attributeIds);
        }
    }
}
