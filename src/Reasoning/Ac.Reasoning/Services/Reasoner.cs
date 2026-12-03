using System;
using System.Collections.Generic;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;
using Ac.Reasoning.Answers;
using Ac.Reasoning.Derivations;

namespace Ac.Reasoning.Services
{
    /// <summary>
    /// Deterministic, side-effect-free queries over a <see cref="KnowledgeBase"/>.
    /// Implements the inheritance-with-override semantics of thesis ch. 5 (ADR 0003).
    /// </summary>
    public sealed class Reasoner : IReasoner
    {
        private readonly KnowledgeBase _knowledgeBase;

        public Reasoner(KnowledgeBase knowledgeBase)
        {
            ArgumentNullException.ThrowIfNull(knowledgeBase);
            _knowledgeBase = knowledgeBase;
        }

        /// <inheritdoc />
        public IsAAnswer IsA(GraphId subjectId, GraphId targetId)
        {
            Graph subject = _knowledgeBase.GetGraph(subjectId);
            Graph target = _knowledgeBase.GetGraph(targetId);
            List<DerivationStep> steps = new List<DerivationStep>();

            if (subjectId == targetId)
            {
                return new IsAAnswer(subject.Name, target.Name, true, steps);
            }

            foreach (Ancestor ancestor in _knowledgeBase.GetAncestors(subjectId))
            {
                steps.Add(CreateStep(StepKind.Inherits, ancestor.Via));
                if (ancestor.Graph.Id == targetId)
                {
                    return new IsAAnswer(subject.Name, target.Name, true, steps);
                }
            }

            return new IsAAnswer(subject.Name, target.Name, false, new List<DerivationStep>());
        }

        /// <inheritdoc />
        /// <remarks>
        /// The nearest graph in the IS A chain that supplies the property wins, and inherited connections
        /// replaced by an override are skipped. A connection supplies property P when its target node is
        /// named P, or when it overrides a connection that supplies P (so an override may rename its target).
        /// </remarks>
        public PropertyAnswer GetProperty(GraphId subjectId, string propertyName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);

            Graph subject = _knowledgeBase.GetGraph(subjectId);
            Dictionary<ConnectionId, Connection> replaced = new Dictionary<ConnectionId, Connection>();
            List<DerivationStep> steps = new List<DerivationStep>();

            PropertyAnswer? answer = ResolveAtLevel(subject, subject, propertyName, replaced, steps);
            if (answer != null)
            {
                return answer;
            }

            foreach (Ancestor ancestor in _knowledgeBase.GetAncestors(subjectId))
            {
                steps.Add(CreateStep(StepKind.Inherits, ancestor.Via));
                answer = ResolveAtLevel(subject, ancestor.Graph, propertyName, replaced, steps);
                if (answer != null)
                {
                    return answer;
                }
            }

            return new PropertyAnswer(subject.Name, propertyName, AnswerStatus.Undetermined, null, null, new List<DerivationStep>());
        }

        /// <summary>Looks for the property at one level of the IS A chain. Returns null when this level does not supply it.</summary>
        private PropertyAnswer? ResolveAtLevel(
            Graph subject,
            Graph level,
            string propertyName,
            Dictionary<ConnectionId, Connection> replaced,
            List<DerivationStep> steps)
        {
            List<Edge> supplying = new List<Edge>();
            if (level.EntryNodeId.HasValue)
            {
                foreach (Edge edge in _knowledgeBase.GetOutgoingEdges(level.EntryNodeId.Value))
                {
                    bool candidate = !edge.Type.IsInheritance && !replaced.ContainsKey(edge.Connection.Id);
                    if (candidate && Supplies(edge, propertyName))
                    {
                        supplying.Add(edge);
                    }
                }
            }

            // Overrides declared at this level hide connections of the levels above it.
            foreach (Connection connection in _knowledgeBase.Connections)
            {
                if (connection.GraphId == level.Id && connection.OverridesId.HasValue)
                {
                    replaced.TryAdd(connection.OverridesId.Value, connection);
                }
            }

            if (supplying.Count == 0)
            {
                return null;
            }

            if (supplying.Count > 1)
            {
                foreach (Edge edge in supplying)
                {
                    steps.Add(CreateStep(StepKind.Supplies, edge));
                }

                return new PropertyAnswer(subject.Name, propertyName, AnswerStatus.Ambiguous, null, level, steps.AsReadOnly());
            }

            Edge winner = supplying[0];
            steps.Add(CreateStep(StepKind.Supplies, winner));
            steps.AddRange(DescribeOverriddenChain(winner.Connection));
            Node valueNode = _knowledgeBase.GetNode(winner.ToNodeId);
            return new PropertyAnswer(subject.Name, propertyName, AnswerStatus.Determined, valueNode, level, steps.AsReadOnly());
        }

        private bool Supplies(Edge edge, string propertyName)
        {
            Node target = _knowledgeBase.GetNode(edge.ToNodeId);
            if (string.Equals(target.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (!edge.Connection.OverridesId.HasValue)
            {
                return false;
            }

            Connection baseConnection = _knowledgeBase.GetConnection(edge.Connection.OverridesId.Value);
            Edge? baseEdge = GetEdgeFromOwnerEntryNode(baseConnection);
            return baseEdge != null && Supplies(baseEdge, propertyName);
        }

        private List<DerivationStep> DescribeOverriddenChain(Connection winner)
        {
            List<DerivationStep> result = new List<DerivationStep>();
            Connection current = winner;

            while (current.OverridesId.HasValue)
            {
                Connection baseConnection = _knowledgeBase.GetConnection(current.OverridesId.Value);
                Edge? baseEdge = GetEdgeFromOwnerEntryNode(baseConnection);
                string description = baseEdge != null ? Describe(baseEdge) : baseConnection.Id.ToString();
                result.Add(new DerivationStep(
                    StepKind.Overridden,
                    baseConnection.Id,
                    description + "   (replaced by " + current.Id + ")"));
                current = baseConnection;
            }

            return result;
        }

        /// <summary>Reads a connection in the direction that leaves the entry node of the graph that owns it.</summary>
        private Edge? GetEdgeFromOwnerEntryNode(Connection connection)
        {
            if (!connection.GraphId.HasValue)
            {
                return null;
            }

            Graph owner = _knowledgeBase.GetGraph(connection.GraphId.Value);
            if (!owner.EntryNodeId.HasValue)
            {
                return null;
            }

            return _knowledgeBase.GetEdgeFrom(connection, owner.EntryNodeId.Value);
        }

        private DerivationStep CreateStep(StepKind kind, Edge edge)
        {
            return new DerivationStep(kind, edge.Connection.Id, Describe(edge));
        }

        private string Describe(Edge edge)
        {
            Node from = _knowledgeBase.GetNode(edge.FromNodeId);
            Node to = _knowledgeBase.GetNode(edge.ToNodeId);
            string value = to.Data == null ? string.Empty : " = " + to.Data;
            return from.Name + " --" + edge.Type.Name + " (" + edge.Weight + ")--> " + to.Name + value;
        }
    }
}
