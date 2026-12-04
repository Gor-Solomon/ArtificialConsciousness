using System.Collections.Generic;
using System.Linq;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;
using Ac.Reasoning.Rules;
using Xunit;

namespace Ac.Reasoning.Tests
{
    /// <summary>Milestone task 4.3: "ac check" finds stored rows that break their type's rule.</summary>
    public class RuleAuditTests
    {
        [Fact]
        public void A_valid_knowledge_base_has_no_problems()
        {
            Family family = new Family();
            family.KnowledgeBase.UseRuleChecker(new RuleChecker());
            family.AddBrothers(family.Pim, family.Lux);

            Assert.Empty(RuleAudit.Run(family.KnowledgeBase));
        }

        [Fact]
        public void One_hand_inserted_invalid_row_is_reported_exactly()
        {
            Family family = new Family();
            family.KnowledgeBase.UseRuleChecker(new RuleChecker());
            family.AddBrothers(family.Pim, family.Lux);
            Connection valid = family.KnowledgeBase.Connections.Last();
            Connection invalid = new Connection(
                new ConnectionId(valid.Id.Value + 1),
                family.Pim.EntryNodeId!.Value,
                family.Kai.EntryNodeId!.Value,
                new Direction(family.Brother.Id, Weight.Full),
                family.Builder.Absent,
                null,
                null);

            // As if the row had been written to the database by hand: loading does not enforce rules.
            KnowledgeBase loaded = Restore(family.KnowledgeBase, invalid);
            IReadOnlyList<RuleProblem> problems = RuleAudit.Run(loaded);

            RuleProblem problem = Assert.Single(problems);
            Assert.Equal(invalid.Id, problem.ConnectionId);
            Assert.Contains("Pim --Is Brother--> Kai", problem.Description, System.StringComparison.Ordinal);
        }

        [Fact]
        public void A_rule_that_does_not_parse_is_reported_once_for_the_type()
        {
            Family family = new Family();
            KnowledgeBase knowledgeBase = family.KnowledgeBase;
            ConnectionType reflective = knowledgeBase.AddConnectionType("Reflective", "A == B");
            Graph pim = family.Pim;
            Node other = knowledgeBase.AddNode(pim.Id, "Mirror", null);
            Connection row = new Connection(
                new ConnectionId(knowledgeBase.Connections.Max(c => c.Id.Value) + 1),
                pim.EntryNodeId!.Value,
                other.Id,
                new Direction(reflective.Id, Weight.Full),
                new Direction(reflective.Id, Weight.Full),
                null,
                pim.Id);

            RuleProblem problem = Assert.Single(RuleAudit.Run(Restore(knowledgeBase, row)));

            Assert.Null(problem.ConnectionId);
            Assert.Contains("'Reflective'", problem.Description, System.StringComparison.Ordinal);
            Assert.Contains("Column 1", problem.Description, System.StringComparison.Ordinal);
        }

        private static KnowledgeBase Restore(KnowledgeBase source, Connection extra)
        {
            return KnowledgeBase.Restore(
                source.Attributes,
                source.ConnectionTypes,
                source.Graphs,
                source.Nodes,
                source.Connections.Concat(new[] { extra }));
        }
    }
}
