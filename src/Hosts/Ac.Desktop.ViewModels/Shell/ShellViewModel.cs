using System;
using System.Globalization;
using Ac.Desktop.ViewModels.Editors;
using Ac.Desktop.ViewModels.Editors.Attributes;
using Ac.Desktop.ViewModels.Editors.Connections;
using Ac.Desktop.ViewModels.Editors.ConnectionTypes;
using Ac.Desktop.ViewModels.Editors.Graphs;
using Ac.Desktop.ViewModels.Editors.Nodes;
using Ac.Desktop.ViewModels.Mvvm;
using Ac.Desktop.ViewModels.Services;
using Ac.Desktop.ViewModels.Workspace;
using Ac.Knowledge.Aggregates;

namespace Ac.Desktop.ViewModels.Shell
{
    /// <summary>
    /// The main window: a button per editor screen, as in 2019, and the "Start new session" Agent/User panel,
    /// which is kept for the agents that come after the migration.
    /// </summary>
    public sealed class ShellViewModel : ObservableObject
    {
        private readonly KnowledgeWorkspace _workspace;
        private readonly IDialogService _dialogs;
        private string _agentText = string.Empty;
        private string _userText = string.Empty;
        private string _summary = string.Empty;

        public ShellViewModel(KnowledgeWorkspace workspace, IDialogService dialogs)
        {
            ArgumentNullException.ThrowIfNull(workspace);
            ArgumentNullException.ThrowIfNull(dialogs);

            _workspace = workspace;
            _dialogs = dialogs;
            _workspace.Changed += OnWorkspaceChanged;

            OpenGraphsCommand = new RelayCommand(Open<GraphsViewModel>);
            OpenNodesCommand = new RelayCommand(Open<NodesViewModel>);
            OpenConnectionsCommand = new RelayCommand(Open<ConnectionsViewModel>);
            OpenConnectionTypesCommand = new RelayCommand(Open<ConnectionTypesViewModel>);
            OpenAttributesCommand = new RelayCommand(Open<AttributesViewModel>);
            StartSessionCommand = new RelayCommand(StartSession);

            UpdateSummary();
        }

        public RelayCommand OpenGraphsCommand { get; }

        public RelayCommand OpenNodesCommand { get; }

        public RelayCommand OpenConnectionsCommand { get; }

        public RelayCommand OpenConnectionTypesCommand { get; }

        public RelayCommand OpenAttributesCommand { get; }

        public RelayCommand StartSessionCommand { get; }

        /// <summary>What the agent says. Read-only for the user.</summary>
        public string AgentText
        {
            get { return _agentText; }
            private set { SetProperty(ref _agentText, value); }
        }

        /// <summary>What the user types to the agent.</summary>
        public string UserText
        {
            get { return _userText; }
            set { SetProperty(ref _userText, value ?? string.Empty); }
        }

        /// <summary>Counts of what is in the database, for the status bar.</summary>
        public string Summary
        {
            get { return _summary; }
            private set { SetProperty(ref _summary, value); }
        }

        private void Open<TEditor>()
            where TEditor : EditorViewModel
        {
            _dialogs.ShowEditor<TEditor>();
        }

        private void StartSession()
        {
            UserText = string.Empty;
            AgentText = "Session started at " + DateTime.Now.ToString("HH:mm", CultureInfo.InvariantCulture) + "."
                + Environment.NewLine
                + "No agent is running yet: the agents are the next milestone, and this panel is kept for them.";
        }

        private void OnWorkspaceChanged(object? sender, EventArgs e)
        {
            UpdateSummary();
        }

        private void UpdateSummary()
        {
            if (!_workspace.IsLoaded)
            {
                Summary = "Not loaded";
                return;
            }

            KnowledgeBase knowledgeBase = _workspace.Current;
            Summary = knowledgeBase.Graphs.Count + " graphs · "
                + knowledgeBase.Nodes.Count + " nodes · "
                + knowledgeBase.Connections.Count + " connections · "
                + knowledgeBase.ConnectionTypes.Count + " connection types · "
                + knowledgeBase.Attributes.Count + " attributes";
        }
    }
}
