using System;
using System.Collections.Generic;
using System.Linq;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Constants;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;

namespace Ac.Reasoning.Closure
{
    /// <summary>
    /// Derives the relations that a connection type's Symmetric, Transitive and Reflexive attributes imply (ADR 0007).
    /// For each ordered pair of nodes it keeps one relation: a stored one if there is one, otherwise the strongest
    /// derivation, then the one resting on fewest connections, then the one with the lowest connection ids.
    /// The result is the same on every run.
    /// </summary>
    public static class RelationClosure
    {
        /// <summary>Every stored and derived relation of <paramref name="type"/>, ordered by from-node, then to-node.</summary>
        public static IReadOnlyList<Relation> Compute(KnowledgeBase knowledgeBase, ConnectionType type)
        {
            ArgumentNullException.ThrowIfNull(knowledgeBase);
            ArgumentNullException.ThrowIfNull(type);

            List<Relation> stored = new List<Relation>();
            foreach (Connection connection in knowledgeBase.Connections)
            {
                AddStored(stored, knowledgeBase.GetEdgeFrom(connection, connection.NodeAId), type);
                if (connection.NodeBId != connection.NodeAId)
                {
                    AddStored(stored, knowledgeBase.GetEdgeFrom(connection, connection.NodeBId), type);
                }
            }

            return Close(
                stored,
                type.HasAttribute(BuiltInAttributes.Symmetric),
                type.HasAttribute(BuiltInAttributes.Transitive),
                type.HasAttribute(BuiltInAttributes.Reflexive));
        }

        /// <summary>
        /// Closes a set of relations of one type under the given attributes. The given relations keep their origin
        /// and are never replaced. Reflexive adds "n R n" for every node the relations touch.
        /// </summary>
        public static IReadOnlyList<Relation> Close(IEnumerable<Relation> given, bool symmetric, bool transitive, bool reflexive)
        {
            ArgumentNullException.ThrowIfNull(given);

            List<Relation> givenList = given.ToList();
            Dictionary<(NodeId From, NodeId To), Relation> facts = new Dictionary<(NodeId From, NodeId To), Relation>();
            HashSet<(NodeId From, NodeId To)> fixedPairs = new HashSet<(NodeId From, NodeId To)>();
            foreach (Relation relation in Ordered(givenList))
            {
                if (Offer(facts, fixedPairs, relation))
                {
                    fixedPairs.Add((relation.From, relation.To));
                }
            }

            if (symmetric)
            {
                foreach (Relation relation in Ordered(givenList))
                {
                    if (relation.From != relation.To)
                    {
                        Offer(facts, fixedPairs, new Relation(relation.To, relation.From, relation.TypeId, relation.Weight, RelationOrigin.Symmetric, relation.Sources));
                    }
                }
            }

            if (transitive)
            {
                Chain(facts, fixedPairs);
            }

            if (reflexive && facts.Count > 0)
            {
                List<Relation> current = facts.Values.ToList();
                ConnectionTypeId typeId = current[0].TypeId;
                foreach (NodeId node in current.SelectMany(r => new[] { r.From, r.To }).Distinct().OrderBy(n => n.Value))
                {
                    Offer(facts, fixedPairs, new Relation(node, node, typeId, Weight.Full, RelationOrigin.Reflexive, Array.Empty<ConnectionId>()));
                }
            }

            return Ordered(facts.Values).ToList();
        }

        /// <summary>
        /// Extends relations along each other until nothing improves. A chain never closes back on its start
        /// ("a R a" comes only from Reflexive), and weights combine with <see cref="Weight.Then"/>.
        /// </summary>
        private static void Chain(Dictionary<(NodeId From, NodeId To), Relation> facts, HashSet<(NodeId From, NodeId To)> fixedPairs)
        {
            bool changed = true;
            while (changed)
            {
                changed = false;
                List<Relation> snapshot = Ordered(facts.Values).ToList();
                ILookup<NodeId, Relation> leaving = snapshot.ToLookup(r => r.From);
                foreach (Relation first in snapshot)
                {
                    if (first.From == first.To)
                    {
                        continue;
                    }

                    foreach (Relation second in leaving[first.To])
                    {
                        if (second.To == first.From || second.From == second.To)
                        {
                            continue;
                        }

                        List<ConnectionId> sources = first.Sources.Concat(second.Sources).ToList();
                        Relation candidate = new Relation(
                            first.From,
                            second.To,
                            first.TypeId,
                            first.Weight.Then(second.Weight),
                            RelationOrigin.Transitive,
                            sources);
                        if (Offer(facts, fixedPairs, candidate))
                        {
                            changed = true;
                        }
                    }
                }
            }
        }

        /// <summary>Keeps <paramref name="candidate"/> if its pair is new, or if it beats a derived relation for the pair.</summary>
        private static bool Offer(
            Dictionary<(NodeId From, NodeId To), Relation> facts,
            HashSet<(NodeId From, NodeId To)> fixedPairs,
            Relation candidate)
        {
            (NodeId From, NodeId To) pair = (candidate.From, candidate.To);
            if (fixedPairs.Contains(pair))
            {
                return false;
            }

            if (facts.TryGetValue(pair, out Relation? existing) && !IsBetter(candidate, existing))
            {
                return false;
            }

            facts[pair] = candidate;
            return true;
        }

        private static bool IsBetter(Relation candidate, Relation existing)
        {
            if (candidate.Weight.Value != existing.Weight.Value)
            {
                return candidate.Weight.Value > existing.Weight.Value;
            }

            if (candidate.Sources.Count != existing.Sources.Count)
            {
                return candidate.Sources.Count < existing.Sources.Count;
            }

            for (int i = 0; i < candidate.Sources.Count; i++)
            {
                if (candidate.Sources[i].Value != existing.Sources[i].Value)
                {
                    return candidate.Sources[i].Value < existing.Sources[i].Value;
                }
            }

            return false;
        }

        private static void AddStored(List<Relation> stored, Edge? edge, ConnectionType type)
        {
            if (edge != null && edge.Type.Id == type.Id)
            {
                stored.Add(new Relation(edge.FromNodeId, edge.ToNodeId, type.Id, edge.Weight, RelationOrigin.Stored, new[] { edge.Connection.Id }));
            }
        }

        private static IEnumerable<Relation> Ordered(IEnumerable<Relation> relations)
        {
            return relations
                .OrderBy(r => r.From.Value)
                .ThenBy(r => r.To.Value)
                .ThenBy(r => r.Sources.Count)
                .ThenBy(r => r.Sources.Count == 0 ? 0 : r.Sources[0].Value);
        }
    }
}
