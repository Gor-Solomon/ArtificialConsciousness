using System;
using System.Collections.Generic;
using System.Linq;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Constants;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Samples;
using Ac.Knowledge.ValueObjects;
using Ac.Reasoning.Closure;
using Xunit;

namespace Ac.Reasoning.Tests
{
    /// <summary>
    /// Properties of the closure over 300 random graphs. The seed is fixed, so a failure reproduces; the case
    /// number in the message says which graph failed.
    /// </summary>
    public class ClosurePropertyTests
    {
        private const int Cases = 300;

        [Fact]
        public void Closing_twice_gives_the_same_relations_as_closing_once()
        {
            Random random = new Random(20261204);
            for (int i = 0; i < Cases; i++)
            {
                (KnowledgeBase knowledgeBase, ConnectionType type) = RandomGraph(random, BuiltInAttributes.Symmetric, BuiltInAttributes.Transitive, BuiltInAttributes.Reflexive);

                IReadOnlyList<Relation> once = RelationClosure.Compute(knowledgeBase, type);
                IReadOnlyList<Relation> twice = RelationClosure.Close(once, symmetric: true, transitive: true, reflexive: true);

                Assert.True(Keys(once).SequenceEqual(Keys(twice)), "case " + i);
            }
        }

        [Fact]
        public void Removing_the_attributes_removes_exactly_the_derived_relations()
        {
            Random random = new Random(42);
            for (int i = 0; i < Cases; i++)
            {
                AttributeId[] attributes = RandomAttributes(random);
                (KnowledgeBase knowledgeBase, ConnectionType type) = RandomGraph(random, attributes);

                IReadOnlyList<Relation> with = RelationClosure.Compute(knowledgeBase, type);
                ConnectionType plain = knowledgeBase.UpdateConnectionType(type.Id, type.Name, null, Array.Empty<AttributeId>());
                IReadOnlyList<Relation> without = RelationClosure.Compute(knowledgeBase, plain);

                IEnumerable<(int, int)> removed = Pairs(with).Except(Pairs(without));
                IEnumerable<(int, int)> derived = Pairs(with.Where(r => r.Origin != RelationOrigin.Stored));
                Assert.True(derived.OrderBy(p => p).SequenceEqual(removed.OrderBy(p => p)), "case " + i);
                Assert.True(without.All(r => r.Origin == RelationOrigin.Stored), "case " + i);
            }
        }

        [Fact]
        public void Symmetric_and_transitive_closure_is_symmetric()
        {
            Random random = new Random(7);
            for (int i = 0; i < Cases; i++)
            {
                (KnowledgeBase knowledgeBase, ConnectionType type) = RandomGraph(random, BuiltInAttributes.Symmetric, BuiltInAttributes.Transitive);

                HashSet<(int, int)> pairs = new HashSet<(int, int)>(Pairs(RelationClosure.Compute(knowledgeBase, type)));

                Assert.True(pairs.All(p => pairs.Contains((p.Item2, p.Item1))), "case " + i);
            }
        }

        [Fact]
        public void A_derived_relation_is_never_stronger_than_its_weakest_source()
        {
            Random random = new Random(99);
            for (int i = 0; i < Cases; i++)
            {
                (KnowledgeBase knowledgeBase, ConnectionType type) = RandomGraph(random, BuiltInAttributes.Transitive);

                foreach (Relation relation in RelationClosure.Compute(knowledgeBase, type).Where(r => r.Origin == RelationOrigin.Transitive))
                {
                    decimal weakest = relation.Sources.Min(id => knowledgeBase.GetConnection(id).AToB.Weight.Value);
                    Assert.True(relation.Weight.Value <= weakest, "case " + i);
                }
            }
        }

        private static (KnowledgeBase KnowledgeBase, ConnectionType Type) RandomGraph(Random random, params AttributeId[] attributes)
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph graph = builder.AddGraph("G");
            ConnectionType type = builder.KnowledgeBase.AddConnectionType("R", null, attributes);
            ConnectionType other = builder.KnowledgeBase.AddConnectionType("Other", null);

            List<Node> nodes = new List<Node>();
            int nodeCount = random.Next(1, 8);
            for (int n = 0; n < nodeCount; n++)
            {
                nodes.Add(builder.KnowledgeBase.AddNode(graph.Id, "N" + n, null));
            }

            int connectionCount = random.Next(0, 12);
            for (int c = 0; c < connectionCount; c++)
            {
                Node from = nodes[random.Next(nodes.Count)];
                Node to = nodes[random.Next(nodes.Count)];
                ConnectionType chosen = random.Next(4) == 0 ? other : type;
                decimal weight = random.Next(0, 5) * 25;
                builder.KnowledgeBase.AddConnection(from.Id, to.Id, KnowledgeBaseBuilder.Forward(chosen, weight), builder.Absent, graph.Id, null);
            }

            return (builder.KnowledgeBase, type);
        }

        private static AttributeId[] RandomAttributes(Random random)
        {
            List<AttributeId> attributes = new List<AttributeId>();
            foreach (AttributeId attribute in new[] { BuiltInAttributes.Symmetric, BuiltInAttributes.Transitive, BuiltInAttributes.Reflexive })
            {
                if (random.Next(2) == 0)
                {
                    attributes.Add(attribute);
                }
            }

            return attributes.ToArray();
        }

        private static IEnumerable<(int, int)> Pairs(IEnumerable<Relation> relations)
        {
            return relations.Select(r => (r.From.Value, r.To.Value));
        }

        private static IEnumerable<(int, int, decimal)> Keys(IEnumerable<Relation> relations)
        {
            return relations.Select(r => (r.From.Value, r.To.Value, r.Weight.Value));
        }
    }
}
