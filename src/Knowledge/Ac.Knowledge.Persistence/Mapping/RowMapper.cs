using System;
using System.Collections.Generic;
using System.Linq;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Persistence.Rows;
using Ac.Knowledge.ValueObjects;

namespace Ac.Knowledge.Persistence.Mapping
{
    /// <summary>Converts between database rows and Knowledge entities. Written by hand; no AutoMapper.</summary>
    public static class RowMapper
    {
        public static AttributeDescription ToEntity(AttributeDescriptionRow row)
        {
            ArgumentNullException.ThrowIfNull(row);
            return new AttributeDescription(new AttributeId(row.Id), row.Name ?? string.Empty, row.Description);
        }

        public static ConnectionType ToEntity(ConnectionTypeRow row, IEnumerable<ConnectionTypeAttributeRow> attributeRows)
        {
            ArgumentNullException.ThrowIfNull(row);
            HashSet<AttributeId> attributeIds = new HashSet<AttributeId>(
                attributeRows.Where(link => link.ConnectionTypeId == row.Id).Select(link => new AttributeId(link.AttributeId)));
            return new ConnectionType(new ConnectionTypeId(row.Id), row.Name, row.ConnectionRule, attributeIds);
        }

        public static Graph ToEntity(GraphRow row)
        {
            ArgumentNullException.ThrowIfNull(row);
            NodeId? entryNodeId = row.EntryNodeId.HasValue ? new NodeId(row.EntryNodeId.Value) : null;
            return new Graph(new GraphId(row.Id), row.Name ?? string.Empty, row.Description, row.IsAbstract, entryNodeId);
        }

        public static Node ToEntity(NodeRow row, IEnumerable<NodeAttributeRow> attributeRows)
        {
            ArgumentNullException.ThrowIfNull(row);
            HashSet<AttributeId> attributeIds = new HashSet<AttributeId>(
                attributeRows.Where(link => link.NodeId == row.Id).Select(link => new AttributeId(link.AttributeId)));
            return new Node(new NodeId(row.Id), row.Name, new GraphId(row.GraphId), row.Data, attributeIds);
        }

        public static Connection ToEntity(ConnectionRow row)
        {
            ArgumentNullException.ThrowIfNull(row);
            return new Connection(
                new ConnectionId(row.Id),
                new NodeId(row.NodeAId),
                new NodeId(row.NodeBId),
                new Direction(new ConnectionTypeId(row.A2BConnectionTypeId), new Weight(row.WeightA2B)),
                new Direction(new ConnectionTypeId(row.B2AConnectionTypeId), new Weight(row.WeightB2A)),
                row.OverridesId.HasValue ? new ConnectionId(row.OverridesId.Value) : null,
                row.GraphId.HasValue ? new GraphId(row.GraphId.Value) : null);
        }

        public static void CopyTo(AttributeDescription attribute, AttributeDescriptionRow row)
        {
            ArgumentNullException.ThrowIfNull(attribute);
            ArgumentNullException.ThrowIfNull(row);
            row.Id = attribute.Id.Value;
            row.Name = attribute.Name;
            row.Description = attribute.Description;
        }

        public static void CopyTo(ConnectionType connectionType, ConnectionTypeRow row)
        {
            ArgumentNullException.ThrowIfNull(connectionType);
            ArgumentNullException.ThrowIfNull(row);
            row.Id = connectionType.Id.Value;
            row.Name = connectionType.Name;
            row.ConnectionRule = connectionType.Rule;
        }

        /// <summary>Copies a graph's fields except its entry node, which is written once the nodes exist.</summary>
        public static void CopyToWithoutEntryNode(Graph graph, GraphRow row)
        {
            ArgumentNullException.ThrowIfNull(graph);
            ArgumentNullException.ThrowIfNull(row);
            row.Id = graph.Id.Value;
            row.Name = graph.Name;
            row.Description = graph.Description;
            row.IsAbstract = graph.IsAbstract;
        }

        public static void CopyTo(Node node, NodeRow row)
        {
            ArgumentNullException.ThrowIfNull(node);
            ArgumentNullException.ThrowIfNull(row);
            row.Id = node.Id.Value;
            row.Name = node.Name;
            row.GraphId = node.GraphId.Value;
            row.Data = node.Data;
        }

        /// <summary>Copies a connection's fields except its override, which is written once every connection exists.</summary>
        public static void CopyToWithoutOverride(Connection connection, ConnectionRow row)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(row);
            row.Id = connection.Id.Value;
            row.NodeAId = connection.NodeAId.Value;
            row.NodeBId = connection.NodeBId.Value;
            row.A2BConnectionTypeId = connection.AToB.TypeId.Value;
            row.B2AConnectionTypeId = connection.BToA.TypeId.Value;
            row.WeightA2B = connection.AToB.Weight.Value;
            row.WeightB2A = connection.BToA.Weight.Value;
            row.GraphId = connection.GraphId.HasValue ? connection.GraphId.Value.Value : null;
        }
    }
}
