using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;

namespace Ac.Knowledge.Samples
{
    /// <summary>
    /// Builds small hand-made knowledge bases in a few lines. Every graph gets an entry node of the
    /// same name, and the connection types IS A, Have A and None are registered up front.
    /// </summary>
    public sealed class KnowledgeBaseBuilder
    {
        public KnowledgeBaseBuilder()
        {
            KnowledgeBase = KnowledgeBase.CreateWithBuiltInAttributes();
            IsA = KnowledgeBase.AddConnectionType(ConnectionType.IsAName, null);
            HaveA = KnowledgeBase.AddConnectionType("Have A", null);
            None = KnowledgeBase.AddConnectionType(ConnectionType.NoneName, null);
        }

        public KnowledgeBase KnowledgeBase { get; }

        public ConnectionType IsA { get; }

        public ConnectionType HaveA { get; }

        public ConnectionType None { get; }

        /// <summary>A direction that does not exist (typed None, ADR 0002).</summary>
        public Direction Absent
        {
            get { return new Direction(None.Id, Weight.Zero); }
        }

        public static Direction Forward(ConnectionType type, decimal weight)
        {
            return new Direction(type.Id, new Weight(weight));
        }

        public static Direction Forward(ConnectionType type)
        {
            return new Direction(type.Id, Weight.Full);
        }

        /// <summary>Adds a graph together with an entry node of the same name.</summary>
        public Graph AddGraph(string name)
        {
            Graph graph = KnowledgeBase.AddGraph(name, null, isAbstract: false);
            Node entryNode = KnowledgeBase.AddNode(graph.Id, name, null);
            return KnowledgeBase.SetEntryNode(graph.Id, entryNode.Id);
        }

        /// <summary>Adds "<paramref name="child"/> IS A <paramref name="parent"/>".</summary>
        public Connection AddInheritance(Graph child, Graph parent)
        {
            return KnowledgeBase.AddConnection(
                child.EntryNodeId!.Value,
                parent.EntryNodeId!.Value,
                Forward(IsA),
                Absent,
                child.Id,
                null);
        }

        /// <summary>Adds "<paramref name="owner"/> Have A <paramref name="name"/> = <paramref name="value"/>".</summary>
        public Connection AddProperty(Graph owner, string name, string? value)
        {
            return AddProperty(owner, name, value, null);
        }

        /// <summary>Adds a property that overrides an inherited connection.</summary>
        public Connection AddProperty(Graph owner, string name, string? value, ConnectionId? overridesId)
        {
            Node node = KnowledgeBase.AddNode(owner.Id, name, value);
            return KnowledgeBase.AddConnection(owner.EntryNodeId!.Value, node.Id, Forward(HaveA), Absent, owner.Id, overridesId);
        }
    }
}
