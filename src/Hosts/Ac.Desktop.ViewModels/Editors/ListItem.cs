namespace Ac.Desktop.ViewModels.Editors
{
    /// <summary>One row of an editor's side list. A row without an id is a new item that has not been saved yet.</summary>
    public sealed class ListItem
    {
        public ListItem(int? id, string name, string? detail)
        {
            Id = id;
            Name = name;
            Detail = detail;
        }

        public int? Id { get; }

        public string Name { get; }

        /// <summary>Secondary text shown next to the name, such as the id or the owning graph.</summary>
        public string? Detail { get; }

        public bool IsNew
        {
            get { return Id == null; }
        }

        public override string ToString()
        {
            return Detail == null ? Name : Name + " (" + Detail + ")";
        }
    }
}
