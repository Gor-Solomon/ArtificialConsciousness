using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Constants;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Persistence.Mapping;
using Ac.Knowledge.Persistence.Rows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ac.Knowledge.Persistence.Repositories
{
    /// <summary>
    /// Stores the knowledge base in the 2019 ACDatabase. Ids are assigned by the domain, so new rows are
    /// inserted with explicit ids (IDENTITY_INSERT). A save runs in one transaction, table by table, in the
    /// order the foreign keys require; graphs and nodes point at each other, as do connections and their
    /// overrides, so those links are written in a second pass.
    /// </summary>
    public sealed class KnowledgeBaseRepository : IKnowledgeBaseRepository
    {
        private const string AttributesIdentityOn = "SET IDENTITY_INSERT [attributes].[AttributeDescription] ON";
        private const string AttributesIdentityOff = "SET IDENTITY_INSERT [attributes].[AttributeDescription] OFF";
        private const string ConnectionTypesIdentityOn = "SET IDENTITY_INSERT [connection].[ConnectionType] ON";
        private const string ConnectionTypesIdentityOff = "SET IDENTITY_INSERT [connection].[ConnectionType] OFF";
        private const string GraphsIdentityOn = "SET IDENTITY_INSERT [graph].[Graph] ON";
        private const string GraphsIdentityOff = "SET IDENTITY_INSERT [graph].[Graph] OFF";
        private const string NodesIdentityOn = "SET IDENTITY_INSERT [node].[Node] ON";
        private const string NodesIdentityOff = "SET IDENTITY_INSERT [node].[Node] OFF";
        private const string ConnectionsIdentityOn = "SET IDENTITY_INSERT [connection].[Connection] ON";
        private const string ConnectionsIdentityOff = "SET IDENTITY_INSERT [connection].[Connection] OFF";

        private readonly IDbContextFactory<AcDbContext> _contextFactory;

        public KnowledgeBaseRepository(IDbContextFactory<AcDbContext> contextFactory)
        {
            ArgumentNullException.ThrowIfNull(contextFactory);
            _contextFactory = contextFactory;
        }

        /// <inheritdoc />
        public async Task<KnowledgeBase> LoadAsync(CancellationToken cancellationToken)
        {
            await using AcDbContext context = await _contextFactory.CreateDbContextAsync(cancellationToken);

            List<AttributeDescriptionRow> attributeRows = await context.Attributes.AsNoTracking().ToListAsync(cancellationToken);
            List<ConnectionTypeRow> typeRows = await context.ConnectionTypes.AsNoTracking().ToListAsync(cancellationToken);
            List<ConnectionTypeAttributeRow> typeAttributeRows = await context.ConnectionTypeAttributes.AsNoTracking().ToListAsync(cancellationToken);
            List<GraphRow> graphRows = await context.Graphs.AsNoTracking().ToListAsync(cancellationToken);
            List<NodeRow> nodeRows = await context.Nodes.AsNoTracking().ToListAsync(cancellationToken);
            List<NodeAttributeRow> nodeAttributeRows = await context.NodeAttributes.AsNoTracking().ToListAsync(cancellationToken);
            List<ConnectionRow> connectionRows = await context.Connections.AsNoTracking().ToListAsync(cancellationToken);

            KnowledgeBase knowledgeBase = KnowledgeBase.Restore(
                attributeRows.Select(RowMapper.ToEntity),
                typeRows.Select(row => RowMapper.ToEntity(row, typeAttributeRows)),
                graphRows.Select(RowMapper.ToEntity),
                nodeRows.Select(row => RowMapper.ToEntity(row, nodeAttributeRows)),
                connectionRows.Select(RowMapper.ToEntity));

            // The 2019 database shipped without seed data; the built-in attributes are part of the contract.
            foreach (AttributeDescription builtIn in BuiltInAttributes.All)
            {
                if (knowledgeBase.Attributes.All(attribute => attribute.Id != builtIn.Id))
                {
                    knowledgeBase.AddAttribute(builtIn);
                }
            }

            return knowledgeBase;
        }

        /// <inheritdoc />
        public async Task SaveAsync(KnowledgeBase knowledgeBase, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(knowledgeBase);

            await using AcDbContext context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);

            await SaveAttributesAsync(context, knowledgeBase, cancellationToken);
            await SaveConnectionTypesAsync(context, knowledgeBase, cancellationToken);
            Dictionary<int, GraphRow> graphRows = await SaveGraphsAsync(context, knowledgeBase, cancellationToken);
            await SaveNodesAsync(context, knowledgeBase, cancellationToken);
            await SaveEntryNodesAsync(context, knowledgeBase, graphRows, cancellationToken);
            await SaveConnectionsAsync(context, knowledgeBase, cancellationToken);
            await DeleteRemovedAsync(context, knowledgeBase, graphRows, cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }

        private static async Task SaveAttributesAsync(AcDbContext context, KnowledgeBase knowledgeBase, CancellationToken cancellationToken)
        {
            Dictionary<int, AttributeDescriptionRow> rows = await context.Attributes.ToDictionaryAsync(row => row.Id, cancellationToken);
            List<AttributeDescriptionRow> added = new List<AttributeDescriptionRow>();

            foreach (AttributeDescription attribute in knowledgeBase.Attributes)
            {
                if (!rows.TryGetValue(attribute.Id.Value, out AttributeDescriptionRow? row))
                {
                    row = new AttributeDescriptionRow();
                    added.Add(row);
                }

                RowMapper.CopyTo(attribute, row);
            }

            await context.SaveChangesAsync(cancellationToken);
            await InsertWithIdentityAsync(context, added, AttributesIdentityOn, AttributesIdentityOff, cancellationToken);
        }

        private static async Task SaveConnectionTypesAsync(AcDbContext context, KnowledgeBase knowledgeBase, CancellationToken cancellationToken)
        {
            Dictionary<int, ConnectionTypeRow> rows = await context.ConnectionTypes.ToDictionaryAsync(row => row.Id, cancellationToken);
            List<ConnectionTypeRow> added = new List<ConnectionTypeRow>();

            foreach (ConnectionType connectionType in knowledgeBase.ConnectionTypes)
            {
                if (!rows.TryGetValue(connectionType.Id.Value, out ConnectionTypeRow? row))
                {
                    row = new ConnectionTypeRow();
                    added.Add(row);
                }

                RowMapper.CopyTo(connectionType, row);
            }

            await context.SaveChangesAsync(cancellationToken);
            await InsertWithIdentityAsync(context, added, ConnectionTypesIdentityOn, ConnectionTypesIdentityOff, cancellationToken);

            HashSet<(int TypeId, int AttributeId)> wanted = new HashSet<(int, int)>(
                knowledgeBase.ConnectionTypes.SelectMany(type => type.AttributeIds.Select(attribute => (type.Id.Value, attribute.Value))));
            List<ConnectionTypeAttributeRow> links = await context.ConnectionTypeAttributes.ToListAsync(cancellationToken);
            SyncLinks(
                context,
                links,
                wanted,
                link => (link.ConnectionTypeId, link.AttributeId),
                pair => new ConnectionTypeAttributeRow { ConnectionTypeId = pair.Item1, AttributeId = pair.Item2 });
            await context.SaveChangesAsync(cancellationToken);
        }

        private static async Task<Dictionary<int, GraphRow>> SaveGraphsAsync(AcDbContext context, KnowledgeBase knowledgeBase, CancellationToken cancellationToken)
        {
            Dictionary<int, GraphRow> rows = await context.Graphs.ToDictionaryAsync(row => row.Id, cancellationToken);
            List<GraphRow> added = new List<GraphRow>();

            foreach (Graph graph in knowledgeBase.Graphs)
            {
                if (!rows.TryGetValue(graph.Id.Value, out GraphRow? row))
                {
                    row = new GraphRow();
                    added.Add(row);
                }

                RowMapper.CopyToWithoutEntryNode(graph, row);
            }

            await context.SaveChangesAsync(cancellationToken);
            await InsertWithIdentityAsync(context, added, GraphsIdentityOn, GraphsIdentityOff, cancellationToken);

            foreach (GraphRow row in added)
            {
                rows.Add(row.Id, row);
            }

            return rows;
        }

        private static async Task SaveNodesAsync(AcDbContext context, KnowledgeBase knowledgeBase, CancellationToken cancellationToken)
        {
            Dictionary<int, NodeRow> rows = await context.Nodes.ToDictionaryAsync(row => row.Id, cancellationToken);
            List<NodeRow> added = new List<NodeRow>();

            foreach (Node node in knowledgeBase.Nodes)
            {
                if (!rows.TryGetValue(node.Id.Value, out NodeRow? row))
                {
                    row = new NodeRow();
                    added.Add(row);
                }

                RowMapper.CopyTo(node, row);
            }

            await context.SaveChangesAsync(cancellationToken);
            await InsertWithIdentityAsync(context, added, NodesIdentityOn, NodesIdentityOff, cancellationToken);

            HashSet<(int NodeId, int AttributeId)> wanted = new HashSet<(int, int)>(
                knowledgeBase.Nodes.SelectMany(node => node.AttributeIds.Select(attribute => (node.Id.Value, attribute.Value))));
            List<NodeAttributeRow> links = await context.NodeAttributes.ToListAsync(cancellationToken);
            SyncLinks(
                context,
                links,
                wanted,
                link => (link.NodeId, link.AttributeId),
                pair => new NodeAttributeRow { NodeId = pair.Item1, AttributeId = pair.Item2 });
            await context.SaveChangesAsync(cancellationToken);
        }

        /// <summary>Second pass for graphs: entry nodes, now that every node exists. Removed graphs lose theirs.</summary>
        private static async Task SaveEntryNodesAsync(
            AcDbContext context,
            KnowledgeBase knowledgeBase,
            Dictionary<int, GraphRow> graphRows,
            CancellationToken cancellationToken)
        {
            foreach (GraphRow row in graphRows.Values)
            {
                Graph? graph = knowledgeBase.Graphs.FirstOrDefault(g => g.Id.Value == row.Id);
                row.EntryNodeId = graph != null && graph.EntryNodeId.HasValue ? graph.EntryNodeId.Value.Value : null;
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        private static async Task SaveConnectionsAsync(AcDbContext context, KnowledgeBase knowledgeBase, CancellationToken cancellationToken)
        {
            Dictionary<int, ConnectionRow> rows = await context.Connections.ToDictionaryAsync(row => row.Id, cancellationToken);
            List<ConnectionRow> added = new List<ConnectionRow>();

            foreach (Connection connection in knowledgeBase.Connections)
            {
                if (!rows.TryGetValue(connection.Id.Value, out ConnectionRow? row))
                {
                    row = new ConnectionRow();
                    added.Add(row);
                }

                RowMapper.CopyToWithoutOverride(connection, row);
            }

            await context.SaveChangesAsync(cancellationToken);
            await InsertWithIdentityAsync(context, added, ConnectionsIdentityOn, ConnectionsIdentityOff, cancellationToken);

            // Second pass: overrides, now that every connection they can point at exists. Connections about to
            // be deleted lose theirs, so the delete order does not matter.
            foreach (ConnectionRow row in added)
            {
                rows.Add(row.Id, row);
            }

            foreach (ConnectionRow row in rows.Values)
            {
                Connection? connection = knowledgeBase.Connections.FirstOrDefault(c => c.Id.Value == row.Id);
                row.OverridesId = connection != null && connection.OverridesId.HasValue ? connection.OverridesId.Value.Value : null;
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        private static async Task DeleteRemovedAsync(
            AcDbContext context,
            KnowledgeBase knowledgeBase,
            Dictionary<int, GraphRow> graphRows,
            CancellationToken cancellationToken)
        {
            HashSet<int> connectionIds = new HashSet<int>(knowledgeBase.Connections.Select(c => c.Id.Value));
            context.Connections.RemoveRange(await context.Connections.Where(row => !connectionIds.Contains(row.Id)).ToListAsync(cancellationToken));
            await context.SaveChangesAsync(cancellationToken);

            HashSet<int> nodeIds = new HashSet<int>(knowledgeBase.Nodes.Select(n => n.Id.Value));
            context.Nodes.RemoveRange(await context.Nodes.Where(row => !nodeIds.Contains(row.Id)).ToListAsync(cancellationToken));
            await context.SaveChangesAsync(cancellationToken);

            HashSet<int> graphIds = new HashSet<int>(knowledgeBase.Graphs.Select(g => g.Id.Value));
            context.Graphs.RemoveRange(graphRows.Values.Where(row => !graphIds.Contains(row.Id)));
            await context.SaveChangesAsync(cancellationToken);

            HashSet<int> typeIds = new HashSet<int>(knowledgeBase.ConnectionTypes.Select(t => t.Id.Value));
            context.ConnectionTypes.RemoveRange(await context.ConnectionTypes.Where(row => !typeIds.Contains(row.Id)).ToListAsync(cancellationToken));
            await context.SaveChangesAsync(cancellationToken);

            HashSet<int> attributeIds = new HashSet<int>(knowledgeBase.Attributes.Select(a => a.Id.Value));
            context.Attributes.RemoveRange(await context.Attributes.Where(row => !attributeIds.Contains(row.Id)).ToListAsync(cancellationToken));
            await context.SaveChangesAsync(cancellationToken);
        }

        /// <summary>Inserts rows whose ids the domain already chose, with IDENTITY_INSERT on for that table only.</summary>
        private static async Task InsertWithIdentityAsync<TRow>(
            AcDbContext context,
            List<TRow> rows,
            string identityOn,
            string identityOff,
            CancellationToken cancellationToken)
            where TRow : class
        {
            if (rows.Count == 0)
            {
                return;
            }

            context.AddRange(rows);
            await context.Database.ExecuteSqlRawAsync(identityOn, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
            await context.Database.ExecuteSqlRawAsync(identityOff, cancellationToken);
        }

        /// <summary>Makes a link table hold exactly the wanted pairs.</summary>
        private static void SyncLinks<TRow>(
            AcDbContext context,
            List<TRow> existing,
            HashSet<(int, int)> wanted,
            Func<TRow, (int, int)> keyOf,
            Func<(int, int), TRow> create)
            where TRow : class
        {
            HashSet<(int, int)> present = new HashSet<(int, int)>();
            foreach (TRow row in existing)
            {
                (int, int) key = keyOf(row);
                if (wanted.Contains(key))
                {
                    present.Add(key);
                }
                else
                {
                    context.Remove(row);
                }
            }

            foreach ((int, int) pair in wanted)
            {
                if (!present.Contains(pair))
                {
                    context.Add(create(pair));
                }
            }
        }
    }
}
