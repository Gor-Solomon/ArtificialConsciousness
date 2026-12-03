namespace Ac.Cli.Parsing
{
    /// <summary>
    /// A parsed question. For <see cref="QuestionKind.IsA"/>, <see cref="Term"/> is the target graph;
    /// for <see cref="QuestionKind.Property"/>, it is the property name.
    /// </summary>
    public sealed class Question
    {
        public Question(QuestionKind kind, string subject, string term)
        {
            Kind = kind;
            Subject = subject;
            Term = term;
        }

        public QuestionKind Kind { get; }

        public string Subject { get; }

        public string Term { get; }
    }
}
