using System;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Services;
using Ac.Knowledge.ValueObjects;
using Ac.Reasoning.Services;

namespace Ac.Reasoning.Rules
{
    /// <summary>
    /// The rule checker hosts install into a <see cref="KnowledgeBase"/> (ADR 0004). It parses the type's rule and
    /// evaluates it for the proposed direction, with <c>a</c> as the direction's start and <c>b</c> as its end.
    /// </summary>
    public sealed class RuleChecker : IConnectionRuleChecker
    {
        public string? FindSyntaxError(string rule)
        {
            ArgumentNullException.ThrowIfNull(rule);
            try
            {
                RuleParser.Parse(rule);
                return null;
            }
            catch (RuleSyntaxException exception)
            {
                return exception.Message;
            }
        }

        public string? FindViolation(KnowledgeBase knowledgeBase, Edge proposed)
        {
            ArgumentNullException.ThrowIfNull(knowledgeBase);
            ArgumentNullException.ThrowIfNull(proposed);

            string? rule = proposed.Type.Rule;
            if (string.IsNullOrWhiteSpace(rule))
            {
                return null;
            }

            string direction = knowledgeBase.GetNode(proposed.FromNodeId).Name + " --" + proposed.Type.Name + "--> " + knowledgeBase.GetNode(proposed.ToNodeId).Name;
            RuleExpression expression;
            try
            {
                expression = RuleParser.Parse(rule);
            }
            catch (RuleSyntaxException exception)
            {
                return "Refused " + direction + ": the rule of '" + proposed.Type.Name + "' does not parse. " + exception.Message;
            }

            RuleVerdict verdict = new RuleEvaluator(knowledgeBase, new Reasoner(knowledgeBase)).Evaluate(expression, proposed.FromNodeId, proposed.ToNodeId);
            return verdict.Holds ? null : "Refused " + direction + " by the rule of '" + proposed.Type.Name + "': " + verdict.Reason + ".";
        }
    }
}
