using System;
using System.Collections.Generic;
using System.Linq;
using Ac.Evaluation.Answering;

namespace Ac.Evaluation.Scoring
{
    /// <summary>Scores of one run: overall, per category, and separately for determinate and undetermined questions.</summary>
    public sealed class BenchmarkResult
    {
        public BenchmarkResult(IReadOnlyList<QuestionResult> results)
        {
            ArgumentNullException.ThrowIfNull(results);
            Results = results;
        }

        public IReadOnlyList<QuestionResult> Results { get; }

        public int Correct
        {
            get { return Results.Count(r => r.Correct); }
        }

        public IReadOnlyList<CategoryScore> Categories
        {
            get
            {
                return Results
                    .GroupBy(r => r.Question.Category)
                    .Select(g => new CategoryScore(g.Key, g.Count(r => r.Correct), g.Count()))
                    .ToList();
            }
        }

        /// <summary>Questions whose key is a definite answer, and how many of them were answered correctly.</summary>
        public CategoryScore Determinate
        {
            get { return Score("all determinate", Results.Where(r => !IsUndetermined(r))); }
        }

        /// <summary>Questions whose key is "undetermined": the answerer must not invent an answer.</summary>
        public CategoryScore Undetermined
        {
            get { return Score("all undetermined", Results.Where(IsUndetermined)); }
        }

        private static bool IsUndetermined(QuestionResult result)
        {
            return string.Equals(result.Question.Answer, AnswerWords.Undetermined, StringComparison.OrdinalIgnoreCase);
        }

        private static CategoryScore Score(string name, IEnumerable<QuestionResult> results)
        {
            List<QuestionResult> list = results.ToList();
            return new CategoryScore(name, list.Count(r => r.Correct), list.Count);
        }
    }
}
