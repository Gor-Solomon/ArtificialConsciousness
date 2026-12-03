namespace Ac.Reasoning.Answers
{
    public enum AnswerStatus
    {
        /// <summary>The answer follows from stored connections.</summary>
        Determined,

        /// <summary>Nothing stored supports an answer either way. This is never "false".</summary>
        Undetermined,

        /// <summary>More than one connection at the same inheritance level supplies the property.</summary>
        Ambiguous,
    }
}
