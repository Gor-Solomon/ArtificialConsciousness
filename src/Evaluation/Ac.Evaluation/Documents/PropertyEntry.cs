namespace Ac.Evaluation.Documents
{
    /// <summary>
    /// "Graph Have A Name = Value". With <see cref="Overrides"/>, the connection overrides the one the graph would
    /// otherwise inherit for the same name.
    /// </summary>
    public sealed class PropertyEntry
    {
        public string Graph { get; init; } = string.Empty;

        public string Name { get; init; } = string.Empty;

        public string? Value { get; init; }

        public bool Overrides { get; init; }
    }
}
