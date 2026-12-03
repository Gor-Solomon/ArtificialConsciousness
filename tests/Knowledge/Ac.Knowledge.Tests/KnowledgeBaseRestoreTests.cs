using System;
using System.Collections.Generic;
using System.Linq;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Exceptions;
using Ac.Knowledge.Samples;
using Ac.Knowledge.ValueObjects;
using Xunit;

namespace Ac.Knowledge.Tests
{
    /// <summary>Rebuilding a knowledge base from stored rows, as persistence will do.</summary>
    public class KnowledgeBaseRestoreTests
    {
        [Fact]
        public void Restoring_the_sample_reproduces_it_with_the_same_ids()
        {
            KnowledgeBase original = HumanVanGogh.Build().KnowledgeBase;

            KnowledgeBase restored = RestoreFrom(original, reverseOrder: false);

            Assert.Equal(Snapshot(original), Snapshot(restored));
        }

        [Fact]
        public void Row_order_does_not_matter()
        {
            KnowledgeBase original = HumanVanGogh.Build().KnowledgeBase;

            // Overrides now come before the connections they replace, and IS A comes last.
            KnowledgeBase restored = RestoreFrom(original, reverseOrder: true);

            Assert.Equal(Snapshot(original), Snapshot(restored));
        }

        [Fact]
        public void New_ids_continue_after_the_highest_restored_id()
        {
            KnowledgeBase restored = RestoreFrom(HumanVanGogh.Build().KnowledgeBase, reverseOrder: false);

            Graph graph = restored.AddGraph("Painter", null, isAbstract: false);
            Node node = restored.AddNode(graph.Id, "Painter", null);

            Assert.Equal(3, graph.Id.Value);
            Assert.Equal(10, node.Id.Value);
        }

        [Fact]
        public void Stored_data_that_breaks_a_rule_is_reported_not_loaded()
        {
            KnowledgeBase original = HumanVanGogh.Build().KnowledgeBase;
            List<Connection> connections = original.Connections.ToList();
            Connection ears = connections.Single(c => c.Id.Value == 7);

            // The 2019 thesis error: Van Gogh's ear override pointed at its own graph.
            connections[connections.IndexOf(ears)] = new Connection(ears.Id, ears.NodeAId, ears.NodeBId, ears.AToB, ears.BToA, new ConnectionId(8), ears.GraphId);

            DomainException exception = Assert.Throws<DomainException>(() => KnowledgeBase.Restore(
                original.Attributes, original.ConnectionTypes, original.Graphs, original.Nodes, connections));

            Assert.Equal(DomainError.OverrideTargetNotInAncestor, exception.Error);
        }

        [Fact]
        public void Duplicate_ids_are_reported()
        {
            KnowledgeBase original = HumanVanGogh.Build().KnowledgeBase;
            List<Graph> graphs = original.Graphs.ToList();
            graphs.Add(new Graph(graphs[0].Id, "Copy", null, false, null));

            DomainException exception = Assert.Throws<DomainException>(() => KnowledgeBase.Restore(
                original.Attributes, original.ConnectionTypes, graphs, original.Nodes, original.Connections));

            Assert.Equal(DomainError.DuplicateId, exception.Error);
        }

        private static KnowledgeBase RestoreFrom(KnowledgeBase source, bool reverseOrder)
        {
            IEnumerable<Connection> connections = reverseOrder ? source.Connections.Reverse() : source.Connections;
            IEnumerable<Graph> graphs = reverseOrder ? source.Graphs.Reverse() : source.Graphs;
            IEnumerable<Node> nodes = reverseOrder ? source.Nodes.Reverse() : source.Nodes;
            return KnowledgeBase.Restore(source.Attributes, source.ConnectionTypes, graphs, nodes, connections);
        }

        /// <summary>A comparable text form of everything in a knowledge base.</summary>
        private static List<string> Snapshot(KnowledgeBase kb)
        {
            List<string> lines = new List<string>();
            lines.AddRange(kb.Attributes.Select(a => "A " + a.Id + " " + a.Name));
            lines.AddRange(kb.ConnectionTypes.Select(t => "T " + t.Id + " " + t.Name + " " + string.Join(",", t.AttributeIds.OrderBy(i => i.Value))));
            lines.AddRange(kb.Graphs.Select(g => "G " + g.Id + " " + g.Name + " " + g.EntryNodeId + " " + g.IsAbstract));
            lines.AddRange(kb.Nodes.Select(n => "N " + n.Id + " " + n.Name + " " + n.GraphId + " " + n.Data));
            lines.AddRange(kb.Connections.Select(c => "C " + c.Id + " " + c.NodeAId + ">" + c.NodeBId + " " + c.AToB.TypeId + "/" + c.AToB.Weight + " " + c.BToA.TypeId + " " + c.OverridesId + " " + c.GraphId));
            lines.Sort(StringComparer.Ordinal);
            return lines;
        }
    }
}
