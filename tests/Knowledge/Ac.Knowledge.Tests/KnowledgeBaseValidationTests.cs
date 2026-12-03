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
    /// <summary>Every invariant of the <see cref="KnowledgeBase"/> aggregate, one test each.</summary>
    public class KnowledgeBaseValidationTests
    {
        [Fact]
        public void Built_in_attribute_ids_match_the_2019_contract()
        {
            KnowledgeBase knowledgeBase = KnowledgeBase.CreateWithBuiltInAttributes();

            Dictionary<string, int> ids = knowledgeBase.Attributes.ToDictionary(a => a.Name, a => a.Id.Value);

            Assert.Equal(1, ids["Transitive"]);
            Assert.Equal(2, ids["Symmetric"]);
            Assert.Equal(3, ids["Reflexive"]);
            Assert.Equal(4, ids["Abstract"]);
            Assert.Equal(5, ids["Instance"]);
            Assert.Equal(12, ids["Entry node"]);
        }

        [Fact]
        public void Second_IS_A_parent_is_rejected()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph child = builder.AddGraph("Child");
            builder.AddInheritance(child, builder.AddGraph("Mother"));
            Graph father = builder.AddGraph("Father");

            AssertRejected(DomainError.SecondInheritanceParent, () => builder.AddInheritance(child, father));
        }

        [Fact]
        public void IS_A_cycle_is_rejected()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph a = builder.AddGraph("A");
            Graph b = builder.AddGraph("B");
            Graph c = builder.AddGraph("C");
            builder.AddInheritance(a, b);
            builder.AddInheritance(b, c);

            AssertRejected(DomainError.InheritanceCycle, () => builder.AddInheritance(c, a));
        }

        [Fact]
        public void IS_A_to_self_is_rejected()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph a = builder.AddGraph("A");

            AssertRejected(DomainError.InheritanceCycle, () => builder.AddInheritance(a, a));
        }

        [Fact]
        public void IS_A_must_target_an_entry_node()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph a = builder.AddGraph("A");
            Graph b = builder.AddGraph("B");
            Node inner = builder.KnowledgeBase.AddNode(b.Id, "Inner", null);

            AssertRejected(
                DomainError.InheritanceTargetNotEntryNode,
                () => builder.KnowledgeBase.AddConnection(a.EntryNodeId!.Value, inner.Id, KnowledgeBaseBuilder.Forward(builder.IsA), builder.Absent, a.Id, null));
        }

        [Fact]
        public void IS_A_must_start_at_an_entry_node()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph a = builder.AddGraph("A");
            Graph b = builder.AddGraph("B");
            Node inner = builder.KnowledgeBase.AddNode(a.Id, "Inner", null);

            AssertRejected(
                DomainError.InheritanceSourceNotEntryNode,
                () => builder.KnowledgeBase.AddConnection(inner.Id, b.EntryNodeId!.Value, KnowledgeBaseBuilder.Forward(builder.IsA), builder.Absent, a.Id, null));
        }

        [Fact]
        public void Override_must_point_into_an_ancestor_graph()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph human = builder.AddGraph("Human");
            Graph stranger = builder.AddGraph("Stranger");
            Graph vanGogh = builder.AddGraph("Van Gogh");
            builder.AddInheritance(vanGogh, human);
            Connection strangerEars = builder.AddProperty(stranger, "Ears", "3");

            AssertRejected(DomainError.OverrideTargetNotInAncestor, () => builder.AddProperty(vanGogh, "Ears", "1", strangerEars.Id));
        }

        [Fact]
        public void Override_cannot_point_into_own_graph()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph human = builder.AddGraph("Human");
            Connection ears = builder.AddProperty(human, "Ears", "2");

            AssertRejected(DomainError.OverrideTargetNotInAncestor, () => builder.AddProperty(human, "Ears", "3", ears.Id));
        }

        [Fact]
        public void Override_without_graph_is_rejected()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph human = builder.AddGraph("Human");
            Graph other = builder.AddGraph("Other");
            Connection ears = builder.AddProperty(human, "Ears", "2");

            AssertRejected(
                DomainError.OverrideWithoutGraph,
                () => builder.KnowledgeBase.AddConnection(other.EntryNodeId!.Value, human.EntryNodeId!.Value, KnowledgeBaseBuilder.Forward(builder.HaveA), builder.Absent, null, ears.Id));
        }

        [Fact]
        public void Same_connection_cannot_be_overridden_twice_in_one_graph()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph human = builder.AddGraph("Human");
            Graph vanGogh = builder.AddGraph("Van Gogh");
            builder.AddInheritance(vanGogh, human);
            Connection ears = builder.AddProperty(human, "Ears", "2");
            builder.AddProperty(vanGogh, "Ears", "1", ears.Id);

            AssertRejected(DomainError.DuplicateOverride, () => builder.AddProperty(vanGogh, "Ears", "0", ears.Id));
        }

        [Fact]
        public void Connection_needs_at_least_one_usable_direction()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph g = builder.AddGraph("G");
            Node n = builder.KnowledgeBase.AddNode(g.Id, "N", null);

            AssertRejected(
                DomainError.NoUsableDirection,
                () => builder.KnowledgeBase.AddConnection(g.EntryNodeId!.Value, n.Id, builder.Absent, builder.Absent, g.Id, null));
        }

        [Fact]
        public void Endpoint_outside_the_graph_must_be_an_entry_node()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph a = builder.AddGraph("A");
            Graph b = builder.AddGraph("B");
            Node innerB = builder.KnowledgeBase.AddNode(b.Id, "Inner", null);

            AssertRejected(
                DomainError.EndpointOutsideGraph,
                () => builder.KnowledgeBase.AddConnection(a.EntryNodeId!.Value, innerB.Id, KnowledgeBaseBuilder.Forward(builder.HaveA), builder.Absent, a.Id, null));

            // Linking to another graph through its entry node is allowed.
            builder.KnowledgeBase.AddConnection(a.EntryNodeId!.Value, b.EntryNodeId!.Value, KnowledgeBaseBuilder.Forward(builder.HaveA), builder.Absent, a.Id, null);
        }

        [Fact]
        public void Graphless_connection_must_join_entry_nodes()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph a = builder.AddGraph("A");
            Node inner = builder.KnowledgeBase.AddNode(a.Id, "Inner", null);

            AssertRejected(
                DomainError.EndpointOutsideGraph,
                () => builder.KnowledgeBase.AddConnection(a.EntryNodeId!.Value, inner.Id, KnowledgeBaseBuilder.Forward(builder.HaveA), builder.Absent, null, null));
        }

        [Fact]
        public void Entry_node_must_belong_to_the_graph()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph a = builder.AddGraph("A");
            Graph b = builder.KnowledgeBase.AddGraph("B", null, isAbstract: false);
            Node inA = builder.KnowledgeBase.AddNode(a.Id, "InA", null);

            AssertRejected(DomainError.EntryNodeNotInGraph, () => builder.KnowledgeBase.SetEntryNode(b.Id, inA.Id));
        }

        [Fact]
        public void Entry_node_can_change_while_nothing_depends_on_it()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph a = builder.AddGraph("A");
            Node other = builder.KnowledgeBase.AddNode(a.Id, "Other", null);

            Graph updated = builder.KnowledgeBase.SetEntryNode(a.Id, other.Id);

            Assert.Equal(other.Id, updated.EntryNodeId);
        }

        [Fact]
        public void Entry_node_cannot_change_while_an_IS_A_link_uses_it()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph human = builder.AddGraph("Human");
            Graph vanGogh = builder.AddGraph("Van Gogh");
            builder.AddInheritance(vanGogh, human);
            Node other = builder.KnowledgeBase.AddNode(human.Id, "Other", null);

            AssertRejected(DomainError.EntryNodeInUse, () => builder.KnowledgeBase.SetEntryNode(human.Id, other.Id));
        }

        [Fact]
        public void Names_of_graphs_and_types_are_unique_ignoring_case()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            builder.AddGraph("Human");

            AssertRejected(DomainError.DuplicateName, () => builder.KnowledgeBase.AddGraph("HUMAN", null, isAbstract: false));
            AssertRejected(DomainError.DuplicateName, () => builder.KnowledgeBase.AddConnectionType("have a", null));
        }

        [Fact]
        public void Unknown_ids_are_reported_specifically()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            KnowledgeBase kb = builder.KnowledgeBase;
            Graph g = builder.AddGraph("G");
            NodeId entry = g.EntryNodeId!.Value;

            AssertRejected(DomainError.UnknownGraph, () => kb.AddNode(new GraphId(999), "X", null));
            AssertRejected(DomainError.UnknownAttribute, () => kb.AddNode(g.Id, "X", null, new AttributeId(77)));
            AssertRejected(DomainError.UnknownNode, () => kb.AddConnection(entry, new NodeId(999), KnowledgeBaseBuilder.Forward(builder.HaveA), builder.Absent, g.Id, null));
            AssertRejected(DomainError.UnknownConnectionType, () => kb.AddConnection(entry, entry, new Direction(new ConnectionTypeId(999), Weight.Full), builder.Absent, g.Id, null));
            AssertRejected(DomainError.UnknownConnection, () => builder.AddProperty(g, "P", null, new ConnectionId(999)));
        }

        [Fact]
        public void A_rejected_connection_does_not_consume_an_id()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph g = builder.AddGraph("G");
            Node n = builder.KnowledgeBase.AddNode(g.Id, "N", null);

            Assert.Throws<DomainException>(() => builder.KnowledgeBase.AddConnection(g.EntryNodeId!.Value, n.Id, builder.Absent, builder.Absent, g.Id, null));
            Connection connection = builder.KnowledgeBase.AddConnection(g.EntryNodeId!.Value, n.Id, KnowledgeBaseBuilder.Forward(builder.HaveA), builder.Absent, g.Id, null);

            Assert.Equal(1, connection.Id.Value);
        }

        [Fact]
        public void None_direction_is_not_traversable()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph g = builder.AddGraph("G");
            Connection property = builder.AddProperty(g, "P", null);

            Assert.Single(builder.KnowledgeBase.GetOutgoingEdges(g.EntryNodeId!.Value));
            Assert.Empty(builder.KnowledgeBase.GetOutgoingEdges(property.NodeBId));
        }

        private static void AssertRejected(DomainError expected, Action action)
        {
            DomainException exception = Assert.Throws<DomainException>(action);
            Assert.Equal(expected, exception.Error);
        }
    }
}
