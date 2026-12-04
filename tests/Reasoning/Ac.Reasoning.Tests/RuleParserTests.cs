using Ac.Knowledge.Samples;
using Ac.Reasoning.Rules;
using Xunit;

namespace Ac.Reasoning.Tests
{
    /// <summary>Milestone task 4.1: the rule language of ADR 0004.</summary>
    public class RuleParserTests
    {
        [Fact]
        public void The_thesis_Brother_rule_parses_into_four_clauses()
        {
            RuleExpression rule = RuleParser.Parse(HumanVanGogh.BrotherRule);

            Assert.Equal(4, rule.Clauses.Count);
            TypeTestClause first = Assert.IsType<TypeTestClause>(rule.Clauses[0]);
            Assert.Equal(RuleEndpoint.A, first.Term.Endpoint);
            Assert.Equal("Human", first.GraphName);
            Assert.Equal("b:Human", rule.Clauses[1].Text);
            EqualityClause third = Assert.IsType<EqualityClause>(rule.Clauses[2]);
            Assert.Equal("a.Mother", third.Left.ToString());
            Assert.Equal("b.Mother", third.Right.ToString());
            Assert.Equal("a.Father = b.Father", rule.Clauses[3].Text);
            Assert.Equal(HumanVanGogh.BrotherRule.IndexOf("a.Father", System.StringComparison.Ordinal), rule.Clauses[3].Position);
        }

        [Fact]
        public void Names_with_spaces_are_quoted()
        {
            RuleExpression rule = RuleParser.Parse("a:\"Van Gogh\" & a.\"Lives In\" = b");

            Assert.Equal("Van Gogh", Assert.IsType<TypeTestClause>(rule.Clauses[0]).GraphName);
            Assert.Equal("Lives In", Assert.IsType<EqualityClause>(rule.Clauses[1]).Left.ConnectionTypeName);
        }

        [Fact]
        public void Armenian_names_are_names()
        {
            RuleExpression rule = RuleParser.Parse("a:Մարդ");

            Assert.Equal("Մարդ", Assert.IsType<TypeTestClause>(rule.Clauses[0]).GraphName);
        }

        [Theory]
        [InlineData("", 1, "empty")]
        [InlineData("   ", 4, "empty")]
        [InlineData("a", 2, "Expected ':' or '='")]
        [InlineData("a:", 3, "graph name")]
        [InlineData("a = ", 5, "Expected a or b")]
        [InlineData("a:Human &", 10, "Expected a or b")]
        [InlineData("c:Human", 1, "Unknown endpoint 'c'")]
        [InlineData("A == B", 1, "Unknown endpoint 'A'")]
        [InlineData("a == b", 4, "Expected a or b, found '='")]
        [InlineData("a:Human | b:Human", 9, "Unexpected character '|'")]
        [InlineData("a:Human b:Human", 9, "Expected '&' or the end")]
        [InlineData("a.Mother.Father = b", 9, "Expected ':' or '='")]
        [InlineData("a:\"Van Gogh", 3, "not closed")]
        [InlineData("a.\"\" = b", 3, "empty")]
        [InlineData("a:Human & !b:Human", 11, "Unexpected character '!'")]
        public void Malformed_rules_name_the_column(string text, int column, string expected)
        {
            RuleSyntaxException exception = Assert.Throws<RuleSyntaxException>(() => RuleParser.Parse(text));

            Assert.Equal(column - 1, exception.Position);
            Assert.StartsWith("Column " + column + ":", exception.Message, System.StringComparison.Ordinal);
            Assert.Contains(expected, exception.Message, System.StringComparison.Ordinal);
        }
    }
}
