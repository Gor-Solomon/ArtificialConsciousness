namespace Ac.Evaluation.Documents
{
    /// <summary>
    /// One benchmark question. <see cref="Text"/> is what a language model is asked; <see cref="Query"/> is the same
    /// question in structured form for the reasoner; <see cref="Answer"/> is the key.
    /// </summary>
    public sealed class QuestionEntry
    {
        public string Id { get; init; } = string.Empty;

        public string Category { get; init; } = string.Empty;

        public string Text { get; init; } = string.Empty;

        public QueryEntry Query { get; init; } = new QueryEntry();

        public string Answer { get; init; } = string.Empty;
    }
}
