using System.Collections.Generic;
using System.Linq;
using Ac.Knowledge.Constants;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Samples;
using Ac.Knowledge.ValueObjects;
using Ac.Reasoning.Answers;
using Ac.Reasoning.Closure;
using Ac.Reasoning.Derivations;
using Ac.Reasoning.Services;
using Xunit;

namespace Ac.Reasoning.Tests
{
    /// <summary>Milestone task 3.3 and 3.4: relations derived from Symmetric, Transitive and Reflexive (ADR 0007).</summary>
    public class ClosureTests
    {
        private readonly KnowledgeBaseBuilder _builder = new KnowledgeBaseBuilder();
        private readonly Graph _family;

        public ClosureTests()
        {
            _family = _builder.AddGraph("Family");
        }

        [Fact]
        public void Symmetric_type_gives_the_reverse_relation()
        {
            ConnectionType brother = AddType("Is Brother", BuiltInAttributes.Symmetric);
            Node theo = AddNode("Theo");
            Node vincent = AddNode("Vincent");
            Connection stored = Connect(theo, vincent, brother, 100);

            RelationAnswer answer = Reasoner().Relates(vincent.Id, brother.Id, theo.Id);

            Assert.True(answer.Holds);
            Assert.Equal(RelationOrigin.Symmetric, answer.Relation!.Origin);
            Assert.Equal(new[] { stored.Id }, answer.Relation.Sources);
            Assert.Equal(StepKind.Reversed, Assert.Single(answer.Derivation).Kind);
        }

        [Fact]
        public void Transitive_chain_gives_the_end_to_end_relation_with_its_sources_in_order()
        {
            ConnectionType olderThan = AddType("Older Than", BuiltInAttributes.Transitive);
            Node a = AddNode("A");
            Node b = AddNode("B");
            Node c = AddNode("C");
            Connection first = Connect(a, b, olderThan, 100);
            Connection second = Connect(b, c, olderThan, 100);

            RelationAnswer answer = Reasoner().Relates(a.Id, olderThan.Id, c.Id);

            Assert.True(answer.Holds);
            Assert.Equal(RelationOrigin.Transitive, answer.Relation!.Origin);
            Assert.Equal(new[] { first.Id, second.Id }, answer.Relation.Sources);
            Assert.Equal(new[] { StepKind.Supplies, StepKind.Supplies }, answer.Derivation.Select(s => s.Kind));
        }

        [Fact]
        public void A_type_without_attributes_derives_nothing()
        {
            ConnectionType likes = AddType("Likes");
            Node a = AddNode("A");
            Node b = AddNode("B");
            Node c = AddNode("C");
            Connect(a, b, likes, 100);
            Connect(b, c, likes, 100);

            Reasoner reasoner = Reasoner();

            Assert.All(reasoner.GetClosure(likes.Id), r => Assert.Equal(RelationOrigin.Stored, r.Origin));
            Assert.Equal(2, reasoner.GetClosure(likes.Id).Count);
            Assert.False(reasoner.Relates(b.Id, likes.Id, a.Id).Holds);
            Assert.False(reasoner.Relates(a.Id, likes.Id, c.Id).Holds);
        }

        [Fact]
        public void Transitivity_never_relates_a_node_to_itself()
        {
            ConnectionType brother = AddType("Is Brother", BuiltInAttributes.Symmetric, BuiltInAttributes.Transitive);
            Node theo = AddNode("Theo");
            Node vincent = AddNode("Vincent");
            Connect(theo, vincent, brother, 100);

            Assert.False(Reasoner().Relates(theo.Id, brother.Id, theo.Id).Holds);
        }

        [Fact]
        public void Reflexive_type_relates_every_node_to_itself()
        {
            ConnectionType sameAs = AddType("Same As", BuiltInAttributes.Reflexive);
            Node a = AddNode("A");
            Node b = AddNode("B");
            Node untouched = AddNode("Untouched");
            Connect(a, b, sameAs, 100);

            Reasoner reasoner = Reasoner();
            IReadOnlyList<Relation> closure = reasoner.GetClosure(sameAs.Id);

            Assert.Equal(new[] { (a.Id, a.Id), (a.Id, b.Id), (b.Id, b.Id) }, closure.Select(r => (r.From, r.To)));
            Assert.True(reasoner.Relates(untouched.Id, sameAs.Id, untouched.Id).Holds);
            Assert.Empty(reasoner.Relates(untouched.Id, sameAs.Id, untouched.Id).Relation!.Sources);
        }

        [Fact]
        public void A_stored_relation_is_kept_even_when_a_chain_is_stronger()
        {
            ConnectionType trusts = AddType("Trusts", BuiltInAttributes.Transitive);
            Node a = AddNode("A");
            Node b = AddNode("B");
            Node c = AddNode("C");
            Connect(a, b, trusts, 100);
            Connect(b, c, trusts, 100);
            Connection direct = Connect(a, c, trusts, 10);

            Relation relation = Reasoner().Relates(a.Id, trusts.Id, c.Id).Relation!;

            Assert.Equal(RelationOrigin.Stored, relation.Origin);
            Assert.Equal(new[] { direct.Id }, relation.Sources);
            Assert.Equal(10m, relation.Weight.Value);
        }

        [Fact]
        public void The_strongest_chain_wins_and_a_tie_goes_to_the_shorter_one()
        {
            ConnectionType trusts = AddType("Trusts", BuiltInAttributes.Transitive);
            Node a = AddNode("A");
            Node b = AddNode("B");
            Node c = AddNode("C");
            Node d = AddNode("D");
            Node e = AddNode("E");
            Connect(a, b, trusts, 50);
            Connect(b, e, trusts, 50);   // A..E via B: 25
            Connection viaC1 = Connect(a, c, trusts, 90);
            Connection viaC2 = Connect(c, e, trusts, 90);   // A..E via C: 81
            Connect(a, d, trusts, 100);
            Connect(d, c, trusts, 90);   // A..C via D: 90, the same as stored A..C, which is stored anyway

            Relation relation = Reasoner().Relates(a.Id, trusts.Id, e.Id).Relation!;

            Assert.Equal(81m, relation.Weight.Value);
            Assert.Equal(new[] { viaC1.Id, viaC2.Id }, relation.Sources);
        }

        [Theory]
        [InlineData(new[] { 80.0, 50.0 }, 40.0)]
        [InlineData(new[] { 100.0, 100.0 }, 100.0)]
        [InlineData(new[] { 90.0, 90.0, 90.0 }, 72.9)]
        public void Chain_weight_is_the_product_scaled_to_100(double[] weights, double expected)
        {
            ConnectionType partOf = AddType("Part Of", BuiltInAttributes.Transitive);
            List<Node> nodes = new List<Node> { AddNode("N0") };
            foreach (double weight in weights)
            {
                Node next = AddNode("N" + nodes.Count);
                Connect(nodes[^1], next, partOf, (decimal)weight);
                nodes.Add(next);
            }

            Relation relation = Reasoner().Relates(nodes[0].Id, partOf.Id, nodes[^1].Id).Relation!;

            Assert.Equal((decimal)expected, relation.Weight.Value);
            Assert.Equal(weights.Length, relation.Sources.Count);
        }

        [Fact]
        public void Derived_relations_are_never_stored()
        {
            ConnectionType brother = AddType("Is Brother", BuiltInAttributes.Symmetric, BuiltInAttributes.Transitive);
            Node a = AddNode("A");
            Node b = AddNode("B");
            Node c = AddNode("C");
            Connect(a, b, brother, 100);
            Connect(b, c, brother, 100);
            int before = _builder.KnowledgeBase.Connections.Count;

            Assert.Equal(6, Reasoner().GetClosure(brother.Id).Count);
            Assert.Equal(before, _builder.KnowledgeBase.Connections.Count);
        }

        private Reasoner Reasoner()
        {
            return new Reasoner(_builder.KnowledgeBase);
        }

        private ConnectionType AddType(string name, params AttributeId[] attributes)
        {
            return _builder.KnowledgeBase.AddConnectionType(name, null, attributes);
        }

        private Node AddNode(string name)
        {
            return _builder.KnowledgeBase.AddNode(_family.Id, name, null);
        }

        private Connection Connect(Node from, Node to, ConnectionType type, decimal weight)
        {
            return _builder.KnowledgeBase.AddConnection(from.Id, to.Id, KnowledgeBaseBuilder.Forward(type, weight), _builder.Absent, _family.Id, null);
        }
    }
}
