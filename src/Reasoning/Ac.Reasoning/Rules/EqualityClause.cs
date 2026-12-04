namespace Ac.Reasoning.Rules
{
    /// <summary><c>l = r</c>: both sides resolve to the same node.</summary>
    public sealed class EqualityClause : RuleClause
    {
        public EqualityClause(RuleTerm left, RuleTerm right, string text, int position)
            : base(text, position)
        {
            Left = left;
            Right = right;
        }

        public RuleTerm Left { get; }

        public RuleTerm Right { get; }
    }
}
