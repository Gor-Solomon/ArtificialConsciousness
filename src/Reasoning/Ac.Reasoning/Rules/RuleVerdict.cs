namespace Ac.Reasoning.Rules
{
    /// <summary>The result of evaluating a rule for two nodes, with the reason (ADR 0004).</summary>
    public sealed class RuleVerdict
    {
        public RuleVerdict(RuleOutcome outcome, RuleClause? failingClause, string reason)
        {
            Outcome = outcome;
            FailingClause = failingClause;
            Reason = reason;
        }

        public RuleOutcome Outcome { get; }

        /// <summary>The first clause that did not hold, or null when the rule holds.</summary>
        public RuleClause? FailingClause { get; }

        /// <summary>What was compared, in words, for example "a.Mother is Anna, b.Mother is Maria".</summary>
        public string Reason { get; }

        public bool Holds
        {
            get { return Outcome == RuleOutcome.Holds; }
        }
    }
}
