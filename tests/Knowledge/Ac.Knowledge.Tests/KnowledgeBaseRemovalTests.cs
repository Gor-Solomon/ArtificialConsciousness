using System;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Constants;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Exceptions;
using Ac.Knowledge.Samples;
using Xunit;

namespace Ac.Knowledge.Tests
{
    /// <summary>
    /// Deleting entities. Like the 2019 services, anything that still has dependants is refused rather than
    /// deleted in cascade.
    /// </summary>
    public class KnowledgeBaseRemovalTests
    {
        [Fact]
        public void An_empty_graph_can_be_removed()
        {
            KnowledgeBase kb = KnowledgeBase.CreateWithBuiltInAttributes();
            Graph graph = kb.AddGraph("Empty", null, isAbstract: false);

            kb.RemoveGraph(graph.Id);

            Assert.Null(kb.FindGraph("Empty"));
        }

        [Fact]
        public void A_graph_with_nodes_cannot_be_removed()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph graph = builder.AddGraph("Human");

            AssertRejected(DomainError.GraphNotEmpty, () => builder.KnowledgeBase.RemoveGraph(graph.Id));
        }

        [Fact]
        public void A_node_with_connections_cannot_be_removed()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph graph = builder.AddGraph("Human");
            Connection ears = builder.AddProperty(graph, "Ears", "2");

            AssertRejected(DomainError.NodeHasConnections, () => builder.KnowledgeBase.RemoveNode(ears.NodeBId));
        }

        [Fact]
        public void Removing_an_entry_node_leaves_its_graph_without_one()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph graph = builder.AddGraph("Lonely");

            builder.KnowledgeBase.RemoveNode(graph.EntryNodeId!.Value);

            Assert.Null(builder.KnowledgeBase.GetGraph(graph.Id).EntryNodeId);
            builder.KnowledgeBase.RemoveGraph(graph.Id);
        }

        [Fact]
        public void A_connection_can_be_removed_and_its_nodes_then_follow()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph graph = builder.AddGraph("Human");
            Connection ears = builder.AddProperty(graph, "Ears", "2");

            builder.KnowledgeBase.RemoveConnection(ears.Id);
            builder.KnowledgeBase.RemoveNode(ears.NodeBId);

            Assert.Empty(builder.KnowledgeBase.GetConnectionsOfNode(graph.EntryNodeId!.Value));
        }

        [Fact]
        public void An_overridden_connection_cannot_be_removed()
        {
            HumanVanGogh sample = HumanVanGogh.Build();

            AssertRejected(DomainError.ConnectionIsOverridden, () => sample.KnowledgeBase.RemoveConnection(sample.HumanEars.Id));
        }

        [Fact]
        public void An_IS_A_link_that_overrides_depend_on_cannot_be_removed()
        {
            HumanVanGogh sample = HumanVanGogh.Build();

            AssertRejected(DomainError.InheritanceInUse, () => sample.KnowledgeBase.RemoveConnection(sample.VanGoghIsAHuman.Id));
            Assert.Single(sample.KnowledgeBase.GetAncestors(sample.VanGogh.Id));
        }

        [Fact]
        public void An_IS_A_link_can_be_removed_once_its_overrides_are_gone()
        {
            HumanVanGogh sample = HumanVanGogh.Build();
            KnowledgeBase kb = sample.KnowledgeBase;

            kb.RemoveConnection(sample.VanGoghEars.Id);
            kb.RemoveConnection(sample.VanGoghProfession.Id);
            kb.RemoveConnection(sample.VanGoghIsAHuman.Id);

            Assert.Empty(kb.GetAncestors(sample.VanGogh.Id));
        }

        [Fact]
        public void A_connection_type_in_use_cannot_be_removed()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph graph = builder.AddGraph("Human");
            builder.AddProperty(graph, "Ears", "2");

            AssertRejected(DomainError.ConnectionTypeInUse, () => builder.KnowledgeBase.RemoveConnectionType(builder.HaveA.Id));
        }

        [Fact]
        public void Attributes_in_use_and_built_in_attributes_cannot_be_removed()
        {
            KnowledgeBase kb = KnowledgeBase.CreateWithBuiltInAttributes();
            AttributeDescription friend = kb.AddAttribute("Friend", null);
            Graph graph = kb.AddGraph("Human", null, isAbstract: false);
            kb.AddNode(graph.Id, "Alice", null, friend.Id);
            AttributeDescription unused = kb.AddAttribute("Unused", null);

            AssertRejected(DomainError.AttributeInUse, () => kb.RemoveAttribute(friend.Id));
            AssertRejected(DomainError.BuiltInAttributeReadOnly, () => kb.RemoveAttribute(BuiltInAttributes.Abstract));
            kb.RemoveAttribute(unused.Id);
            Assert.Null(kb.FindAttribute("Unused"));
        }

        private static void AssertRejected(DomainError expected, Action action)
        {
            DomainException exception = Assert.Throws<DomainException>(action);
            Assert.Equal(expected, exception.Error);
        }
    }
}
