using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;

namespace Ac.Desktop.ViewModels.Editors
{
    /// <summary>The texts the screens use for nodes and connections. Node names repeat across graphs, so the graph is shown too.</summary>
    public static class KnowledgeLabels
    {
        /// <summary>For example "Ears (Human)".</summary>
        public static string Node(KnowledgeBase knowledgeBase, NodeId nodeId)
        {
            Node node = knowledgeBase.GetNode(nodeId);
            return node.Name + " (" + knowledgeBase.GetGraph(node.GraphId).Name + ")";
        }

        /// <summary>For example "IS A 100".</summary>
        public static string Direction(KnowledgeBase knowledgeBase, Direction direction)
        {
            return knowledgeBase.GetConnectionType(direction.TypeId).Name + " " + direction.Weight;
        }

        /// <summary>For example "Van Gogh IS A Human", read in the A to B direction.</summary>
        public static string Connection(KnowledgeBase knowledgeBase, Connection connection)
        {
            return knowledgeBase.GetNode(connection.NodeAId).Name
                + " " + knowledgeBase.GetConnectionType(connection.AToB.TypeId).Name
                + " " + knowledgeBase.GetNode(connection.NodeBId).Name;
        }

        public static ConnectionSummary Summary(KnowledgeBase knowledgeBase, Connection connection)
        {
            return new ConnectionSummary(
                connection.Id.Value,
                Node(knowledgeBase, connection.NodeAId),
                Direction(knowledgeBase, connection.AToB),
                Direction(knowledgeBase, connection.BToA),
                Node(knowledgeBase, connection.NodeBId));
        }

        /// <summary>Empty or blank text is stored as no text.</summary>
        public static string? OrNull(string? text)
        {
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }
    }
}
