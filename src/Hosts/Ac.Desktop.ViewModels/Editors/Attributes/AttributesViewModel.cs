using System.Collections.Generic;
using System.Linq;
using Ac.Desktop.ViewModels.Services;
using Ac.Desktop.ViewModels.Workspace;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Constants;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;

namespace Ac.Desktop.ViewModels.Editors.Attributes
{
    /// <summary>The Attributes screen: name and description. The six built-in attributes are shown read-only.</summary>
    public sealed class AttributesViewModel : EditorViewModel
    {
        private string _name = string.Empty;
        private string _description = string.Empty;
        private bool _isBuiltIn;

        public AttributesViewModel(KnowledgeWorkspace workspace, IMessageService messages)
            : base(workspace, messages)
        {
        }

        public override string Title
        {
            get { return "Attributes"; }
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

        /// <summary>True for Transitive, Symmetric, Reflexive, Abstract, Instance and Entry node: part of the 2019 data contract.</summary>
        public bool IsBuiltIn
        {
            get { return _isBuiltIn; }
            private set
            {
                if (SetProperty(ref _isBuiltIn, value))
                {
                    OnPropertyChanged(nameof(IsEditable));
                }
            }
        }

        public bool IsEditable
        {
            get { return HasSelection && !_isBuiltIn; }
        }

        protected override string NewItemName
        {
            get { return "New attribute"; }
        }

        protected override bool CanSaveSelected
        {
            get { return !_isBuiltIn; }
        }

        protected override bool CanDeleteSelected
        {
            get { return !_isBuiltIn; }
        }

        protected override IEnumerable<ListItem> CreateItems(KnowledgeBase knowledgeBase)
        {
            return knowledgeBase.Attributes
                .OrderBy(attribute => attribute.Id.Value)
                .Select(attribute => new ListItem(
                    attribute.Id.Value,
                    attribute.Name,
                    BuiltInAttributes.IsBuiltIn(attribute.Id) ? "built-in" : "#" + attribute.Id.Value));
        }

        protected override void ShowItem(KnowledgeBase knowledgeBase, int id)
        {
            AttributeDescription attribute = knowledgeBase.GetAttribute(new AttributeId(id));
            Name = attribute.Name;
            Description = attribute.Description ?? string.Empty;
            IsBuiltIn = BuiltInAttributes.IsBuiltIn(attribute.Id);
            OnPropertyChanged(nameof(IsEditable));
        }

        protected override void ShowNewItem(KnowledgeBase knowledgeBase)
        {
            Name = string.Empty;
            Description = string.Empty;
            IsBuiltIn = false;
            OnPropertyChanged(nameof(IsEditable));
        }

        protected override void ClearForm()
        {
            ShowNewItem(Workspace.Current);
        }

        protected override string? ValidateForm()
        {
            return string.IsNullOrWhiteSpace(Name) ? "The attribute needs a name." : null;
        }

        protected override int AddItem(KnowledgeBase knowledgeBase)
        {
            return knowledgeBase.AddAttribute(Name.Trim(), KnowledgeLabels.OrNull(Description)).Id.Value;
        }

        protected override void UpdateItem(KnowledgeBase knowledgeBase, int id)
        {
            knowledgeBase.UpdateAttribute(new AttributeId(id), Name.Trim(), KnowledgeLabels.OrNull(Description));
        }

        protected override void RemoveItem(KnowledgeBase knowledgeBase, int id)
        {
            knowledgeBase.RemoveAttribute(new AttributeId(id));
        }
    }
}
