using System;
using System.Collections.Generic;

namespace Ac.Evaluation.Documents
{
    /// <summary>The questions and answer key, as stored in questions.json.</summary>
    public sealed class QuestionSetDocument
    {
        public string Version { get; init; } = string.Empty;

        public string Description { get; init; } = string.Empty;

        public IReadOnlyList<QuestionEntry> Questions { get; init; } = Array.Empty<QuestionEntry>();
    }
}
