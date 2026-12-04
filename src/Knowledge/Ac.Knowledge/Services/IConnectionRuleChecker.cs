using Ac.Knowledge.Aggregates;
using Ac.Knowledge.ValueObjects;

namespace Ac.Knowledge.Services
{
    /// <summary>
    /// Evaluates the rule of a connection type (ADR 0004). The Knowledge context stores rules but does not
    /// understand them: the Reasoning context implements this, and a host installs it with
    /// <see cref="KnowledgeBase.UseRuleChecker"/>. Without one, a connection whose type has a rule is refused.
    /// </summary>
    public interface IConnectionRuleChecker
    {
        /// <summary>Returns null when the rule text parses, otherwise a message that names the position.</summary>
        string? FindSyntaxError(string rule);

        /// <summary>
        /// Returns null when <paramref name="proposed"/> satisfies the rule of its type, otherwise the reason it
        /// does not. Called before the connection is added, so the knowledge base does not contain it yet.
        /// </summary>
        string? FindViolation(KnowledgeBase knowledgeBase, Edge proposed);
    }
}
