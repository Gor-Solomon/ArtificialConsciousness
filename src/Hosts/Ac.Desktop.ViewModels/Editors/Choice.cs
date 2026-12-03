namespace Ac.Desktop.ViewModels.Editors
{
    /// <summary>An entry of a drop-down list. <see cref="Id"/> is null for the "(none)" entry.</summary>
    public sealed class Choice
    {
        public const string NoneLabel = "(none)";

        public Choice(int? id, string label)
        {
            Id = id;
            Label = label;
        }

        public int? Id { get; }

        public string Label { get; }

        public static Choice None()
        {
            return new Choice(null, NoneLabel);
        }

        public override string ToString()
        {
            return Label;
        }
    }
}
