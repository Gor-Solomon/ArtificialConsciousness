using Ac.Evaluation.Documents;

namespace Ac.Evaluation.Scoring
{
    /// <summary>One question, the answer given, and whether it matches the key.</summary>
    public sealed class QuestionResult
    {
        public QuestionResult(QuestionEntry question, string given, bool correct)
        {
            Question = question;
            Given = given;
            Correct = correct;
        }

        public QuestionEntry Question { get; }

        public string Given { get; }

        public bool Correct { get; }
    }
}
