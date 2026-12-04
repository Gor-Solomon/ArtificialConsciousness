using System;
using System.Collections.Generic;
using Ac.Evaluation.Answering;
using Ac.Evaluation.Documents;

namespace Ac.Evaluation.Scoring
{
    /// <summary>Asks every question and compares the answer with the key, ignoring case and surrounding spaces.</summary>
    public static class BenchmarkRunner
    {
        public static BenchmarkResult Run(IEnumerable<QuestionEntry> questions, IAnswerer answerer)
        {
            ArgumentNullException.ThrowIfNull(questions);
            ArgumentNullException.ThrowIfNull(answerer);

            List<QuestionResult> results = new List<QuestionResult>();
            foreach (QuestionEntry question in questions)
            {
                string given = (answerer.Answer(question) ?? string.Empty).Trim();
                bool correct = string.Equals(given, question.Answer.Trim(), StringComparison.OrdinalIgnoreCase);
                results.Add(new QuestionResult(question, given, correct));
            }

            return new BenchmarkResult(results);
        }
    }
}
