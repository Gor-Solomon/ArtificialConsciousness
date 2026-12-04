using System.Collections.Generic;

namespace Ac.Reasoning.Rules
{
    /// <summary>A parsed rule: clauses joined by <c>&amp;</c>.</summary>
    public sealed class RuleExpression
    {
        public RuleExpression(string text, IReadOnlyList<RuleClause> clauses)
        {
            Text = text;
            Clauses = clauses;
        }

        public string Text { get; }

        public IReadOnlyList<RuleClause> Clauses { get; }
    }
}
