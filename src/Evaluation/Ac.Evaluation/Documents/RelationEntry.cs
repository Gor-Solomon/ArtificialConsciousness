namespace Ac.Evaluation.Documents
{
    /// <summary>A one-way connection between the entry nodes of two graphs, stored in the "from" graph.</summary>
    public sealed class RelationEntry
    {
        public string From { get; init; } = string.Empty;

        public string Type { get; init; } = string.Empty;

        public string To { get; init; } = string.Empty;

        public decimal Weight { get; init; } = 100m;
    }
}
