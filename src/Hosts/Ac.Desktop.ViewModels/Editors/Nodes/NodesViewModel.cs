using System.Collections.Generic;
using System.Linq;
using Ac.Desktop.ViewModels.Services;
using Ac.Desktop.ViewModels.Workspace;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;

namespace Ac.Desktop.ViewModels.Editors.Nodes
{
    /// <summary>
    /// The Nodes screen: name, graph, data and attributes, with the node's connections listed read-only in
    /// both directions. A node stays in the graph it was created in (the kernel has no move), so the graph can
    /// be chosen only for a new node.
    /// </summary>
    public sealed class NodesViewModel : EditorViewModel
    {
        private string _name = string.Empty;
        private string _data = string.Empty;
        private IReadOnlyList<Choice> _graphChoices = new List<Choice>();
        private Choice? _selectedGraph;
        private IReadOnlyList<AttributeChoice> _attributes = new List<AttributeChoice>();
        private IReadOnlyList<EdgeSummary> _connectionsFrom = new List<EdgeSummary>();
        private IReadOnlyList<EdgeSummary> _connectionsTo = new List<EdgeSummary>();

        public NodesViewModel(KnowledgeWorkspace workspace, IMessageService messages)
            : base(workspace, messages)
        {
        }

        public override string Title
        {
            get { return "Nodes"; }
        }

        public string Name
        {
            get { return _name; }
            set { SetProperty(ref _name, value ?? string.Empty); }
        }

        /// <summary>The node's value, if any. Unicode, so Armenian text is kept.</summary>
        public string Data
        {
            get { return _data; }
            set { SetProperty(ref _data, value ?? string.Empty); }
        }

        public IReadOnlyList<Choice> GraphChoices
        {
            get { return _graphChoices; }
            private set { SetProperty(ref _graphChoices, value); }
        }

        public Choice? SelectedGraph
        {
            get { return _selectedGraph; }
            set { SetProperty(ref _selectedGraph, value); }
        }

        public IReadOnlyList<AttributeChoice> Attributes
        {
            get { return _attributes; }
            private set { SetProperty(ref _attributes, value); }
        }

        /// <summary>Each usable direction leaving this node: where it goes, its type and weight.</summary>
        public IReadOnlyList<EdgeSummary> ConnectionsFrom
        {
            get { return _connectionsFrom; }
            private set { SetProperty(ref _connectionsFrom, value); }
        }

        /// <summary>Each usable direction arriving at this node: where it comes from, its type and weight.</summary>
        public IReadOnlyList<EdgeSummary> ConnectionsTo
        {
            get { return _connectionsTo; }
            private set { SetProperty(ref _connectionsTo, value); }
        }

        protected override string NewItemName
        {
            get { return "New node"; }
        }

        protected override IEnumerable<ListItem> CreateItems(KnowledgeBase knowledgeBase)
        {
            return knowledgeBase.Nodes
                .OrderBy(node => node.Id.Value)
                .Select(node => new ListItem(node.Id.Value, node.Name, knowledgeBase.GetGraph(node.GraphId).Name));
        }

        protected override void ShowItem(KnowledgeBase knowledgeBase, int id)
        {
            Node node = knowledgeBase.GetNode(new NodeId(id));
            Name = node.Name;
            Data = node.Data ?? string.Empty;
            GraphChoices = CreateGraphChoices(knowledgeBase);
            SelectedGraph = GraphChoices.FirstOrDefault(choice => choice.Id == node.GraphId.Value);
            Attributes = AttributeChoices.Create(knowledgeBase, node.AttributeIds);

            List<EdgeSummary> from = new List<EdgeSummary>();
            List<EdgeSummary> to = new List<EdgeSummary>();
            foreach (Connection connection in knowledgeBase.GetConnectionsOfNode(node.Id).OrderBy(connection => connection.Id.Value))
            {
                NodeId otherId = connection.NodeAId == node.Id ? connection.NodeBId : connection.NodeAId;
                string other = KnowledgeLabels.Node(knowledgeBase, otherId);

                Edge? outgoing = knowledgeBase.GetEdgeFrom(connection, node.Id);
                if (outgoing != null)
                {
                    from.Add(new EdgeSummary(connection.Id.Value, other, outgoing.Type.Name, outgoing.Weight.Value));
                }

                Edge? incoming = knowledgeBase.GetEdgeFrom(connection, otherId);
                if (incoming != null)
                {
                    to.Add(new EdgeSummary(connection.Id.Value, other, incoming.Type.Name, incoming.Weight.Value));
                }
            }

            ConnectionsFrom = from;
            ConnectionsTo = to;
        }

        protected override void ShowNewItem(KnowledgeBase knowledgeBase)
        {
            Name = string.Empty;
            Data = string.Empty;
            GraphChoices = CreateGraphChoices(knowledgeBase);
            SelectedGraph = GraphChoices.Count == 0 ? null : GraphChoices[0];
            Attributes = AttributeChoices.Create(knowledgeBase, new HashSet<AttributeId>());
            ConnectionsFrom = new List<EdgeSummary>();
            ConnectionsTo = new List<EdgeSummary>();
        }

        protected override void ClearForm()
        {
            ShowNewItem(Workspace.Current);
            SelectedGraph = null;
        }

        protected override string? ValidateForm()
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                return "The node needs a name.";
            }

            if (IsNew && SelectedGraph?.Id == null)
            {
                return "Choose the graph the node belongs to (create a graph first if there is none).";
            }

            return null;
        }

        protected override int AddItem(KnowledgeBase knowledgeBase)
        {
            GraphId graphId = new GraphId(SelectedGraph!.Id!.Value);
            return knowledgeBase.AddNode(graphId, Name.Trim(), KnowledgeLabels.OrNull(Data), AttributeChoices.Selected(Attributes)).Id.Value;
        }

        protected override void UpdateItem(KnowledgeBase knowledgeBase, int id)
        {
            knowledgeBase.UpdateNode(new NodeId(id), Name.Trim(), KnowledgeLabels.OrNull(Data), AttributeChoices.Selected(Attributes));
        }

        protected override void RemoveItem(KnowledgeBase knowledgeBase, int id)
        {
            knowledgeBase.RemoveNode(new NodeId(id));
        }

        private static List<Choice> CreateGraphChoices(KnowledgeBase knowledgeBase)
        {
            return knowledgeBase.Graphs
                .OrderBy(graph => graph.Id.Value)
                .Select(graph => new Choice(graph.Id.Value, graph.Name))
                .ToList();
        }
    }
}
