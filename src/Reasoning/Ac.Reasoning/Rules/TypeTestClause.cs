namespace Ac.Reasoning.Rules
{
    /// <summary><c>x:G</c>: the graph that x stands for IS A G, directly or transitively.</summary>
    public sealed class TypeTestClause : RuleClause
    {
        public TypeTestClause(RuleTerm term, string graphName, string text, int position)
            : base(text, position)
        {
            Term = term;
            GraphName = graphName;
        }

        public RuleTerm Term { get; }

        public string GraphName { get; }
    }
}
