namespace Ac.Evaluation.Answering
{
    /// <summary>The fixed answers of the benchmark, besides values and graph names.</summary>
    public static class AnswerWords
    {
        public const string Yes = "yes";

        /// <summary>Nothing stored decides the question, including when the stored evidence conflicts.</summary>
        public const string Undetermined = "undetermined";

        public const string Allowed = "allowed";

        public const string Refused = "refused";
    }
}
