using System.Collections.Generic;
using System.Linq;
using Ac.Desktop.ViewModels.Services;
using Ac.Desktop.ViewModels.Workspace;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;

namespace Ac.Desktop.ViewModels.Editors.Graphs
{
    /// <summary>
    /// The Graphs screen: name, description, abstract flag and entry node, with the graph's nodes and
    /// connections listed read-only. The entry node is chosen among the graph's own nodes, so a new graph gets
    /// one after its first node is added. Once set, the kernel can move it but not remove it.
    /// </summary>
    public sealed class GraphsViewModel : EditorViewModel
    {
        private string _name = string.Empty;
        private string _description = string.Empty;
        private bool _isAbstract;
        private IReadOnlyList<Choice> _entryNodeChoices = new List<Choice>();
        private Choice? _selectedEntryNode;
        private IReadOnlyList<ListItem> _nodes = new List<ListItem>();
        private IReadOnlyList<ConnectionSummary> _connections = new List<ConnectionSummary>();

        public GraphsViewModel(KnowledgeWorkspace workspace, IMessageService messages)
            : base(workspace, messages)
        {
        }

        public override string Title
        {
            get { return "Graphs"; }
        }

        public string Name
        {
            get { return _name; }
            set { SetProperty(ref _name, value ?? string.Empty); }
        }

        public string Description
        {
            get { return _description; }
            set { SetProperty(ref _description, value ?? string.Empty); }
        }

        public bool IsAbstract
        {
            get { return _isAbstract; }
            set { SetProperty(ref _isAbstract, value); }
        }

        /// <summary>The graph's own nodes; "(none)" is offered only while the graph has no entry node.</summary>
        public IReadOnlyList<Choice> EntryNodeChoices
        {
            get { return _entryNodeChoices; }
            private set { SetProperty(ref _entryNodeChoices, value); }
        }

        public Choice? SelectedEntryNode
        {
            get { return _selectedEntryNode; }
            set { SetProperty(ref _selectedEntryNode, value); }
        }

        public IReadOnlyList<ListItem> Nodes
        {
            get { return _nodes; }
            private set { SetProperty(ref _nodes, value); }
        }

        public IReadOnlyList<ConnectionSummary> Connections
        {
            get { return _connections; }
            private set { SetProperty(ref _connections, value); }
        }

        protected override string NewItemName
        {
            get { return "New graph"; }
        }

        protected override IEnumerable<ListItem> CreateItems(KnowledgeBase knowledgeBase)
        {
            return knowledgeBase.Graphs
                .OrderBy(graph => graph.Id.Value)
                .Select(graph => new ListItem(graph.Id.Value, graph.Name, graph.IsAbstract ? "abstract" : "#" + graph.Id.Value));
        }

        protected override void ShowItem(KnowledgeBase knowledgeBase, int id)
        {
            Graph graph = knowledgeBase.GetGraph(new GraphId(id));
            Name = graph.Name;
            Description = graph.Description ?? string.Empty;
            IsAbstract = graph.IsAbstract;

            IReadOnlyList<Node> nodes = knowledgeBase.GetNodesOfGraph(graph.Id).OrderBy(node => node.Id.Value).ToList();
            List<Choice> choices = new List<Choice>();
            if (graph.EntryNodeId == null)
            {
                choices.Add(Choice.None());
            }

            choices.AddRange(nodes.Select(node => new Choice(node.Id.Value, node.Name)));
            EntryNodeChoices = choices;
            SelectedEntryNode = choices.FirstOrDefault(choice => choice.Id == graph.EntryNodeId?.Value);

            Nodes = nodes.Select(node => new ListItem(node.Id.Value, node.Name, node.Data)).ToList();
            Connections = knowledgeBase.Connections
                .Where(connection => connection.GraphId == graph.Id)
                .Select(connection => KnowledgeLabels.Summary(knowledgeBase, connection))
                .ToList();
        }

        protected override void ShowNewItem(KnowledgeBase knowledgeBase)
        {
            Name = string.Empty;
            Description = string.Empty;
            IsAbstract = false;
            EntryNodeChoices = new List<Choice>();
            SelectedEntryNode = null;
            Nodes = new List<ListItem>();
            Connections = new List<ConnectionSummary>();
        }

        protected override void ClearForm()
        {
            ShowNewItem(Workspace.Current);
        }

        protected override string? ValidateForm()
        {
            return string.IsNullOrWhiteSpace(Name) ? "The graph needs a name." : null;
        }

        protected override int AddItem(KnowledgeBase knowledgeBase)
        {
            return knowledgeBase.AddGraph(Name.Trim(), KnowledgeLabels.OrNull(Description), IsAbstract).Id.Value;
        }

        protected override void UpdateItem(KnowledgeBase knowledgeBase, int id)
        {
            GraphId graphId = new GraphId(id);
            Graph graph = knowledgeBase.UpdateGraph(graphId, Name.Trim(), KnowledgeLabels.OrNull(Description), IsAbstract);

            int? entryNodeId = SelectedEntryNode?.Id;
            if (entryNodeId != null && graph.EntryNodeId?.Value != entryNodeId)
            {
                knowledgeBase.SetEntryNode(graphId, new NodeId(entryNodeId.Value));
            }
        }

        protected override void RemoveItem(KnowledgeBase knowledgeBase, int id)
        {
            knowledgeBase.RemoveGraph(new GraphId(id));
        }
    }
}
