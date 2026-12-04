using System;
using System.Collections.Generic;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Constants;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;
using Ac.Reasoning.Answers;
using Ac.Reasoning.Closure;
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
            return Resolve(subjectId, propertyName, byType: false);
        }

        /// <inheritdoc />
        /// <remarks>Same inheritance and override rules as <see cref="GetProperty"/>, matching the connection type's name.</remarks>
        public PropertyAnswer GetRelated(GraphId subjectId, string connectionTypeName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionTypeName);
            return Resolve(subjectId, connectionTypeName, byType: true);
        }

        /// <summary>
        /// Walks the IS A chain from the subject and returns the first level that supplies <paramref name="propertyName"/>:
        /// as the target node's name, or with <paramref name="byType"/> as the connection type's name.
        /// </summary>
        private PropertyAnswer Resolve(GraphId subjectId, string propertyName, bool byType)
        {
            Graph subject = _knowledgeBase.GetGraph(subjectId);
            Dictionary<ConnectionId, Connection> replaced = new Dictionary<ConnectionId, Connection>();
            List<DerivationStep> steps = new List<DerivationStep>();

            PropertyAnswer? answer = ResolveAtLevel(subject, subject, propertyName, byType, replaced, steps);
            if (answer != null)
            {
                return answer;
            }

            foreach (Ancestor ancestor in _knowledgeBase.GetAncestors(subjectId))
            {
                steps.Add(CreateStep(StepKind.Inherits, ancestor.Via));
                answer = ResolveAtLevel(subject, ancestor.Graph, propertyName, byType, replaced, steps);
                if (answer != null)
                {
                    return answer;
                }
            }

            return new PropertyAnswer(subject.Name, propertyName, AnswerStatus.Undetermined, null, null, new List<DerivationStep>());
        }

        /// <inheritdoc />
        public RelationAnswer Relates(NodeId fromId, ConnectionTypeId typeId, NodeId toId)
        {
            Node from = _knowledgeBase.GetNode(fromId);
            Node to = _knowledgeBase.GetNode(toId);
            ConnectionType type = _knowledgeBase.GetConnectionType(typeId);

            foreach (Relation relation in GetClosure(typeId))
            {
                if (relation.From == fromId && relation.To == toId)
                {
                    return new RelationAnswer(from.Name, type.Name, to.Name, relation, DescribeSources(relation, type));
                }
            }

            // Reflexive means "a R a" for every node, including one no connection of the type touches yet.
            if (fromId == toId && type.HasAttribute(BuiltInAttributes.Reflexive))
            {
                Relation reflexive = new Relation(fromId, toId, typeId, Weight.Full, RelationOrigin.Reflexive, Array.Empty<ConnectionId>());
                return new RelationAnswer(from.Name, type.Name, to.Name, reflexive, new List<DerivationStep>());
            }

            return new RelationAnswer(from.Name, type.Name, to.Name, null, new List<DerivationStep>());
        }

        /// <inheritdoc />
        public IReadOnlyList<Relation> GetClosure(ConnectionTypeId typeId)
        {
            return RelationClosure.Compute(_knowledgeBase, _knowledgeBase.GetConnectionType(typeId));
        }

        /// <summary>Lists the source connections in path order, each read in the direction the path uses it.</summary>
        private List<DerivationStep> DescribeSources(Relation relation, ConnectionType type)
        {
            List<DerivationStep> steps = new List<DerivationStep>();
            NodeId current = relation.From;
            foreach (ConnectionId connectionId in relation.Sources)
            {
                Connection connection = _knowledgeBase.GetConnection(connectionId);
                NodeId next = connection.NodeAId == current ? connection.NodeBId : connection.NodeAId;
                Edge? forward = _knowledgeBase.GetEdgeFrom(connection, current);
                if (forward != null && forward.Type.Id == type.Id)
                {
                    steps.Add(CreateStep(StepKind.Supplies, forward));
                }
                else
                {
                    steps.Add(CreateStep(StepKind.Reversed, _knowledgeBase.GetEdgeFrom(connection, next)!));
                }

                current = next;
            }

            return steps;
        }

        /// <summary>Looks for the property at one level of the IS A chain. Returns null when this level does not supply it.</summary>
        private PropertyAnswer? ResolveAtLevel(
            Graph subject,
            Graph level,
            string propertyName,
            bool byType,
            Dictionary<ConnectionId, Connection> replaced,
            List<DerivationStep> steps)
        {
            List<Edge> supplying = new List<Edge>();
            if (level.EntryNodeId.HasValue)
            {
                foreach (Edge edge in _knowledgeBase.GetOutgoingEdges(level.EntryNodeId.Value))
                {
                    bool candidate = !edge.Type.IsInheritance && !replaced.ContainsKey(edge.Connection.Id);
                    if (candidate && Supplies(edge, propertyName, byType))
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

        private bool Supplies(Edge edge, string propertyName, bool byType)
        {
            string suppliedName = byType ? edge.Type.Name : _knowledgeBase.GetNode(edge.ToNodeId).Name;
            if (string.Equals(suppliedName, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (!edge.Connection.OverridesId.HasValue)
            {
                return false;
            }

            Connection baseConnection = _knowledgeBase.GetConnection(edge.Connection.OverridesId.Value);
            Edge? baseEdge = GetEdgeFromOwnerEntryNode(baseConnection);
            return baseEdge != null && Supplies(baseEdge, propertyName, byType);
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
