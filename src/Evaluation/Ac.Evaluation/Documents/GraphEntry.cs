namespace Ac.Evaluation.Documents
{
    /// <summary>A graph with an entry node of the same name, and optionally "IS A" a graph listed before it.</summary>
    public sealed class GraphEntry
    {
        public string Name { get; init; } = string.Empty;

        public string? Description { get; init; }

        public bool Abstract { get; init; }

        public string? IsA { get; init; }
    }
}
