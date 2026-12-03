using Ac.Desktop.ViewModels.Mvvm;

namespace Ac.Desktop.ViewModels.Editors
{
    /// <summary>An attribute shown as a check box on the Nodes and Connection Types screens.</summary>
    public sealed class AttributeChoice : ObservableObject
    {
        private bool _isSelected;

        public AttributeChoice(int id, string name, bool isSelected)
        {
            Id = id;
            Name = name;
            _isSelected = isSelected;
        }

        public int Id { get; }

        public string Name { get; }

        public bool IsSelected
        {
            get { return _isSelected; }
            set { SetProperty(ref _isSelected, value); }
        }

        /// <summary>What screen readers announce for the check box.</summary>
        public override string ToString()
        {
            return Name;
        }
    }
}
