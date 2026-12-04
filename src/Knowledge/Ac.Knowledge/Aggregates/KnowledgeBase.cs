using System;
using System.Collections.Generic;
using System.Linq;
using Ac.Knowledge.Constants;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Exceptions;
using Ac.Knowledge.Services;
using Ac.Knowledge.ValueObjects;

namespace Ac.Knowledge.Aggregates
{
    /// <summary>
    /// Aggregate root of the Knowledge context: the in-memory semantic network.
    /// Every mutation is validated, so a <see cref="KnowledgeBase"/> can never hold a state the ADRs forbid:
    /// a mutation that fails changes nothing. New ids are assigned sequentially after the highest existing
    /// id, like the identity columns of the 2019 schema.
    /// </summary>
    public sealed class KnowledgeBase
    {
        private readonly Dictionary<AttributeId, AttributeDescription> _attributes = new Dictionary<AttributeId, AttributeDescription>();
        private readonly Dictionary<ConnectionTypeId, ConnectionType> _connectionTypes = new Dictionary<ConnectionTypeId, ConnectionType>();
        private readonly Dictionary<GraphId, Graph> _graphs = new Dictionary<GraphId, Graph>();
        private readonly Dictionary<NodeId, Node> _nodes = new Dictionary<NodeId, Node>();
        private readonly SortedDictionary<ConnectionId, Connection> _connections = new SortedDictionary<ConnectionId, Connection>(new ConnectionIdComparer());
        private readonly Dictionary<NodeId, List<Connection>> _connectionsByNode = new Dictionary<NodeId, List<Connection>>();

        private int _nextConnectionTypeId = 1;
        private int _nextGraphId = 1;
        private int _nextNodeId = 1;
        private int _nextConnectionId = 1;

        private IConnectionRuleChecker? _ruleChecker;

        public IReadOnlyCollection<Graph> Graphs
        {
            get { return _graphs.Values; }
        }

        public IReadOnlyCollection<Node> Nodes
        {
            get { return _nodes.Values; }
        }

        /// <summary>All connections, in id order.</summary>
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

        /// <summary>True once a rule checker is installed; until then a connection whose type has a rule is refused.</summary>
        public bool ChecksRules
        {
            get { return _ruleChecker != null; }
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

        /// <summary>
        /// Rebuilds a knowledge base from stored rows, keeping their ids. Every row goes through the same
        /// validation as a new one, so stored data that breaks a rule is reported, not loaded. Connection rules
        /// (ADR 0004) are the exception: they depend on other data that may have changed since the row was written,
        /// so stored connections are not refused for them. "ac check" reports those instead.
        /// </summary>
        public static KnowledgeBase Restore(
            IEnumerable<AttributeDescription> attributes,
            IEnumerable<ConnectionType> connectionTypes,
            IEnumerable<Graph> graphs,
            IEnumerable<Node> nodes,
            IEnumerable<Connection> connections)
        {
            ArgumentNullException.ThrowIfNull(attributes);
            ArgumentNullException.ThrowIfNull(connectionTypes);
            ArgumentNullException.ThrowIfNull(graphs);
            ArgumentNullException.ThrowIfNull(nodes);
            ArgumentNullException.ThrowIfNull(connections);

            KnowledgeBase knowledgeBase = new KnowledgeBase();

            foreach (AttributeDescription attribute in attributes)
            {
                knowledgeBase.AddAttribute(attribute);
            }

            foreach (ConnectionType connectionType in connectionTypes)
            {
                knowledgeBase.RestoreConnectionType(connectionType);
            }

            // Graphs and nodes refer to each other, so graphs go in without entry nodes first.
            List<Graph> graphList = graphs.ToList();
            foreach (Graph graph in graphList)
            {
                knowledgeBase.RestoreGraph(graph.WithoutEntryNode());
            }

            foreach (Node node in nodes)
            {
                knowledgeBase.RestoreNode(node);
            }

            foreach (Graph graph in graphList)
            {
                if (graph.EntryNodeId.HasValue)
                {
                    knowledgeBase.SetEntryNode(graph.Id, graph.EntryNodeId.Value);
                }
            }

            knowledgeBase.RestoreConnections(connections);
            return knowledgeBase;
        }

        /// <summary>
        /// Returns an independent knowledge base with the same contents and ids. Entities are immutable, so the
        /// copy shares them; changing the copy never changes this one. Hosts use it to try a change before keeping it.
        /// </summary>
        public KnowledgeBase Copy()
        {
            KnowledgeBase copy = Restore(Attributes, ConnectionTypes, Graphs, Nodes, Connections);
            copy._ruleChecker = _ruleChecker;
            return copy;
        }

        /// <summary>
        /// Installs the checker for connection rules. From then on, new and changed connections must satisfy the
        /// rule of their type, and a new or changed rule must parse. <see cref="Copy"/> keeps the checker.
        /// </summary>
        public void UseRuleChecker(IConnectionRuleChecker ruleChecker)
        {
            ArgumentNullException.ThrowIfNull(ruleChecker);
            _ruleChecker = ruleChecker;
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

        public AttributeDescription GetAttribute(AttributeId id)
        {
            if (_attributes.TryGetValue(id, out AttributeDescription? attribute))
            {
                return attribute;
            }

            throw new DomainException(DomainError.UnknownAttribute, "Unknown attribute id " + id + ".");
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

        /// <summary>Finds an attribute by name, ignoring case. Returns null when there is none.</summary>
        public AttributeDescription? FindAttribute(string name)
        {
            foreach (AttributeDescription attribute in _attributes.Values)
            {
                if (string.Equals(attribute.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return attribute;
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

        /// <summary>The nodes that belong to a graph.</summary>
        public IReadOnlyList<Node> GetNodesOfGraph(GraphId graphId)
        {
            return _nodes.Values.Where(node => node.GraphId == graphId).ToList();
        }

        /// <summary>Every connection that starts or ends at the node.</summary>
        public IReadOnlyList<Connection> GetConnectionsOfNode(NodeId nodeId)
        {
            if (_connectionsByNode.TryGetValue(nodeId, out List<Connection>? connections))
            {
                return connections.ToList();
            }

            return new List<Connection>();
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

            foreach (Connection connection in connections.OrderBy(c => c.Id.Value))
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

        #region Attributes

        /// <summary>Adds an attribute with a given id. Used for the built-in attributes and when restoring.</summary>
        public AttributeDescription AddAttribute(AttributeDescription attribute)
        {
            ArgumentNullException.ThrowIfNull(attribute);

            if (_attributes.ContainsKey(attribute.Id))
            {
                throw new DomainException(DomainError.DuplicateId, "Attribute id " + attribute.Id + " already exists.");
            }

            RequireLength(attribute.Name, SchemaLimits.NameLength, "Attribute name");
            RequireLength(attribute.Description, SchemaLimits.DescriptionLength, "Attribute description");
            RequireUniqueAttributeName(attribute.Name, null);
            _attributes.Add(attribute.Id, attribute);
            return attribute;
        }

        /// <summary>Adds a user-defined attribute. Its id follows the highest existing one.</summary>
        public AttributeDescription AddAttribute(string name, string? description)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            int nextId = _attributes.Count == 0 ? 1 : _attributes.Keys.Max(id => id.Value) + 1;
            return AddAttribute(new AttributeDescription(new AttributeId(nextId), name, description));
        }

        public AttributeDescription UpdateAttribute(AttributeId id, string name, string? description)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            AttributeDescription attribute = GetAttribute(id);
            RequireNotBuiltIn(id);
            RequireLength(name, SchemaLimits.NameLength, "Attribute name");
            RequireLength(description, SchemaLimits.DescriptionLength, "Attribute description");
            RequireUniqueAttributeName(name, id);

            AttributeDescription updated = attribute.WithDetails(name, description);
            _attributes[id] = updated;
            return updated;
        }

        public void RemoveAttribute(AttributeId id)
        {
            AttributeDescription attribute = GetAttribute(id);
            RequireNotBuiltIn(id);

            bool inUse = _nodes.Values.Any(node => node.AttributeIds.Contains(id))
                || _connectionTypes.Values.Any(type => type.AttributeIds.Contains(id));
            if (inUse)
            {
                throw new DomainException(DomainError.AttributeInUse, "Attribute '" + attribute.Name + "' is still used by a node or a connection type.");
            }

            _attributes.Remove(id);
        }

        #endregion

        #region Connection types

        public ConnectionType AddConnectionType(string name, string? rule, params AttributeId[] attributeIds)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(attributeIds);

            ConnectionType connectionType = new ConnectionType(
                new ConnectionTypeId(_nextConnectionTypeId),
                name,
                rule,
                new HashSet<AttributeId>(attributeIds));

            RequireRuleParses(name, rule);
            RestoreConnectionType(connectionType);
            return connectionType;
        }

        /// <summary>
        /// Changes a connection type. A type in use may be renamed, but not into or out of IS A or None:
        /// that would silently change what every existing connection of that type means.
        /// </summary>
        public ConnectionType UpdateConnectionType(ConnectionTypeId id, string name, string? rule, IEnumerable<AttributeId> attributeIds)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(attributeIds);

            ConnectionType existing = GetConnectionType(id);
            List<AttributeId> attributeList = attributeIds.ToList();
            RequireLength(name, SchemaLimits.NameLength, "Connection type name");
            RequireLength(rule, SchemaLimits.RuleLength, "Connection rule");
            RequireUniqueConnectionTypeName(name, id);
            RequireKnownAttributes(attributeList);
            RequireRuleParses(name, rule);

            ConnectionType updated = existing.WithDetails(name, rule, new HashSet<AttributeId>(attributeList));
            bool kindChanges = updated.IsInheritance != existing.IsInheritance || updated.IsNone != existing.IsNone;
            if (kindChanges && IsConnectionTypeUsed(id))
            {
                throw new DomainException(
                    DomainError.ConnectionTypeInUse,
                    "Connection type '" + existing.Name + "' is in use; it cannot become or stop being IS A or None.");
            }

            _connectionTypes[id] = updated;
            return updated;
        }

        public void RemoveConnectionType(ConnectionTypeId id)
        {
            ConnectionType connectionType = GetConnectionType(id);
            if (IsConnectionTypeUsed(id))
            {
                throw new DomainException(DomainError.ConnectionTypeInUse, "Connection type '" + connectionType.Name + "' is used by a connection.");
            }

            _connectionTypes.Remove(id);
        }

        #endregion

        #region Graphs

        public Graph AddGraph(string name, string? description, bool isAbstract)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            Graph graph = new Graph(new GraphId(_nextGraphId), name, description, isAbstract, entryNodeId: null);
            RestoreGraph(graph);
            return graph;
        }

        public Graph UpdateGraph(GraphId id, string name, string? description, bool isAbstract)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            Graph graph = GetGraph(id);
            RequireLength(name, SchemaLimits.NameLength, "Graph name");
            RequireLength(description, SchemaLimits.DescriptionLength, "Graph description");
            RequireUniqueGraphName(name, id);

            Graph updated = graph.WithDetails(name, description, isAbstract);
            _graphs[id] = updated;
            return updated;
        }

        /// <summary>
        /// Sets or changes the entry node. A change is refused while the current entry node carries an IS A
        /// link or a link from outside its graph: those links stand for the graph, and moving the entry node
        /// would silently re-point them (ADR 0005).
        /// </summary>
        public Graph SetEntryNode(GraphId graphId, NodeId nodeId)
        {
            Graph graph = GetGraph(graphId);
            Node node = GetNode(nodeId);

            if (node.GraphId != graphId)
            {
                throw new DomainException(DomainError.EntryNodeNotInGraph, nodeId + " does not belong to graph '" + graph.Name + "'.");
            }

            if (graph.EntryNodeId.HasValue && graph.EntryNodeId.Value != nodeId && IsEntryNodeInUse(graph))
            {
                throw new DomainException(
                    DomainError.EntryNodeInUse,
                    "The entry node of '" + graph.Name + "' carries IS A or cross-graph links; remove them before changing it.");
            }

            Graph updated = graph.WithEntryNode(nodeId);
            _graphs[graphId] = updated;
            return updated;
        }

        /// <summary>Removes an empty graph. A graph that still has nodes or connections is refused, as in 2019.</summary>
        public void RemoveGraph(GraphId id)
        {
            Graph graph = GetGraph(id);

            bool hasContent = _nodes.Values.Any(node => node.GraphId == id)
                || _connections.Values.Any(connection => connection.GraphId == id);
            if (hasContent)
            {
                throw new DomainException(DomainError.GraphNotEmpty, "Graph '" + graph.Name + "' still has nodes or connections.");
            }

            _graphs.Remove(id);
        }

        #endregion

        #region Nodes

        public Node AddNode(GraphId graphId, string name, string? data, params AttributeId[] attributeIds)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(attributeIds);

            Node node = new Node(new NodeId(_nextNodeId), name, graphId, data, new HashSet<AttributeId>(attributeIds));
            RestoreNode(node);
            return node;
        }

        public Node UpdateNode(NodeId id, string name, string? data, IEnumerable<AttributeId> attributeIds)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(attributeIds);

            Node node = GetNode(id);
            List<AttributeId> attributeList = attributeIds.ToList();
            RequireLength(name, SchemaLimits.NameLength, "Node name");
            RequireKnownAttributes(attributeList);

            Node updated = node.WithDetails(name, data, new HashSet<AttributeId>(attributeList));
            _nodes[id] = updated;
            return updated;
        }

        /// <summary>
        /// Removes a node that has no connections, as in 2019. If it was its graph's entry node,
        /// the graph is left without one.
        /// </summary>
        public void RemoveNode(NodeId id)
        {
            Node node = GetNode(id);

            if (GetConnectionsOfNode(id).Count > 0)
            {
                throw new DomainException(DomainError.NodeHasConnections, "Node '" + node.Name + "' still has connections.");
            }

            Graph graph = GetGraph(node.GraphId);
            if (graph.EntryNodeId == id)
            {
                _graphs[graph.Id] = graph.WithoutEntryNode();
            }

            _nodes.Remove(id);
            _connectionsByNode.Remove(id);
        }

        #endregion

        #region Connections

        /// <summary>Adds a connection after checking ADRs 0001 to 0005, including the rule of its type (ADR 0004).</summary>
        public Connection AddConnection(
            NodeId nodeAId,
            NodeId nodeBId,
            Direction aToB,
            Direction bToA,
            GraphId? graphId,
            ConnectionId? overridesId)
        {
            Connection connection = new Connection(new ConnectionId(_nextConnectionId), nodeAId, nodeBId, aToB, bToA, overridesId, graphId);
            InsertConnection(connection, checkRules: true);
            return connection;
        }

        /// <summary>
        /// Replaces a connection, keeping its id. The new version must pass every rule, and no other
        /// connection may be left broken by the change; otherwise the old version stays.
        /// </summary>
        public Connection UpdateConnection(
            ConnectionId id,
            NodeId nodeAId,
            NodeId nodeBId,
            Direction aToB,
            Direction bToA,
            GraphId? graphId,
            ConnectionId? overridesId)
        {
            Connection existing = GetConnection(id);
            Connection updated = new Connection(id, nodeAId, nodeBId, aToB, bToA, overridesId, graphId);

            DetachConnection(existing);
            try
            {
                InsertConnection(updated, checkRules: true);
                RequireOverridesStillValid();
            }
            catch (DomainException)
            {
                if (_connections.ContainsKey(id))
                {
                    DetachConnection(updated);
                }

                AttachConnection(existing);
                throw;
            }

            return updated;
        }

        /// <summary>
        /// Removes a connection. Refused while another connection overrides it, or when it is an IS A link
        /// that an override below it depends on.
        /// </summary>
        public void RemoveConnection(ConnectionId id)
        {
            Connection connection = GetConnection(id);

            foreach (Connection other in _connections.Values)
            {
                if (other.OverridesId == id)
                {
                    throw new DomainException(DomainError.ConnectionIsOverridden, id + " is overridden by " + other.Id + "; remove that first.");
                }
            }

            DetachConnection(connection);
            try
            {
                RequireOverridesStillValid();
            }
            catch (DomainException exception)
            {
                AttachConnection(connection);
                throw new DomainException(DomainError.InheritanceInUse, id + " is an IS A link that overrides depend on. " + exception.Message);
            }
        }

        #endregion

        #region Validation

        private void InsertConnection(Connection connection, bool checkRules)
        {
            ArgumentNullException.ThrowIfNull(connection.AToB);
            ArgumentNullException.ThrowIfNull(connection.BToA);

            if (_connections.ContainsKey(connection.Id))
            {
                throw new DomainException(DomainError.DuplicateId, "Connection id " + connection.Id + " already exists.");
            }

            Node nodeA = GetNode(connection.NodeAId);
            Node nodeB = GetNode(connection.NodeBId);
            ConnectionType typeAToB = GetConnectionType(connection.AToB.TypeId);
            ConnectionType typeBToA = GetConnectionType(connection.BToA.TypeId);
            if (connection.GraphId.HasValue)
            {
                GetGraph(connection.GraphId.Value);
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

            RequireEndpointsAllowed(nodeA, nodeB, connection.GraphId);

            if (connection.OverridesId.HasValue)
            {
                RequireValidOverride(connection.GraphId, connection.OverridesId.Value);
            }

            if (checkRules)
            {
                RequireConnectionRule(CreateEdge(connection, fromNodeA: true));
                RequireConnectionRule(CreateEdge(connection, fromNodeA: false));
            }

            AttachConnection(connection);
        }

        /// <summary>
        /// ADR 0002: an endpoint either belongs to the connection's graph or is the entry node of its own
        /// graph, because an entry node stands for its graph. A connection with no graph links two graphs,
        /// so both endpoints must be entry nodes.
        /// </summary>
        /// <summary>ADR 0004: a direction whose type has a rule must satisfy it. An unchecked rule refuses, never passes.</summary>
        private void RequireConnectionRule(Edge? edge)
        {
            if (edge == null || string.IsNullOrWhiteSpace(edge.Type.Rule))
            {
                return;
            }

            if (_ruleChecker == null)
            {
                throw new DomainException(
                    DomainError.RuleNotChecked,
                    "Connection type '" + edge.Type.Name + "' has a rule, and no rule checker is installed, so the connection cannot be verified.");
            }

            string? violation = _ruleChecker.FindViolation(this, edge);
            if (violation != null)
            {
                throw new DomainException(DomainError.RuleViolated, violation);
            }
        }

        private void RequireRuleParses(string name, string? rule)
        {
            if (_ruleChecker == null || string.IsNullOrWhiteSpace(rule))
            {
                return;
            }

            string? error = _ruleChecker.FindSyntaxError(rule);
            if (error != null)
            {
                throw new DomainException(DomainError.InvalidRule, "The rule of '" + name + "' does not parse: " + error);
            }
        }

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
            if (!IsInStrictAncestor(graph.Id, baseConnection))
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

        /// <summary>After a connection is changed or removed, every override must still point into an ancestor.</summary>
        private void RequireOverridesStillValid()
        {
            foreach (Connection connection in _connections.Values)
            {
                if (!connection.OverridesId.HasValue)
                {
                    continue;
                }

                bool valid = connection.GraphId.HasValue
                    && _connections.TryGetValue(connection.OverridesId.Value, out Connection? baseConnection)
                    && IsInStrictAncestor(connection.GraphId.Value, baseConnection);
                if (!valid)
                {
                    throw new DomainException(
                        DomainError.OverrideTargetNotInAncestor,
                        connection.Id + " would override " + connection.OverridesId.Value + ", which would no longer be inherited.");
                }
            }
        }

        private bool IsInStrictAncestor(GraphId graphId, Connection baseConnection)
        {
            if (!baseConnection.GraphId.HasValue)
            {
                return false;
            }

            GraphId baseGraphId = baseConnection.GraphId.Value;
            return GetAncestors(graphId).Any(ancestor => ancestor.Graph.Id == baseGraphId);
        }

        private bool IsEntryNodeInUse(Graph graph)
        {
            NodeId entry = graph.EntryNodeId!.Value;
            foreach (Connection connection in GetConnectionsOfNode(entry))
            {
                bool inheritance = GetConnectionType(connection.AToB.TypeId).IsInheritance
                    || GetConnectionType(connection.BToA.TypeId).IsInheritance;
                if (inheritance || connection.GraphId != graph.Id)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsConnectionTypeUsed(ConnectionTypeId id)
        {
            return _connections.Values.Any(connection => connection.AToB.TypeId == id || connection.BToA.TypeId == id);
        }

        private void RequireUniqueAttributeName(string name, AttributeId? exceptId)
        {
            AttributeDescription? existing = FindAttribute(name);
            if (existing != null && existing.Id != exceptId)
            {
                throw new DomainException(DomainError.DuplicateName, "Attribute '" + name + "' already exists.");
            }
        }

        private void RequireUniqueConnectionTypeName(string name, ConnectionTypeId? exceptId)
        {
            ConnectionType? existing = FindConnectionType(name);
            if (existing != null && existing.Id != exceptId)
            {
                throw new DomainException(DomainError.DuplicateName, "Connection type '" + name + "' already exists.");
            }
        }

        private void RequireUniqueGraphName(string name, GraphId? exceptId)
        {
            Graph? existing = FindGraph(name);
            if (existing != null && existing.Id != exceptId)
            {
                throw new DomainException(DomainError.DuplicateName, "Graph '" + name + "' already exists.");
            }
        }

        private static void RequireLength(string? text, int maxLength, string what)
        {
            if (text != null && text.Length > maxLength)
            {
                throw new DomainException(DomainError.TextTooLong, what + " is " + text.Length + " characters; the limit is " + maxLength + ".");
            }
        }

        private static void RequireNotBuiltIn(AttributeId id)
        {
            if (BuiltInAttributes.IsBuiltIn(id))
            {
                throw new DomainException(DomainError.BuiltInAttributeReadOnly, "Built-in attribute " + id + " is part of the 2019 data contract and cannot be changed.");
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

        #region Insertion with known ids

        private void RestoreConnectionType(ConnectionType connectionType)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionType.Name);

            if (_connectionTypes.ContainsKey(connectionType.Id))
            {
                throw new DomainException(DomainError.DuplicateId, "Connection type id " + connectionType.Id + " already exists.");
            }

            RequireLength(connectionType.Name, SchemaLimits.NameLength, "Connection type name");
            RequireLength(connectionType.Rule, SchemaLimits.RuleLength, "Connection rule");
            RequireUniqueConnectionTypeName(connectionType.Name, null);
            RequireKnownAttributes(connectionType.AttributeIds);

            _connectionTypes.Add(connectionType.Id, connectionType);
            _nextConnectionTypeId = Math.Max(_nextConnectionTypeId, connectionType.Id.Value + 1);
        }

        private void RestoreGraph(Graph graph)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(graph.Name);

            if (_graphs.ContainsKey(graph.Id))
            {
                throw new DomainException(DomainError.DuplicateId, "Graph id " + graph.Id + " already exists.");
            }

            RequireLength(graph.Name, SchemaLimits.NameLength, "Graph name");
            RequireLength(graph.Description, SchemaLimits.DescriptionLength, "Graph description");
            RequireUniqueGraphName(graph.Name, null);

            _graphs.Add(graph.Id, graph);
            _nextGraphId = Math.Max(_nextGraphId, graph.Id.Value + 1);
        }

        private void RestoreNode(Node node)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(node.Name);

            if (_nodes.ContainsKey(node.Id))
            {
                throw new DomainException(DomainError.DuplicateId, "Node id " + node.Id + " already exists.");
            }

            GetGraph(node.GraphId);
            RequireLength(node.Name, SchemaLimits.NameLength, "Node name");
            RequireKnownAttributes(node.AttributeIds);

            _nodes.Add(node.Id, node);
            _nextNodeId = Math.Max(_nextNodeId, node.Id.Value + 1);
        }

        /// <summary>
        /// Inserts stored connections in an order that satisfies their dependencies: IS A links first,
        /// then plain connections, then overrides once the connection they replace is present.
        /// </summary>
        private void RestoreConnections(IEnumerable<Connection> connections)
        {
            List<Connection> pending = connections.OrderBy(c => c.Id.Value).ToList();

            List<Connection> inheritance = pending.Where(IsInheritanceConnection).ToList();
            foreach (Connection connection in inheritance)
            {
                InsertConnection(connection, checkRules: false);
                pending.Remove(connection);
            }

            while (pending.Count > 0)
            {
                List<Connection> ready = pending
                    .Where(c => !c.OverridesId.HasValue || _connections.ContainsKey(c.OverridesId.Value))
                    .ToList();

                if (ready.Count == 0)
                {
                    // Nothing can go in: insert the first one anyway so its rule violation is reported.
                    ready.Add(pending[0]);
                }

                foreach (Connection connection in ready)
                {
                    InsertConnection(connection, checkRules: false);
                    pending.Remove(connection);
                }
            }
        }

        private bool IsInheritanceConnection(Connection connection)
        {
            return GetConnectionType(connection.AToB.TypeId).IsInheritance
                || GetConnectionType(connection.BToA.TypeId).IsInheritance;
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

        private void AttachConnection(Connection connection)
        {
            _connections.Add(connection.Id, connection);
            _nextConnectionId = Math.Max(_nextConnectionId, connection.Id.Value + 1);
            IndexByNode(connection.NodeAId, connection);
            if (connection.NodeBId != connection.NodeAId)
            {
                IndexByNode(connection.NodeBId, connection);
            }
        }

        private void DetachConnection(Connection connection)
        {
            _connections.Remove(connection.Id);
            UnindexByNode(connection.NodeAId, connection.Id);
            UnindexByNode(connection.NodeBId, connection.Id);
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

        private void UnindexByNode(NodeId nodeId, ConnectionId connectionId)
        {
            if (_connectionsByNode.TryGetValue(nodeId, out List<Connection>? connections))
            {
                connections.RemoveAll(c => c.Id == connectionId);
            }
        }

        #endregion
    }
}
