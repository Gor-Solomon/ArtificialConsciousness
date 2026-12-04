namespace Ac.Reasoning.Rules
{
    internal sealed class RuleToken
    {
        public RuleToken(RuleTokenKind kind, string text, int position, int length)
        {
            Kind = kind;
            Text = text;
            Position = position;
            Length = length;
        }

        public RuleTokenKind Kind { get; }

        /// <summary>The name without quotes, or the symbol.</summary>
        public string Text { get; }

        public int Position { get; }

        /// <summary>Characters the token covers in the rule, quotes included.</summary>
        public int Length { get; }

        public string Describe()
        {
            return Kind == RuleTokenKind.End ? "the end of the rule" : "'" + Text + "'";
        }
    }
}
