using System.Collections.Generic;
using System.Linq;
using Ac.Desktop.ViewModels.Services;
using Ac.Desktop.ViewModels.Workspace;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;

namespace Ac.Desktop.ViewModels.Editors.Connections
{
    /// <summary>
    /// The Connections screen: the two nodes, a type and weight for each direction (ADR 0002), the owning graph
    /// and the connection it overrides (ADR 0003). The kernel checks every rule when Save is pressed.
    /// </summary>
    public sealed class ConnectionsViewModel : EditorViewModel
    {
        private IReadOnlyList<Choice> _graphChoices = new List<Choice>();
        private IReadOnlyList<Choice> _overrideChoices = new List<Choice>();
        private IReadOnlyList<Choice> _nodeChoices = new List<Choice>();
        private IReadOnlyList<Choice> _typeChoices = new List<Choice>();
        private Choice? _selectedGraph;
        private Choice? _selectedOverride;
        private Choice? _selectedNodeA;
        private Choice? _selectedNodeB;
        private Choice? _selectedTypeAToB;
        private Choice? _selectedTypeBToA;
        private decimal _weightAToB;
        private decimal _weightBToA;

        public ConnectionsViewModel(KnowledgeWorkspace workspace, IMessageService messages)
            : base(workspace, messages)
        {
        }

        public override string Title
        {
            get { return "Connections"; }
        }

        /// <summary>"(none)" and every graph.</summary>
        public IReadOnlyList<Choice> GraphChoices
        {
            get { return _graphChoices; }
            private set { SetProperty(ref _graphChoices, value); }
        }

        /// <summary>"(none)" and every other connection.</summary>
        public IReadOnlyList<Choice> OverrideChoices
        {
            get { return _overrideChoices; }
            private set { SetProperty(ref _overrideChoices, value); }
        }

        /// <summary>Every node, labelled with its graph.</summary>
        public IReadOnlyList<Choice> NodeChoices
        {
            get { return _nodeChoices; }
            private set { SetProperty(ref _nodeChoices, value); }
        }

        public IReadOnlyList<Choice> TypeChoices
        {
            get { return _typeChoices; }
            private set { SetProperty(ref _typeChoices, value); }
        }

        public Choice? SelectedGraph
        {
            get { return _selectedGraph; }
            set { SetProperty(ref _selectedGraph, value); }
        }

        public Choice? SelectedOverride
        {
            get { return _selectedOverride; }
            set { SetProperty(ref _selectedOverride, value); }
        }

        public Choice? SelectedNodeA
        {
            get { return _selectedNodeA; }
            set { SetProperty(ref _selectedNodeA, value); }
        }

        public Choice? SelectedNodeB
        {
            get { return _selectedNodeB; }
            set { SetProperty(ref _selectedNodeB, value); }
        }

        public Choice? SelectedTypeAToB
        {
            get { return _selectedTypeAToB; }
            set { SetProperty(ref _selectedTypeAToB, value); }
        }

        public Choice? SelectedTypeBToA
        {
            get { return _selectedTypeBToA; }
            set { SetProperty(ref _selectedTypeBToA, value); }
        }

        /// <summary>0 to 100 (ADR 0001); the kernel refuses anything else.</summary>
        public decimal WeightAToB
        {
            get { return _weightAToB; }
            set { SetProperty(ref _weightAToB, value); }
        }

        public decimal WeightBToA
        {
            get { return _weightBToA; }
            set { SetProperty(ref _weightBToA, value); }
        }

        protected override string NewItemName
        {
            get { return "New connection"; }
        }

        protected override IEnumerable<ListItem> CreateItems(KnowledgeBase knowledgeBase)
        {
            return knowledgeBase.Connections
                .Select(connection => new ListItem(connection.Id.Value, KnowledgeLabels.Connection(knowledgeBase, connection), "#" + connection.Id.Value));
        }

        protected override void ShowItem(KnowledgeBase knowledgeBase, int id)
        {
            Connection connection = knowledgeBase.GetConnection(new ConnectionId(id));
            CreateChoices(knowledgeBase, connection.Id);

            SelectedGraph = Find(GraphChoices, connection.GraphId?.Value);
            SelectedOverride = Find(OverrideChoices, connection.OverridesId?.Value);
            SelectedNodeA = Find(NodeChoices, connection.NodeAId.Value);
            SelectedNodeB = Find(NodeChoices, connection.NodeBId.Value);
            SelectedTypeAToB = Find(TypeChoices, connection.AToB.TypeId.Value);
            SelectedTypeBToA = Find(TypeChoices, connection.BToA.TypeId.Value);
            WeightAToB = connection.AToB.Weight.Value;
            WeightBToA = connection.BToA.Weight.Value;
        }

        /// <summary>A new connection starts one-way: A to B at full weight, B to A typed None when that type exists.</summary>
        protected override void ShowNewItem(KnowledgeBase knowledgeBase)
        {
            CreateChoices(knowledgeBase, null);

            SelectedGraph = GraphChoices[0];
            SelectedOverride = OverrideChoices[0];
            SelectedNodeA = null;
            SelectedNodeB = null;
            SelectedTypeAToB = null;
            ConnectionType? none = knowledgeBase.FindConnectionType(ConnectionType.NoneName);
            SelectedTypeBToA = none == null ? null : Find(TypeChoices, none.Id.Value);
            WeightAToB = Weight.Max;
            WeightBToA = Weight.Min;
        }

        protected override void ClearForm()
        {
            ShowNewItem(Workspace.Current);
            SelectedGraph = null;
            SelectedOverride = null;
            SelectedTypeBToA = null;
        }

        protected override string? ValidateForm()
        {
            if (SelectedNodeA?.Id == null || SelectedNodeB?.Id == null)
            {
                return "Choose node A and node B.";
            }

            if (SelectedTypeAToB?.Id == null || SelectedTypeBToA?.Id == null)
            {
                return "Choose a connection type for each direction (use None for a direction that does not exist).";
            }

            return null;
        }

        protected override int AddItem(KnowledgeBase knowledgeBase)
        {
            Connection connection = knowledgeBase.AddConnection(
                new NodeId(SelectedNodeA!.Id!.Value),
                new NodeId(SelectedNodeB!.Id!.Value),
                new Direction(new ConnectionTypeId(SelectedTypeAToB!.Id!.Value), new Weight(WeightAToB)),
                new Direction(new ConnectionTypeId(SelectedTypeBToA!.Id!.Value), new Weight(WeightBToA)),
                ToGraphId(SelectedGraph),
                ToConnectionId(SelectedOverride));
            return connection.Id.Value;
        }

        protected override void UpdateItem(KnowledgeBase knowledgeBase, int id)
        {
            knowledgeBase.UpdateConnection(
                new ConnectionId(id),
                new NodeId(SelectedNodeA!.Id!.Value),
                new NodeId(SelectedNodeB!.Id!.Value),
                new Direction(new ConnectionTypeId(SelectedTypeAToB!.Id!.Value), new Weight(WeightAToB)),
                new Direction(new ConnectionTypeId(SelectedTypeBToA!.Id!.Value), new Weight(WeightBToA)),
                ToGraphId(SelectedGraph),
                ToConnectionId(SelectedOverride));
        }

        protected override void RemoveItem(KnowledgeBase knowledgeBase, int id)
        {
            knowledgeBase.RemoveConnection(new ConnectionId(id));
        }

        private static Choice? Find(IReadOnlyList<Choice> choices, int? id)
        {
            return choices.FirstOrDefault(choice => choice.Id == id);
        }

        private static GraphId? ToGraphId(Choice? choice)
        {
            return choice?.Id == null ? null : new GraphId(choice.Id.Value);
        }

        private static ConnectionId? ToConnectionId(Choice? choice)
        {
            return choice?.Id == null ? null : new ConnectionId(choice.Id.Value);
        }

        private void CreateChoices(KnowledgeBase knowledgeBase, ConnectionId? editing)
        {
            List<Choice> graphs = new List<Choice> { Choice.None() };
            graphs.AddRange(knowledgeBase.Graphs
                .OrderBy(graph => graph.Id.Value)
                .Select(graph => new Choice(graph.Id.Value, graph.Name)));
            GraphChoices = graphs;

            List<Choice> overrides = new List<Choice> { Choice.None() };
            overrides.AddRange(knowledgeBase.Connections
                .Where(connection => connection.Id != editing)
                .Select(connection => new Choice(connection.Id.Value, "#" + connection.Id.Value + " " + KnowledgeLabels.Connection(knowledgeBase, connection))));
            OverrideChoices = overrides;

            NodeChoices = knowledgeBase.Nodes
                .OrderBy(node => node.Id.Value)
                .Select(node => new Choice(node.Id.Value, KnowledgeLabels.Node(knowledgeBase, node.Id)))
                .ToList();

            TypeChoices = knowledgeBase.ConnectionTypes
                .OrderBy(type => type.Id.Value)
                .Select(type => new Choice(type.Id.Value, type.Name))
                .ToList();
        }
    }
}
