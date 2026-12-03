using System;
using System.Collections.Generic;
using System.Linq;
using Ac.Knowledge.Constants;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Exceptions;
using Ac.Knowledge.ValueObjects;

namespace Ac.Knowledge.Aggregates
{
    /// <summary>
    /// Aggregate root of the Knowledge context: the in-memory semantic network.
    /// Every mutation is validated, so a <see cref="KnowledgeBase"/> can never hold a state the ADRs forbid.
    /// Ids are assigned sequentially, like the identity columns of the 2019 schema.
    /// </summary>
    public sealed class KnowledgeBase
    {
        private readonly Dictionary<AttributeId, AttributeDescription> _attributes = new Dictionary<AttributeId, AttributeDescription>();
        private readonly Dictionary<ConnectionTypeId, ConnectionType> _connectionTypes = new Dictionary<ConnectionTypeId, ConnectionType>();
        private readonly Dictionary<GraphId, Graph> _graphs = new Dictionary<GraphId, Graph>();
        private readonly Dictionary<NodeId, Node> _nodes = new Dictionary<NodeId, Node>();
        private readonly Dictionary<ConnectionId, Connection> _connections = new Dictionary<ConnectionId, Connection>();
        private readonly Dictionary<NodeId, List<Connection>> _connectionsByNode = new Dictionary<NodeId, List<Connection>>();

        private int _nextConnectionTypeId = 1;
        private int _nextGraphId = 1;
        private int _nextNodeId = 1;
        private int _nextConnectionId = 1;

        public IReadOnlyCollection<Graph> Graphs
        {
            get { return _graphs.Values; }
        }

        public IReadOnlyCollection<Node> Nodes
        {
            get { return _nodes.Values; }
        }

        public IReadOnlyCollection<Connection> Connections
        {
            get { return _connections.Values; }
        }

        public IReadOnlyCollection<ConnectionType> ConnectionTypes
        {
            get { return _connectionTypes.Values; }
        }

        public IReadOnlyCollection<AttributeDescription> Attributes
        {
            get { return _attributes.Values; }
        }

        /// <summary>Creates a knowledge base that already holds the built-in attributes.</summary>
        public static KnowledgeBase CreateWithBuiltInAttributes()
        {
            KnowledgeBase knowledgeBase = new KnowledgeBase();
            foreach (AttributeDescription attribute in BuiltInAttributes.All)
            {
                knowledgeBase.AddAttribute(attribute);
            }

            return knowledgeBase;
        }

        #region Lookups

        public Graph GetGraph(GraphId id)
        {
            if (_graphs.TryGetValue(id, out Graph? graph))
            {
                return graph;
            }

            throw new DomainException(DomainError.UnknownGraph, "Unknown graph id " + id + ".");
        }

        public Node GetNode(NodeId id)
        {
            if (_nodes.TryGetValue(id, out Node? node))
            {
                return node;
            }

            throw new DomainException(DomainError.UnknownNode, "Unknown node id " + id + ".");
        }

        public Connection GetConnection(ConnectionId id)
        {
            if (_connections.TryGetValue(id, out Connection? connection))
            {
                return connection;
            }

            throw new DomainException(DomainError.UnknownConnection, "Unknown connection id " + id + ".");
        }

        public ConnectionType GetConnectionType(ConnectionTypeId id)
        {
            if (_connectionTypes.TryGetValue(id, out ConnectionType? connectionType))
            {
                return connectionType;
            }

            throw new DomainException(DomainError.UnknownConnectionType, "Unknown connection type id " + id + ".");
        }

        /// <summary>Finds a graph by name, ignoring case. Returns null when there is none.</summary>
        public Graph? FindGraph(string name)
        {
            foreach (Graph graph in _graphs.Values)
            {
                if (string.Equals(graph.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return graph;
                }
            }

            return null;
        }

        /// <summary>Finds a connection type by name, ignoring case. Returns null when there is none.</summary>
        public ConnectionType? FindConnectionType(string name)
        {
            foreach (ConnectionType connectionType in _connectionTypes.Values)
            {
                if (string.Equals(connectionType.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return connectionType;
                }
            }

            return null;
        }

        /// <summary>The graph whose entry node is <paramref name="nodeId"/>, or null.</summary>
        public Graph? FindGraphEnteredBy(NodeId nodeId)
        {
            foreach (Graph graph in _graphs.Values)
            {
                if (graph.EntryNodeId == nodeId)
                {
                    return graph;
                }
            }

            return null;
        }

        /// <summary>
        /// Every usable direction leaving <paramref name="nodeId"/>, in connection-id order so that
        /// traversal is deterministic. Directions typed "None" do not exist (ADR 0002).
        /// </summary>
        public IEnumerable<Edge> GetOutgoingEdges(NodeId nodeId)
        {
            if (!_connectionsByNode.TryGetValue(nodeId, out List<Connection>? connections))
            {
                yield break;
            }

            foreach (Connection connection in connections)
            {
                if (connection.NodeAId == nodeId)
                {
                    Edge? forward = CreateEdge(connection, fromNodeA: true);
                    if (forward != null)
                    {
                        yield return forward;
                    }
                }

                if (connection.NodeBId == nodeId)
                {
                    Edge? backward = CreateEdge(connection, fromNodeA: false);
                    if (backward != null)
                    {
                        yield return backward;
                    }
                }
            }
        }

        /// <summary>The direction of <paramref name="connection"/> that leaves <paramref name="fromNodeId"/>, or null if it is not usable.</summary>
        public Edge? GetEdgeFrom(Connection connection, NodeId fromNodeId)
        {
            ArgumentNullException.ThrowIfNull(connection);

            if (connection.NodeAId == fromNodeId)
            {
                return CreateEdge(connection, fromNodeA: true);
            }

            if (connection.NodeBId == fromNodeId)
            {
                return CreateEdge(connection, fromNodeA: false);
            }

            return null;
        }

        /// <summary>The IS A edge leaving the entry node of the graph, or null when the graph has no parent.</summary>
        public Edge? GetParentEdge(GraphId graphId)
        {
            Graph graph = GetGraph(graphId);
            if (!graph.EntryNodeId.HasValue)
            {
                return null;
            }

            foreach (Edge edge in GetOutgoingEdges(graph.EntryNodeId.Value))
            {
                if (edge.Type.IsInheritance)
                {
                    return edge;
                }
            }

            return null;
        }

        /// <summary>
        /// Ancestors of the graph, nearest first. Cycles cannot be stored (validated on insert),
        /// but the walk still guards against them.
        /// </summary>
        public IReadOnlyList<Ancestor> GetAncestors(GraphId graphId)
        {
            List<Ancestor> ancestors = new List<Ancestor>();
            HashSet<GraphId> visited = new HashSet<GraphId> { graphId };
            GraphId current = graphId;

            Edge? parentEdge = GetParentEdge(current);
            while (parentEdge != null)
            {
                Graph parent = FindGraphEnteredBy(parentEdge.ToNodeId)!;
                if (!visited.Add(parent.Id))
                {
                    throw new DomainException(DomainError.InheritanceCycle, "IS A cycle through '" + parent.Name + "'.");
                }

                ancestors.Add(new Ancestor(parent, parentEdge));
                current = parent.Id;
                parentEdge = GetParentEdge(current);
            }

            return ancestors;
        }

        #endregion

        #region Mutations

        public AttributeDescription AddAttribute(AttributeDescription attribute)
        {
            ArgumentNullException.ThrowIfNull(attribute);

            foreach (AttributeDescription existing in _attributes.Values)
            {
                if (string.Equals(existing.Name, attribute.Name, StringComparison.OrdinalIgnoreCase))
                {
                    throw new DomainException(DomainError.DuplicateName, "Attribute '" + attribute.Name + "' already exists.");
                }
            }

            _attributes.Add(attribute.Id, attribute);
            return attribute;
        }

        public ConnectionType AddConnectionType(string name, string? rule, params AttributeId[] attributeIds)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(attributeIds);

            if (FindConnectionType(name) != null)
            {
                throw new DomainException(DomainError.DuplicateName, "Connection type '" + name + "' already exists.");
            }

            RequireKnownAttributes(attributeIds);

            ConnectionType connectionType = new ConnectionType(
                new ConnectionTypeId(_nextConnectionTypeId),
                name,
                rule,
                new HashSet<AttributeId>(attributeIds));

            _nextConnectionTypeId++;
            _connectionTypes.Add(connectionType.Id, connectionType);
            return connectionType;
        }

        public Graph AddGraph(string name, string? description, bool isAbstract)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            if (FindGraph(name) != null)
            {
                throw new DomainException(DomainError.DuplicateName, "Graph '" + name + "' already exists.");
            }

            Graph graph = new Graph(new GraphId(_nextGraphId), name, description, isAbstract, entryNodeId: null);
            _nextGraphId++;
            _graphs.Add(graph.Id, graph);
            return graph;
        }

        public Node AddNode(GraphId graphId, string name, string? data, params AttributeId[] attributeIds)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(attributeIds);

            GetGraph(graphId);
            RequireKnownAttributes(attributeIds);

            Node node = new Node(new NodeId(_nextNodeId), name, graphId, data, new HashSet<AttributeId>(attributeIds));
            _nextNodeId++;
            _nodes.Add(node.Id, node);
            return node;
        }

        public Graph SetEntryNode(GraphId graphId, NodeId nodeId)
        {
            Graph graph = GetGraph(graphId);
            Node node = GetNode(nodeId);

            if (node.GraphId != graphId)
            {
                throw new DomainException(DomainError.EntryNodeNotInGraph, nodeId + " does not belong to graph '" + graph.Name + "'.");
            }

            if (graph.EntryNodeId.HasValue && graph.EntryNodeId.Value != nodeId)
            {
                // Changing the entry node would silently re-point every IS A link into this graph.
                throw new DomainException(
                    DomainError.EntryNodeAlreadySet,
                    "Graph '" + graph.Name + "' already has entry node " + graph.EntryNodeId.Value + ".");
            }

            Graph updated = graph.WithEntryNode(nodeId);
            _graphs[graphId] = updated;
            return updated;
        }

        /// <summary>Adds a connection after checking every rule in ADRs 0001 to 0003 and 0005.</summary>
        public Connection AddConnection(
            NodeId nodeAId,
            NodeId nodeBId,
            Direction aToB,
            Direction bToA,
            GraphId? graphId,
            ConnectionId? overridesId)
        {
            ArgumentNullException.ThrowIfNull(aToB);
            ArgumentNullException.ThrowIfNull(bToA);

            Node nodeA = GetNode(nodeAId);
            Node nodeB = GetNode(nodeBId);
            ConnectionType typeAToB = GetConnectionType(aToB.TypeId);
            ConnectionType typeBToA = GetConnectionType(bToA.TypeId);
            if (graphId.HasValue)
            {
                GetGraph(graphId.Value);
            }

            if (typeAToB.IsNone && typeBToA.IsNone)
            {
                throw new DomainException(DomainError.NoUsableDirection, "Both directions are 'None'; the connection would not exist.");
            }

            // Inheritance is checked first: its errors are more specific than the general endpoint rule.
            if (typeAToB.IsInheritance)
            {
                RequireValidInheritance(nodeA, nodeB);
            }

            if (typeBToA.IsInheritance)
            {
                RequireValidInheritance(nodeB, nodeA);
            }

            RequireEndpointsAllowed(nodeA, nodeB, graphId);

            if (overridesId.HasValue)
            {
                RequireValidOverride(graphId, overridesId.Value);
            }

            Connection connection = new Connection(new ConnectionId(_nextConnectionId), nodeAId, nodeBId, aToB, bToA, overridesId, graphId);
            _nextConnectionId++;
            _connections.Add(connection.Id, connection);
            IndexByNode(nodeAId, connection);
            if (nodeBId != nodeAId)
            {
                IndexByNode(nodeBId, connection);
            }

            return connection;
        }

        #endregion

        #region Validation

        /// <summary>
        /// ADR 0002: an endpoint either belongs to the connection's graph or is the entry node of its own
        /// graph, because an entry node stands for its graph. A connection with no graph links two graphs,
        /// so both endpoints must be entry nodes.
        /// </summary>
        private void RequireEndpointsAllowed(Node nodeA, Node nodeB, GraphId? graphId)
        {
            bool nodeAAllowed = IsEndpointAllowed(nodeA, graphId);
            bool nodeBAllowed = IsEndpointAllowed(nodeB, graphId);

            if (!nodeAAllowed || !nodeBAllowed)
            {
                Node offender = nodeAAllowed ? nodeB : nodeA;
                throw new DomainException(
                    DomainError.EndpointOutsideGraph,
                    "Node '" + offender.Name + "' is neither in the connection's graph nor the entry node of its own graph.");
            }
        }

        private bool IsEndpointAllowed(Node node, GraphId? graphId)
        {
            if (graphId.HasValue && node.GraphId == graphId.Value)
            {
                return true;
            }

            return IsEntryNode(node);
        }

        private void RequireValidInheritance(Node child, Node parent)
        {
            Graph? childGraph = FindGraphEnteredBy(child.Id);
            if (childGraph == null)
            {
                throw new DomainException(
                    DomainError.InheritanceSourceNotEntryNode,
                    "'" + child.Name + "' is not the entry node of a graph; only graphs inherit.");
            }

            Graph? parentGraph = FindGraphEnteredBy(parent.Id);
            if (parentGraph == null)
            {
                throw new DomainException(
                    DomainError.InheritanceTargetNotEntryNode,
                    "'" + parent.Name + "' is not the entry node of a graph; IS A must point at a graph.");
            }

            Edge? existingParent = GetParentEdge(childGraph.Id);
            if (existingParent != null)
            {
                Graph existingParentGraph = FindGraphEnteredBy(existingParent.ToNodeId)!;
                throw new DomainException(
                    DomainError.SecondInheritanceParent,
                    "'" + childGraph.Name + "' already IS A '" + existingParentGraph.Name + "'; multiple inheritance is not supported (ADR 0005).");
            }

            bool formsCycle = parentGraph.Id == childGraph.Id
                || GetAncestors(parentGraph.Id).Any(ancestor => ancestor.Graph.Id == childGraph.Id);
            if (formsCycle)
            {
                throw new DomainException(
                    DomainError.InheritanceCycle,
                    "'" + parentGraph.Name + "' IS A '" + childGraph.Name + "' already; this would form a cycle.");
            }
        }

        private void RequireValidOverride(GraphId? graphId, ConnectionId baseConnectionId)
        {
            Connection baseConnection = GetConnection(baseConnectionId);

            if (!graphId.HasValue)
            {
                throw new DomainException(DomainError.OverrideWithoutGraph, "An overriding connection must belong to a graph.");
            }

            Graph graph = GetGraph(graphId.Value);
            bool baseIsInAncestor = baseConnection.GraphId.HasValue
                && GetAncestors(graph.Id).Any(ancestor => ancestor.Graph.Id == baseConnection.GraphId.Value);
            if (!baseIsInAncestor)
            {
                throw new DomainException(
                    DomainError.OverrideTargetNotInAncestor,
                    baseConnectionId + " is not in an ancestor of '" + graph.Name + "'; only inherited connections can be overridden (ADR 0003).");
            }

            foreach (Connection existing in _connections.Values)
            {
                if (existing.GraphId == graph.Id && existing.OverridesId == baseConnectionId)
                {
                    throw new DomainException(
                        DomainError.DuplicateOverride,
                        baseConnectionId + " is already overridden in '" + graph.Name + "'.");
                }
            }
        }

        private void RequireKnownAttributes(IEnumerable<AttributeId> attributeIds)
        {
            foreach (AttributeId attributeId in attributeIds)
            {
                if (!_attributes.ContainsKey(attributeId))
                {
                    throw new DomainException(DomainError.UnknownAttribute, "Unknown attribute id " + attributeId + ".");
                }
            }
        }

        #endregion

        #region Helpers

        private bool IsEntryNode(Node node)
        {
            return _graphs.TryGetValue(node.GraphId, out Graph? graph) && graph.EntryNodeId == node.Id;
        }

        private Edge? CreateEdge(Connection connection, bool fromNodeA)
        {
            Direction direction = fromNodeA ? connection.AToB : connection.BToA;
            ConnectionType type = _connectionTypes[direction.TypeId];
            if (type.IsNone)
            {
                return null;
            }

            NodeId from = fromNodeA ? connection.NodeAId : connection.NodeBId;
            NodeId to = fromNodeA ? connection.NodeBId : connection.NodeAId;
            return new Edge(connection, from, to, type, direction.Weight);
        }

        private void IndexByNode(NodeId nodeId, Connection connection)
        {
            if (!_connectionsByNode.TryGetValue(nodeId, out List<Connection>? connections))
            {
                connections = new List<Connection>();
                _connectionsByNode.Add(nodeId, connections);
            }

            connections.Add(connection);
        }

        #endregion
    }
}
