using System;
using System.Linq;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Constants;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Exceptions;
using Ac.Knowledge.Samples;
using Ac.Knowledge.ValueObjects;
using Xunit;

namespace Ac.Knowledge.Tests
{
    /// <summary>Editing every kind of entity, as the five 2019 screens do.</summary>
    public class KnowledgeBaseEditingTests
    {
        [Fact]
        public void Graph_details_can_be_edited_and_the_entry_node_is_kept()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph graph = builder.AddGraph("Human");

            Graph updated = builder.KnowledgeBase.UpdateGraph(graph.Id, "Person", "A human being", isAbstract: true);

            Assert.Equal("Person", updated.Name);
            Assert.Equal("A human being", updated.Description);
            Assert.True(updated.IsAbstract);
            Assert.Equal(graph.EntryNodeId, updated.EntryNodeId);
            Assert.Same(updated, builder.KnowledgeBase.GetGraph(graph.Id));
        }

        [Fact]
        public void Graph_cannot_take_another_graphs_name_but_can_keep_its_own()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph human = builder.AddGraph("Human");
            builder.AddGraph("Animal");

            builder.KnowledgeBase.UpdateGraph(human.Id, "HUMAN", null, isAbstract: false);
            AssertRejected(DomainError.DuplicateName, () => builder.KnowledgeBase.UpdateGraph(human.Id, "animal", null, isAbstract: false));
        }

        [Fact]
        public void Node_name_data_and_attributes_can_be_edited()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph graph = builder.AddGraph("Human");
            Node ears = builder.KnowledgeBase.AddNode(graph.Id, "Ears", "2");

            Node updated = builder.KnowledgeBase.UpdateNode(ears.Id, "Ear", "1", new[] { BuiltInAttributes.Instance });

            Assert.Equal("Ear", updated.Name);
            Assert.Equal("1", updated.Data);
            Assert.Contains(BuiltInAttributes.Instance, updated.AttributeIds);
            Assert.Equal(graph.Id, updated.GraphId);
            AssertRejected(DomainError.UnknownAttribute, () => builder.KnowledgeBase.UpdateNode(ears.Id, "Ear", null, new[] { new AttributeId(77) }));
        }

        [Fact]
        public void Connection_type_can_be_renamed_while_in_use()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph graph = builder.AddGraph("Human");
            builder.AddProperty(graph, "Ears", "2");

            ConnectionType updated = builder.KnowledgeBase.UpdateConnectionType(builder.HaveA.Id, "Has", "rule", new[] { BuiltInAttributes.Transitive });

            Assert.Equal("Has", updated.Name);
            Assert.Equal("rule", updated.Rule);
            Assert.True(updated.HasAttribute(BuiltInAttributes.Transitive));
        }

        [Fact]
        public void A_used_connection_type_cannot_turn_into_IS_A_or_None()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph graph = builder.AddGraph("Human");
            builder.AddProperty(graph, "Ears", "2");
            builder.KnowledgeBase.RemoveConnectionType(builder.IsA.Id);

            AssertRejected(DomainError.ConnectionTypeInUse, () => builder.KnowledgeBase.UpdateConnectionType(builder.HaveA.Id, ConnectionType.IsAName, null, Array.Empty<AttributeId>()));
        }

        [Fact]
        public void User_attributes_can_be_added_and_edited_but_built_ins_cannot()
        {
            KnowledgeBase kb = KnowledgeBase.CreateWithBuiltInAttributes();

            AttributeDescription friend = kb.AddAttribute("Friend", null);
            AttributeDescription renamed = kb.UpdateAttribute(friend.Id, "Ally", "On our side");

            Assert.Equal(13, friend.Id.Value);
            Assert.Equal("Ally", renamed.Name);
            AssertRejected(DomainError.BuiltInAttributeReadOnly, () => kb.UpdateAttribute(BuiltInAttributes.Transitive, "Chain", null));
            AssertRejected(DomainError.DuplicateName, () => kb.AddAttribute("symmetric", null));
        }

        [Fact]
        public void Connection_can_be_changed_and_keeps_its_id()
        {
            HumanVanGogh sample = HumanVanGogh.Build();
            KnowledgeBase kb = sample.KnowledgeBase;
            Connection ears = sample.VanGoghEars;

            Connection updated = kb.UpdateConnection(
                ears.Id,
                ears.NodeAId,
                ears.NodeBId,
                new Direction(ears.AToB.TypeId, new Weight(60)),
                ears.BToA,
                ears.GraphId,
                ears.OverridesId);

            Assert.Equal(ears.Id, updated.Id);
            Assert.Equal(60m, kb.GetConnection(ears.Id).AToB.Weight.Value);
        }

        [Fact]
        public void An_invalid_connection_change_leaves_the_old_version_in_place()
        {
            HumanVanGogh sample = HumanVanGogh.Build();
            KnowledgeBase kb = sample.KnowledgeBase;
            Connection ears = sample.VanGoghEars;

            // Pointing the override at Van Gogh's own connection is not allowed.
            AssertRejected(
                DomainError.OverrideTargetNotInAncestor,
                () => kb.UpdateConnection(ears.Id, ears.NodeAId, ears.NodeBId, ears.AToB, ears.BToA, ears.GraphId, sample.VanGoghProfession.Id));

            Assert.Same(ears, kb.GetConnection(ears.Id));
            Assert.Contains(kb.GetConnectionsOfNode(ears.NodeAId), c => c.Id == ears.Id);
        }

        [Fact]
        public void Re_pointing_an_IS_A_link_that_overrides_depend_on_is_refused()
        {
            HumanVanGogh sample = HumanVanGogh.Build();
            KnowledgeBase kb = sample.KnowledgeBase;
            Graph animal = kb.AddGraph("Animal", null, isAbstract: true);
            Node animalNode = kb.AddNode(animal.Id, "Animal", null);
            kb.SetEntryNode(animal.Id, animalNode.Id);
            Connection isA = sample.VanGoghIsAHuman;

            // Van Gogh's ear and profession overrides need Human as an ancestor.
            AssertRejected(
                DomainError.OverrideTargetNotInAncestor,
                () => kb.UpdateConnection(isA.Id, isA.NodeAId, animalNode.Id, isA.AToB, isA.BToA, isA.GraphId, null));

            Assert.Equal("Human", kb.GetAncestors(sample.VanGogh.Id).Single().Graph.Name);
        }

        [Fact]
        public void Text_longer_than_the_2019_columns_is_refused()
        {
            KnowledgeBase kb = KnowledgeBase.CreateWithBuiltInAttributes();
            Graph graph = kb.AddGraph("Human", null, isAbstract: false);

            AssertRejected(DomainError.TextTooLong, () => kb.AddGraph(new string('x', SchemaLimits.NameLength + 1), null, isAbstract: false));
            AssertRejected(DomainError.TextTooLong, () => kb.UpdateGraph(graph.Id, "Human", new string('x', SchemaLimits.DescriptionLength + 1), isAbstract: false));
            AssertRejected(DomainError.TextTooLong, () => kb.AddConnectionType("Long rule", new string('x', SchemaLimits.RuleLength + 1)));
            kb.AddGraph(new string('x', SchemaLimits.NameLength), null, isAbstract: false);
        }

        private static void AssertRejected(DomainError expected, Action action)
        {
            DomainException exception = Assert.Throws<DomainException>(action);
            Assert.Equal(expected, exception.Error);
        }
    }
}
