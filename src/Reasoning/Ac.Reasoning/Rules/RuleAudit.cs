using System;
using System.Collections.Generic;
using System.Linq;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;

namespace Ac.Reasoning.Rules
{
    /// <summary>
    /// Checks stored data against connection rules ("ac check"). Loading does not enforce rules, because a rule
    /// depends on other data that may have changed after the connection was written (ADR 0004).
    /// </summary>
    public static class RuleAudit
    {
        /// <summary>Every rule that does not parse, then every stored direction that breaks its type's rule, in id order.</summary>
        public static IReadOnlyList<RuleProblem> Run(KnowledgeBase knowledgeBase)
        {
            ArgumentNullException.ThrowIfNull(knowledgeBase);

            RuleChecker checker = new RuleChecker();
            List<RuleProblem> problems = new List<RuleProblem>();
            HashSet<ConnectionTypeId> unparsable = new HashSet<ConnectionTypeId>();

            foreach (ConnectionType type in knowledgeBase.ConnectionTypes.OrderBy(t => t.Id.Value))
            {
                if (string.IsNullOrWhiteSpace(type.Rule))
                {
                    continue;
                }

                string? error = checker.FindSyntaxError(type.Rule);
                if (error != null)
                {
                    unparsable.Add(type.Id);
                    problems.Add(new RuleProblem(type.Id, null, "Type '" + type.Name + "' (" + type.Id + "): the rule \"" + type.Rule + "\" does not parse. " + error));
                }
            }

            foreach (Connection connection in knowledgeBase.Connections)
            {
                foreach (Edge edge in Directions(knowledgeBase, connection))
                {
                    if (string.IsNullOrWhiteSpace(edge.Type.Rule) || unparsable.Contains(edge.Type.Id))
                    {
                        continue;
                    }

                    string? violation = checker.FindViolation(knowledgeBase, edge);
                    if (violation != null)
                    {
                        problems.Add(new RuleProblem(edge.Type.Id, connection.Id, "Connection " + connection.Id + ": " + violation));
                    }
                }
            }

            return problems;
        }

        private static IEnumerable<Edge> Directions(KnowledgeBase knowledgeBase, Connection connection)
        {
            Edge? forward = knowledgeBase.GetEdgeFrom(connection, connection.NodeAId);
            if (forward != null)
            {
                yield return forward;
            }

            if (connection.NodeBId != connection.NodeAId)
            {
                Edge? backward = knowledgeBase.GetEdgeFrom(connection, connection.NodeBId);
                if (backward != null)
                {
                    yield return backward;
                }
            }
        }
    }
}
