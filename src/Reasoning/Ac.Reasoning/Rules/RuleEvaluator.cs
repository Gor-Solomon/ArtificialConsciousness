using System;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;
using Ac.Reasoning.Answers;
using Ac.Reasoning.Services;

namespace Ac.Reasoning.Rules
{
    /// <summary>
    /// Evaluates a parsed rule for a proposed direction a → b. Clauses are evaluated in order and the first one
    /// that does not hold decides the verdict. A side that cannot be resolved makes the clause undetermined, which
    /// refuses the connection as well (ADR 0004).
    /// </summary>
    public sealed class RuleEvaluator
    {
        private readonly KnowledgeBase _knowledgeBase;
        private readonly IReasoner _reasoner;

        public RuleEvaluator(KnowledgeBase knowledgeBase, IReasoner reasoner)
        {
            ArgumentNullException.ThrowIfNull(knowledgeBase);
            ArgumentNullException.ThrowIfNull(reasoner);
            _knowledgeBase = knowledgeBase;
            _reasoner = reasoner;
        }

        public RuleVerdict Evaluate(RuleExpression rule, NodeId a, NodeId b)
        {
            ArgumentNullException.ThrowIfNull(rule);

            foreach (RuleClause clause in rule.Clauses)
            {
                RuleVerdict verdict = clause is TypeTestClause typeTest
                    ? EvaluateTypeTest(typeTest, a, b)
                    : EvaluateEquality((EqualityClause)clause, a, b);
                if (!verdict.Holds)
                {
                    return verdict;
                }
            }

            return new RuleVerdict(RuleOutcome.Holds, null, "every clause holds");
        }

        private RuleVerdict EvaluateTypeTest(TypeTestClause clause, NodeId a, NodeId b)
        {
            if (!TryResolve(clause.Term, a, b, out Node? node, out string problem))
            {
                return Undetermined(clause, problem);
            }

            Graph? graph = _knowledgeBase.FindGraphEnteredBy(node!.Id);
            if (graph == null)
            {
                return Undetermined(clause, clause.Term + " is node '" + node.Name + "', which does not stand for a graph");
            }

            Graph? target = _knowledgeBase.FindGraph(clause.GraphName);
            if (target == null)
            {
                return Undetermined(clause, "there is no graph named '" + clause.GraphName + "'");
            }

            IsAAnswer answer = _reasoner.IsA(graph.Id, target.Id);
            if (!answer.Holds)
            {
                return new RuleVerdict(RuleOutcome.Fails, clause, "'" + clause.Text + "' fails: " + graph.Name + " IS A " + target.Name + " is not derivable");
            }

            return new RuleVerdict(RuleOutcome.Holds, null, string.Empty);
        }

        private RuleVerdict EvaluateEquality(EqualityClause clause, NodeId a, NodeId b)
        {
            if (!TryResolve(clause.Left, a, b, out Node? left, out string problem))
            {
                return Undetermined(clause, problem);
            }

            if (!TryResolve(clause.Right, a, b, out Node? right, out problem))
            {
                return Undetermined(clause, problem);
            }

            if (left!.Id != right!.Id)
            {
                return new RuleVerdict(
                    RuleOutcome.Fails,
                    clause,
                    "'" + clause.Text + "' fails: " + clause.Left + " is " + Label(left) + ", " + clause.Right + " is " + Label(right));
            }

            return new RuleVerdict(RuleOutcome.Holds, null, string.Empty);
        }

        /// <summary>Resolves <c>a</c>, <c>b</c> or <c>x.N</c> to a node, or says why it cannot.</summary>
        private bool TryResolve(RuleTerm term, NodeId a, NodeId b, out Node? node, out string problem)
        {
            Node endpoint = _knowledgeBase.GetNode(term.Endpoint == RuleEndpoint.A ? a : b);
            node = null;
            problem = string.Empty;

            if (term.ConnectionTypeName == null)
            {
                node = endpoint;
                return true;
            }

            Graph? graph = _knowledgeBase.FindGraphEnteredBy(endpoint.Id);
            if (graph == null)
            {
                problem = term.Endpoint.ToString().ToLowerInvariant() + " is node '" + endpoint.Name + "', which does not stand for a graph, so " + term + " has no value";
                return false;
            }

            PropertyAnswer answer = _reasoner.GetRelated(graph.Id, term.ConnectionTypeName);
            if (answer.Status == AnswerStatus.Ambiguous)
            {
                problem = graph.Name + " has more than one '" + term.ConnectionTypeName + "' connection, so " + term + " is ambiguous";
                return false;
            }

            if (answer.Status == AnswerStatus.Undetermined)
            {
                problem = graph.Name + " has no '" + term.ConnectionTypeName + "' connection, so " + term + " is undetermined";
                return false;
            }

            node = answer.ValueNode;
            return true;
        }

        private static RuleVerdict Undetermined(RuleClause clause, string problem)
        {
            return new RuleVerdict(RuleOutcome.Undetermined, clause, "'" + clause.Text + "' is undetermined: " + problem);
        }

        private static string Label(Node node)
        {
            return node.Name + " (node " + node.Id + ")";
        }
    }
}
