using System;
using System.Collections.Generic;

namespace Ac.Reasoning.Rules
{
    /// <summary>
    /// Parses the rule language of ADR 0004:
    /// <code>
    /// rule   := clause ( "&amp;" clause )*
    /// clause := term ":" name | term "=" term
    /// term   := ( "a" | "b" ) ( "." name )?
    /// name   := letters, digits and "_" | "quoted text"
    /// </code>
    /// For example <c>a:Human &amp; b:Human &amp; a.Mother = b.Mother &amp; a.Father = b.Father</c>.
    /// </summary>
    public sealed class RuleParser
    {
        private readonly string _text;
        private readonly List<RuleToken> _tokens;
        private int _index;

        private RuleParser(string text)
        {
            _text = text;
            _tokens = Tokenize(text);
        }

        /// <summary>Returns the syntax tree, or throws <see cref="RuleSyntaxException"/> naming the column.</summary>
        public static RuleExpression Parse(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            return new RuleParser(text).ParseRule();
        }

        private RuleToken Current
        {
            get { return _tokens[_index]; }
        }

        private RuleExpression ParseRule()
        {
            if (Current.Kind == RuleTokenKind.End)
            {
                throw new RuleSyntaxException(Current.Position, "The rule is empty.");
            }

            List<RuleClause> clauses = new List<RuleClause> { ParseClause() };
            while (Current.Kind == RuleTokenKind.And)
            {
                _index++;
                clauses.Add(ParseClause());
            }

            if (Current.Kind != RuleTokenKind.End)
            {
                throw new RuleSyntaxException(Current.Position, "Expected '&' or the end of the rule, found " + Current.Describe() + ".");
            }

            return new RuleExpression(_text, clauses);
        }

        private RuleClause ParseClause()
        {
            int start = Current.Position;
            RuleTerm left = ParseTerm();

            if (Current.Kind == RuleTokenKind.Colon)
            {
                _index++;
                string graphName = ExpectName("a graph name after ':'");
                return new TypeTestClause(left, graphName, ClauseText(start), start);
            }

            if (Current.Kind == RuleTokenKind.Equals)
            {
                _index++;
                RuleTerm right = ParseTerm();
                return new EqualityClause(left, right, ClauseText(start), start);
            }

            throw new RuleSyntaxException(Current.Position, "Expected ':' or '=' after '" + left + "', found " + Current.Describe() + ".");
        }

        private RuleTerm ParseTerm()
        {
            RuleToken token = Current;
            if (token.Kind != RuleTokenKind.Name)
            {
                throw new RuleSyntaxException(token.Position, "Expected a or b, found " + token.Describe() + ".");
            }

            RuleEndpoint endpoint;
            if (token.Text == "a")
            {
                endpoint = RuleEndpoint.A;
            }
            else if (token.Text == "b")
            {
                endpoint = RuleEndpoint.B;
            }
            else
            {
                throw new RuleSyntaxException(token.Position, "Unknown endpoint '" + token.Text + "'. A rule can only name a and b, the two ends of the connection.");
            }

            _index++;
            if (Current.Kind != RuleTokenKind.Dot)
            {
                return new RuleTerm(endpoint, null);
            }

            _index++;
            return new RuleTerm(endpoint, ExpectName("a connection type name after '.'"));
        }

        private string ExpectName(string what)
        {
            RuleToken token = Current;
            if (token.Kind != RuleTokenKind.Name && token.Kind != RuleTokenKind.QuotedName)
            {
                throw new RuleSyntaxException(token.Position, "Expected " + what + ", found " + token.Describe() + ".");
            }

            _index++;
            return token.Text;
        }

        /// <summary>The source text from <paramref name="start"/> to the end of the last token consumed.</summary>
        private string ClauseText(int start)
        {
            RuleToken last = _tokens[_index - 1];
            return _text.Substring(start, last.Position + last.Length - start);
        }

        private static List<RuleToken> Tokenize(string text)
        {
            List<RuleToken> tokens = new List<RuleToken>();
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (char.IsWhiteSpace(c))
                {
                    i++;
                }
                else if (IsNameCharacter(c))
                {
                    int start = i;
                    while (i < text.Length && IsNameCharacter(text[i]))
                    {
                        i++;
                    }

                    tokens.Add(new RuleToken(RuleTokenKind.Name, text.Substring(start, i - start), start, i - start));
                }
                else if (c == '"')
                {
                    int end = text.IndexOf('"', i + 1);
                    if (end < 0)
                    {
                        throw new RuleSyntaxException(i, "The quoted name is not closed.");
                    }

                    string name = text.Substring(i + 1, end - i - 1);
                    if (name.Trim().Length == 0)
                    {
                        throw new RuleSyntaxException(i, "The quoted name is empty.");
                    }

                    tokens.Add(new RuleToken(RuleTokenKind.QuotedName, name, i, end - i + 1));
                    i = end + 1;
                }
                else
                {
                    tokens.Add(new RuleToken(SymbolKind(c, i), c.ToString(), i, 1));
                    i++;
                }
            }

            tokens.Add(new RuleToken(RuleTokenKind.End, string.Empty, text.Length, 0));
            return tokens;
        }

        private static RuleTokenKind SymbolKind(char c, int position)
        {
            switch (c)
            {
                case ':':
                    return RuleTokenKind.Colon;
                case '.':
                    return RuleTokenKind.Dot;
                case '=':
                    return RuleTokenKind.Equals;
                case '&':
                    return RuleTokenKind.And;
                default:
                    throw new RuleSyntaxException(position, "Unexpected character '" + c + "'. A rule uses only : . = & and names (ADR 0004).");
            }
        }

        private static bool IsNameCharacter(char c)
        {
            return char.IsLetterOrDigit(c) || c == '_';
        }
    }
}
