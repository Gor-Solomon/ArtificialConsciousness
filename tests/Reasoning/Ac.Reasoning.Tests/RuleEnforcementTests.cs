using System;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Exceptions;
using Ac.Knowledge.Samples;
using Ac.Reasoning.Answers;
using Ac.Reasoning.Rules;
using Ac.Reasoning.Services;
using Xunit;

namespace Ac.Reasoning.Tests
{
    /// <summary>Milestone tasks 4.2 and 4.3: the Brother rule evaluated and enforced when a connection is created.</summary>
    public class RuleEnforcementTests
    {
        private readonly Family _family;

        public RuleEnforcementTests()
        {
            _family = new Family();
            _family.KnowledgeBase.UseRuleChecker(new RuleChecker());
        }

        [Fact]
        public void Two_humans_with_the_same_mother_and_father_may_be_brothers()
        {
            Connection connection = _family.AddBrothers(_family.Pim, _family.Lux);

            Assert.Contains(connection, _family.KnowledgeBase.Connections);
        }

        [Fact]
        public void A_different_mother_is_refused_and_the_reason_names_the_clause_and_both_mothers()
        {
            DomainException exception = Assert.Throws<DomainException>(() => _family.AddBrothers(_family.Pim, _family.Kai));

            Assert.Equal(DomainError.RuleViolated, exception.Error);
            Assert.Contains("'a.Mother = b.Mother' fails", exception.Message, StringComparison.Ordinal);
            Assert.Contains("Ora", exception.Message, StringComparison.Ordinal);
            Assert.Contains("Wenna", exception.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(_family.KnowledgeBase.Connections, c => c.NodeBId == _family.Kai.EntryNodeId);
        }

        [Fact]
        public void One_participant_that_is_not_a_human_is_refused()
        {
            DomainException exception = Assert.Throws<DomainException>(() => _family.AddBrothers(_family.Pim, _family.Rufus));

            Assert.Equal(DomainError.RuleViolated, exception.Error);
            Assert.Contains("'b:Human' fails: Rufus IS A Human is not derivable", exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void A_missing_father_is_undetermined_and_still_refused()
        {
            DomainException exception = Assert.Throws<DomainException>(() => _family.AddBrothers(_family.Nix, _family.Pim));

            Assert.Equal(DomainError.RuleViolated, exception.Error);
            Assert.Contains("'a.Father = b.Father' is undetermined: Nix has no 'Father' connection", exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void The_rule_is_evaluated_in_the_direction_of_the_connection()
        {
            RuleExpression rule = RuleParser.Parse("a.Mother = b");
            RuleEvaluator evaluator = new RuleEvaluator(_family.KnowledgeBase, new Reasoner(_family.KnowledgeBase));

            Assert.True(evaluator.Evaluate(rule, _family.Pim.EntryNodeId!.Value, _family.Ora.EntryNodeId!.Value).Holds);
            Assert.Equal(RuleOutcome.Undetermined, evaluator.Evaluate(rule, _family.Ora.EntryNodeId!.Value, _family.Pim.EntryNodeId!.Value).Outcome);
        }

        [Fact]
        public void Without_a_rule_checker_a_ruled_connection_is_refused_not_skipped()
        {
            Family withoutChecker = new Family();

            DomainException exception = Assert.Throws<DomainException>(() => withoutChecker.AddBrothers(withoutChecker.Pim, withoutChecker.Lux));

            Assert.Equal(DomainError.RuleNotChecked, exception.Error);
        }

        [Fact]
        public void A_type_whose_rule_does_not_parse_is_refused_with_the_column()
        {
            DomainException exception = Assert.Throws<DomainException>(() => _family.KnowledgeBase.AddConnectionType("Reflective", "A == B"));

            Assert.Equal(DomainError.InvalidRule, exception.Error);
            Assert.Contains("Column 1", exception.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void Changing_a_rule_to_one_that_does_not_parse_is_refused_and_the_old_rule_stays()
        {
            Assert.Throws<DomainException>(() => _family.KnowledgeBase.UpdateConnectionType(_family.Brother.Id, "Is Brother", "a:Human &", Array.Empty<Knowledge.ValueObjects.AttributeId>()));

            Assert.Equal(HumanVanGogh.BrotherRule, _family.KnowledgeBase.GetConnectionType(_family.Brother.Id).Rule);
        }

        [Fact]
        public void A_copy_keeps_the_rule_checker()
        {
            KnowledgeBase copy = _family.KnowledgeBase.Copy();

            Assert.True(copy.ChecksRules);
            Assert.Throws<DomainException>(() => copy.AddConnection(
                _family.Pim.EntryNodeId!.Value,
                _family.Kai.EntryNodeId!.Value,
                KnowledgeBaseBuilder.Forward(_family.Brother),
                _family.Builder.Absent,
                null,
                null));
        }

        [Fact]
        public void Related_node_follows_inheritance_like_a_property()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            ConnectionType mother = builder.KnowledgeBase.AddConnectionType("Mother", null);
            Graph ora = builder.AddGraph("Ora");
            Graph oraChild = builder.AddGraph("Child Of Ora");
            Graph pim = builder.AddGraph("Pim");
            builder.KnowledgeBase.AddConnection(oraChild.EntryNodeId!.Value, ora.EntryNodeId!.Value, KnowledgeBaseBuilder.Forward(mother), builder.Absent, oraChild.Id, null);
            builder.AddInheritance(pim, oraChild);

            PropertyAnswer answer = new Reasoner(builder.KnowledgeBase).GetRelated(pim.Id, "mother");

            Assert.Equal(AnswerStatus.Determined, answer.Status);
            Assert.Equal(ora.EntryNodeId, answer.ValueNode!.Id);
            Assert.Equal("Child Of Ora", answer.DefinedIn!.Name);
        }
    }
}
