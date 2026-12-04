namespace Ac.Reasoning.Rules
{
    /// <summary>One clause of a rule. A rule holds when every clause holds.</summary>
    public abstract class RuleClause
    {
        protected RuleClause(string text, int position)
        {
            Text = text;
            Position = position;
        }

        /// <summary>The clause as written in the rule.</summary>
        public string Text { get; }

        /// <summary>Zero-based index of the clause's first character in the rule.</summary>
        public int Position { get; }
    }
}
