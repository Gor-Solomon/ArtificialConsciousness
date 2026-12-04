namespace Ac.Evaluation.Scoring
{
    public sealed class CategoryScore
    {
        public CategoryScore(string category, int correct, int total)
        {
            Category = category;
            Correct = correct;
            Total = total;
        }

        public string Category { get; }

        public int Correct { get; }

        public int Total { get; }
    }
}
