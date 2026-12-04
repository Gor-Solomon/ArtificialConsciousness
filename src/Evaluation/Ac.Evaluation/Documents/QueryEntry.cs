namespace Ac.Evaluation.Documents
{
    /// <summary>
    /// A structured question. <see cref="Kind"/> is one of <see cref="QueryKinds"/>; <see cref="Name"/> is the property
    /// or connection type, and <see cref="Target"/> the second graph, where the kind needs them.
    /// </summary>
    public sealed class QueryEntry
    {
        public string Kind { get; init; } = string.Empty;

        public string Subject { get; init; } = string.Empty;

        public string? Name { get; init; }

        public string? Target { get; init; }
    }
}
