using Ac.Knowledge.ValueObjects;

namespace Ac.Knowledge.Entities
{
    /// <summary>
    /// One entity or concept: a set of nodes and connections, represented by its entry node (thesis ch. 5, section 6.1).
    /// </summary>
    /// <remarks>The persisted column for <see cref="EntryNodeId"/> is <c>EnteryNodeId</c> (2019 spelling, kept in the schema).</remarks>
    public sealed class Graph
    {
        public Graph(GraphId id, string name, string? description, bool isAbstract, NodeId? entryNodeId)
        {
            Id = id;
            Name = name;
            Description = description;
            IsAbstract = isAbstract;
            EntryNodeId = entryNodeId;
        }

        public GraphId Id { get; }

        public string Name { get; }

        public string? Description { get; }

        public bool IsAbstract { get; }

        public NodeId? EntryNodeId { get; }

        /// <summary>Returns a copy of this graph with the given entry node. Graphs are immutable.</summary>
        public Graph WithEntryNode(NodeId entryNodeId)
        {
            return new Graph(Id, Name, Description, IsAbstract, entryNodeId);
        }

        /// <summary>Returns a copy of this graph with no entry node.</summary>
        public Graph WithoutEntryNode()
        {
            return new Graph(Id, Name, Description, IsAbstract, null);
        }

        /// <summary>Returns a copy of this graph with new descriptive fields; the entry node is kept.</summary>
        public Graph WithDetails(string name, string? description, bool isAbstract)
        {
            return new Graph(Id, name, description, isAbstract, EntryNodeId);
        }
    }
}
