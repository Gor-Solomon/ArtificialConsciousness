using System.Collections.Generic;
using System.Linq;
using Ac.Desktop.ViewModels.Services;
using Ac.Desktop.ViewModels.Workspace;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;

namespace Ac.Desktop.ViewModels.Editors.ConnectionTypes
{
    /// <summary>The Connection Types screen: name, rule and attributes (for example IS A, transitive).</summary>
    public sealed class ConnectionTypesViewModel : EditorViewModel
    {
        private string _name = string.Empty;
        private string _rule = string.Empty;
        private IReadOnlyList<AttributeChoice> _attributes = new List<AttributeChoice>();

        public ConnectionTypesViewModel(KnowledgeWorkspace workspace, IMessageService messages)
            : base(workspace, messages)
        {
        }

        public override string Title
        {
            get { return "Connection Types"; }
        }

        public string Name
        {
            get { return _name; }
            set { SetProperty(ref _name, value ?? string.Empty); }
        }

        /// <summary>Stored as written; rules are evaluated in a later milestone (ADR 0004).</summary>
        public string Rule
        {
            get { return _rule; }
            set { SetProperty(ref _rule, value ?? string.Empty); }
        }

        public IReadOnlyList<AttributeChoice> Attributes
        {
            get { return _attributes; }
            private set { SetProperty(ref _attributes, value); }
        }

        protected override string NewItemName
        {
            get { return "New connection type"; }
        }

        protected override IEnumerable<ListItem> CreateItems(KnowledgeBase knowledgeBase)
        {
            return knowledgeBase.ConnectionTypes
                .OrderBy(type => type.Id.Value)
                .Select(type => new ListItem(type.Id.Value, type.Name, "#" + type.Id.Value));
        }

        protected override void ShowItem(KnowledgeBase knowledgeBase, int id)
        {
            ConnectionType type = knowledgeBase.GetConnectionType(new ConnectionTypeId(id));
            Name = type.Name;
            Rule = type.Rule ?? string.Empty;
            Attributes = AttributeChoices.Create(knowledgeBase, type.AttributeIds);
        }

        protected override void ShowNewItem(KnowledgeBase knowledgeBase)
        {
            Name = string.Empty;
            Rule = string.Empty;
            Attributes = AttributeChoices.Create(knowledgeBase, new HashSet<AttributeId>());
        }

        protected override void ClearForm()
        {
            ShowNewItem(Workspace.Current);
        }

        protected override string? ValidateForm()
        {
            return string.IsNullOrWhiteSpace(Name) ? "The connection type needs a name." : null;
        }

        protected override int AddItem(KnowledgeBase knowledgeBase)
        {
            return knowledgeBase.AddConnectionType(Name.Trim(), KnowledgeLabels.OrNull(Rule), AttributeChoices.Selected(Attributes)).Id.Value;
        }

        protected override void UpdateItem(KnowledgeBase knowledgeBase, int id)
        {
            knowledgeBase.UpdateConnectionType(new ConnectionTypeId(id), Name.Trim(), KnowledgeLabels.OrNull(Rule), AttributeChoices.Selected(Attributes));
        }

        protected override void RemoveItem(KnowledgeBase knowledgeBase, int id)
        {
            knowledgeBase.RemoveConnectionType(new ConnectionTypeId(id));
        }
    }
}
