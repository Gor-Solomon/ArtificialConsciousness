using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ac.Desktop.ViewModels.Mvvm;
using Ac.Desktop.ViewModels.Services;
using Ac.Desktop.ViewModels.Workspace;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Exceptions;

namespace Ac.Desktop.ViewModels.Editors
{
    /// <summary>
    /// What the five 2019 editor screens share: a filterable side list with New and Delete, a form for the
    /// selected item, and Save. New adds an unsaved row at the top of the list; Save adds or updates it through
    /// the kernel and writes the database at once; Delete asks first, then removes and writes. A change the
    /// kernel refuses is shown with the kernel's own message, and nothing is saved.
    /// </summary>
    public abstract class EditorViewModel : ObservableObject
    {
        private readonly List<ListItem> _allItems = new List<ListItem>();
        private ListItem? _selectedItem;
        private ListItem? _draft;
        private string _filterText = string.Empty;
        private bool _isRefreshing;

        protected EditorViewModel(KnowledgeWorkspace workspace, IMessageService messages)
        {
            ArgumentNullException.ThrowIfNull(workspace);
            ArgumentNullException.ThrowIfNull(messages);

            Workspace = workspace;
            Messages = messages;
            Items = new ObservableCollection<ListItem>();
            NewCommand = new RelayCommand(CreateDraft, () => _draft == null);
            SaveCommand = new AsyncRelayCommand(SaveAsync, () => _selectedItem != null && CanSaveSelected);
            DeleteCommand = new AsyncRelayCommand(DeleteAsync, () => _selectedItem != null && CanDeleteSelected);
        }

        /// <summary>The window title, for example "Graphs".</summary>
        public abstract string Title { get; }

        public ObservableCollection<ListItem> Items { get; }

        public RelayCommand NewCommand { get; }

        public AsyncRelayCommand SaveCommand { get; }

        public AsyncRelayCommand DeleteCommand { get; }

        public ListItem? SelectedItem
        {
            get { return _selectedItem; }
            set
            {
                if (_isRefreshing || !SetProperty(ref _selectedItem, value))
                {
                    return;
                }

                ShowSelected();
            }
        }

        public bool HasSelection
        {
            get { return _selectedItem != null; }
        }

        /// <summary>True while the selected item is a new one that has not been saved.</summary>
        public bool IsNew
        {
            get { return _selectedItem != null && _selectedItem.IsNew; }
        }

        /// <summary>Shows only the items whose name contains this text, ignoring case.</summary>
        public string FilterText
        {
            get { return _filterText; }
            set
            {
                if (SetProperty(ref _filterText, value ?? string.Empty))
                {
                    ApplyFilter();
                }
            }
        }

        protected KnowledgeWorkspace Workspace { get; }

        protected IMessageService Messages { get; }

        /// <summary>Text for the unsaved row that New adds, for example "New graph".</summary>
        protected abstract string NewItemName { get; }

        /// <summary>False for items the kernel never lets change, such as the built-in attributes.</summary>
        protected virtual bool CanSaveSelected
        {
            get { return true; }
        }

        protected virtual bool CanDeleteSelected
        {
            get { return true; }
        }

        /// <summary>Rebuilds the list from the saved knowledge base and selects the first item. Called each time the screen opens.</summary>
        public void Refresh()
        {
            _draft = null;
            RebuildItems(null);
        }

        /// <summary>The side list, in display order.</summary>
        protected abstract IEnumerable<ListItem> CreateItems(KnowledgeBase knowledgeBase);

        /// <summary>Fills the form from a saved item.</summary>
        protected abstract void ShowItem(KnowledgeBase knowledgeBase, int id);

        /// <summary>Fills the form with the defaults for a new item.</summary>
        protected abstract void ShowNewItem(KnowledgeBase knowledgeBase);

        /// <summary>Empties the form when nothing is selected.</summary>
        protected abstract void ClearForm();

        /// <summary>Checks the form before the kernel sees it, for what the kernel treats as a programming error (a blank name, no selection).</summary>
        /// <returns>A message for the user, or null when the form can be saved.</returns>
        protected abstract string? ValidateForm();

        /// <summary>Adds the new item from the form to <paramref name="knowledgeBase"/>.</summary>
        /// <returns>The new item's id.</returns>
        protected abstract int AddItem(KnowledgeBase knowledgeBase);

        protected abstract void UpdateItem(KnowledgeBase knowledgeBase, int id);

        protected abstract void RemoveItem(KnowledgeBase knowledgeBase, int id);

        /// <summary>Re-evaluates Save and Delete; call when a property that <see cref="CanSaveSelected"/> reads changes.</summary>
        protected void NotifyCommandsChanged()
        {
            NewCommand.NotifyCanExecuteChanged();
            SaveCommand.NotifyCanExecuteChanged();
            DeleteCommand.NotifyCanExecuteChanged();
        }

        private void CreateDraft()
        {
            if (_draft != null)
            {
                return;
            }

            _draft = new ListItem(null, NewItemName, null);
            FilterText = string.Empty;
            Items.Insert(0, _draft);
            SelectedItem = _draft;
        }

        private async Task SaveAsync()
        {
            ListItem? item = _selectedItem;
            if (item == null)
            {
                return;
            }

            string? problem = ValidateForm();
            if (problem != null)
            {
                await Messages.ShowErrorAsync(Title, problem);
                return;
            }

            try
            {
                int savedId = await Workspace.ChangeAsync(
                    knowledgeBase =>
                    {
                        if (item.Id == null)
                        {
                            return AddItem(knowledgeBase);
                        }

                        UpdateItem(knowledgeBase, item.Id.Value);
                        return item.Id.Value;
                    },
                    CancellationToken.None);

                _draft = null;
                RebuildItems(savedId);
            }
            catch (DomainException exception)
            {
                await Messages.ShowErrorAsync(Title, exception.Message);
            }
            catch (PersistenceFailedException exception)
            {
                await Messages.ShowErrorAsync(Title, exception.Message);
            }
        }

        private async Task DeleteAsync()
        {
            ListItem? item = _selectedItem;
            if (item == null)
            {
                return;
            }

            if (item.Id == null)
            {
                _draft = null;
                RebuildItems(null);
                return;
            }

            bool confirmed = await Messages.ConfirmAsync(Title, "Delete '" + item.Name + "'? This changes the database at once.");
            if (!confirmed)
            {
                return;
            }

            try
            {
                int id = item.Id.Value;
                await Workspace.ChangeAsync(
                    knowledgeBase =>
                    {
                        RemoveItem(knowledgeBase, id);
                        return id;
                    },
                    CancellationToken.None);

                RebuildItems(null);
            }
            catch (DomainException exception)
            {
                await Messages.ShowErrorAsync(Title, exception.Message);
            }
            catch (PersistenceFailedException exception)
            {
                await Messages.ShowErrorAsync(Title, exception.Message);
            }
        }

        private void RebuildItems(int? selectId)
        {
            _allItems.Clear();
            if (_draft != null)
            {
                _allItems.Add(_draft);
            }

            _allItems.AddRange(CreateItems(Workspace.Current));
            ApplyFilter();

            ListItem? toSelect = selectId == null
                ? Items.FirstOrDefault()
                : Items.FirstOrDefault(item => item.Id == selectId) ?? Items.FirstOrDefault();
            SelectItem(toSelect);
        }

        private void ApplyFilter()
        {
            ListItem? previous = _selectedItem;

            _isRefreshing = true;
            try
            {
                Items.Clear();
                foreach (ListItem item in _allItems)
                {
                    bool visible = item.IsNew
                        || _filterText.Length == 0
                        || item.Name.Contains(_filterText, StringComparison.OrdinalIgnoreCase);
                    if (visible)
                    {
                        Items.Add(item);
                    }
                }
            }
            finally
            {
                _isRefreshing = false;
            }

            if (previous == null)
            {
                return;
            }

            if (Items.Contains(previous))
            {
                // Clearing the list made the list box write null to SelectedItem, which was ignored above.
                // Tell it to show the selection again; the form keeps any unsaved edits.
                OnPropertyChanged(nameof(SelectedItem));
            }
            else
            {
                SelectedItem = null;
            }
        }

        private void SelectItem(ListItem? item)
        {
            if (ReferenceEquals(_selectedItem, item))
            {
                // Same row, but the knowledge base may have changed under it: show it again.
                OnPropertyChanged(nameof(SelectedItem));
                ShowSelected();
                return;
            }

            SelectedItem = item;
        }

        private void ShowSelected()
        {
            ListItem? item = _selectedItem;
            if (item == null)
            {
                ClearForm();
            }
            else if (item.Id == null)
            {
                ShowNewItem(Workspace.Current);
            }
            else
            {
                ShowItem(Workspace.Current, item.Id.Value);
            }

            OnPropertyChanged(nameof(HasSelection));
            OnPropertyChanged(nameof(IsNew));
            NotifyCommandsChanged();
        }
    }
}
