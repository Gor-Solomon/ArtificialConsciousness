namespace Ac.Cli.Parsing
{
    /// <summary>
    /// A parsed question. For <see cref="QuestionKind.IsA"/>, <see cref="Term"/> is the target graph;
    /// for <see cref="QuestionKind.Property"/>, it is the property name; for <see cref="QuestionKind.Relation"/>,
    /// it is the connection type and <see cref="Other"/> is the second graph.
    /// </summary>
    public sealed class Question
    {
        public Question(QuestionKind kind, string subject, string term)
            : this(kind, subject, term, null)
        {
        }

        public Question(QuestionKind kind, string subject, string term, string? other)
        {
            Kind = kind;
            Subject = subject;
            Term = term;
            Other = other;
        }

        public QuestionKind Kind { get; }

        public string Subject { get; }

        public string Term { get; }

        /// <summary>Y in "are X and Y related by R"; null for the other kinds.</summary>
        public string? Other { get; }
    }
}
