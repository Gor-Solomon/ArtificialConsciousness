using System;
using System.Text.RegularExpressions;

namespace Ac.Cli.Parsing
{
    /// <summary>Recognises the fixed question shapes the tool understands.</summary>
    public static class QuestionParser
    {
        private static readonly Regex RelationPattern = new Regex(
            "^are (?<subject>.+?) and (?<other>.+?) related by (?<type>.+)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex IsAPattern = new Regex(
            "^is (?<subject>.+?) an? (?<target>.+)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex PropertyPattern = new Regex(
            "^(?:what (?:is|are) )?(?:the )?(?<property>.+?) of (?<subject>.+)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>Returns the parsed question, or null when the text matches no known shape.</summary>
        public static Question? Parse(string text)
        {
            ArgumentNullException.ThrowIfNull(text);

            string trimmed = text.Trim().TrimEnd('?').Trim();

            Match relation = RelationPattern.Match(trimmed);
            if (relation.Success)
            {
                return new Question(QuestionKind.Relation, relation.Groups["subject"].Value, relation.Groups["type"].Value.Trim(), relation.Groups["other"].Value);
            }

            Match isA = IsAPattern.Match(trimmed);
            if (isA.Success)
            {
                return new Question(QuestionKind.IsA, isA.Groups["subject"].Value, isA.Groups["target"].Value);
            }

            Match property = PropertyPattern.Match(trimmed);
            if (property.Success)
            {
                return new Question(QuestionKind.Property, property.Groups["subject"].Value, property.Groups["property"].Value.Trim());
            }

            return null;
        }
    }
}
