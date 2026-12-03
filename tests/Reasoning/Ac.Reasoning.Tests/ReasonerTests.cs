using System.Collections.Generic;
using System.Linq;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Samples;
using Ac.Reasoning.Answers;
using Ac.Reasoning.Derivations;
using Ac.Reasoning.Services;
using Xunit;

namespace Ac.Reasoning.Tests
{
    /// <summary>Inheritance, overrides and derivations, starting with the thesis example.</summary>
    public class ReasonerTests
    {
        private readonly HumanVanGogh _sample;
        private readonly Reasoner _reasoner;

        public ReasonerTests()
        {
            _sample = HumanVanGogh.Build();
            _reasoner = new Reasoner(_sample.KnowledgeBase);
        }

        [Fact]
        public void Sample_ids_match_the_corrected_thesis_example()
        {
            Assert.Equal(2, _sample.HumanEars.Id.Value);
            Assert.Equal(4, _sample.HumanProfession.Id.Value);
            Assert.Equal(6, _sample.VanGoghIsAHuman.Id.Value);
            Assert.Equal(_sample.HumanEars.Id, _sample.VanGoghEars.OverridesId);
            Assert.Equal(_sample.HumanProfession.Id, _sample.VanGoghProfession.OverridesId);
        }

        [Fact]
        public void Ears_of_Human_is_2()
        {
            PropertyAnswer answer = _reasoner.GetProperty(_sample.Human.Id, "Ears");

            Assert.Equal(AnswerStatus.Determined, answer.Status);
            Assert.Equal("2", answer.Value);
            Assert.Equal(new[] { (StepKind.Supplies, 2) }, Steps(answer.Derivation));
        }

        [Fact]
        public void Ears_of_Van_Gogh_is_1_and_shows_the_override()
        {
            PropertyAnswer answer = _reasoner.GetProperty(_sample.VanGogh.Id, "ears");

            Assert.Equal(AnswerStatus.Determined, answer.Status);
            Assert.Equal("1", answer.Value);
            Assert.Equal("Van Gogh", answer.DefinedIn!.Name);
            Assert.Equal(new[] { (StepKind.Supplies, 7), (StepKind.Overridden, 2) }, Steps(answer.Derivation));
        }

        [Fact]
        public void Legs_of_Van_Gogh_is_inherited_from_Human()
        {
            PropertyAnswer answer = _reasoner.GetProperty(_sample.VanGogh.Id, "Legs");

            Assert.Equal("2", answer.Value);
            Assert.Equal("Human", answer.DefinedIn!.Name);
            Assert.Equal(new[] { (StepKind.Inherits, 6), (StepKind.Supplies, 3) }, Steps(answer.Derivation));
        }

        [Fact]
        public void Profession_of_Van_Gogh_is_painter()
        {
            PropertyAnswer answer = _reasoner.GetProperty(_sample.VanGogh.Id, "Profession");

            Assert.Equal("painter", answer.Value);
            Assert.Equal(new[] { (StepKind.Supplies, 8), (StepKind.Overridden, 4) }, Steps(answer.Derivation));
        }

        [Fact]
        public void Profession_of_Human_exists_without_a_value()
        {
            PropertyAnswer answer = _reasoner.GetProperty(_sample.Human.Id, "Profession");

            Assert.Equal(AnswerStatus.Determined, answer.Status);
            Assert.Equal("Profession", answer.ValueNode!.Name);
            Assert.Null(answer.Value);
        }

        [Fact]
        public void Inherited_capability_resolves_through_IS_A()
        {
            PropertyAnswer answer = _reasoner.GetProperty(_sample.VanGogh.Id, "Speak");

            Assert.Equal(AnswerStatus.Determined, answer.Status);
            Assert.Equal(new[] { (StepKind.Inherits, 6), (StepKind.Supplies, 5) }, Steps(answer.Derivation));
        }

        [Fact]
        public void Unknown_property_is_undetermined_not_false()
        {
            PropertyAnswer answer = _reasoner.GetProperty(_sample.VanGogh.Id, "Wings");

            Assert.Equal(AnswerStatus.Undetermined, answer.Status);
            Assert.Empty(answer.Derivation);
        }

        [Fact]
        public void Van_Gogh_IS_A_Human_with_one_step()
        {
            IsAAnswer answer = _reasoner.IsA(_sample.VanGogh.Id, _sample.Human.Id);

            Assert.True(answer.Holds);
            Assert.Equal(new[] { (StepKind.Inherits, 6) }, Steps(answer.Derivation));
        }

        [Fact]
        public void Human_is_not_a_Van_Gogh()
        {
            IsAAnswer answer = _reasoner.IsA(_sample.Human.Id, _sample.VanGogh.Id);

            Assert.False(answer.Holds);
            Assert.Empty(answer.Derivation);
        }

        [Fact]
        public void IS_A_is_transitive_with_a_two_step_derivation()
        {
            // Invented third level, as in milestone task 3.1.
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph human = builder.AddGraph("Human");
            Graph vanGogh = builder.AddGraph("Van Gogh");
            Graph dutch = builder.AddGraph("Painter-Dutch");
            Connection first = builder.AddInheritance(vanGogh, human);
            Connection second = builder.AddInheritance(dutch, vanGogh);

            IsAAnswer answer = new Reasoner(builder.KnowledgeBase).IsA(dutch.Id, human.Id);

            Assert.True(answer.Holds);
            Assert.Equal(new[] { (StepKind.Inherits, second.Id.Value), (StepKind.Inherits, first.Id.Value) }, Steps(answer.Derivation));
        }

        [Fact]
        public void An_override_is_inherited_by_grandchildren()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph human = builder.AddGraph("Human");
            Graph vanGogh = builder.AddGraph("Van Gogh");
            Graph dutch = builder.AddGraph("Painter-Dutch");
            builder.AddInheritance(vanGogh, human);
            builder.AddInheritance(dutch, vanGogh);
            Connection humanEars = builder.AddProperty(human, "Ears", "2");
            Connection vanGoghEars = builder.AddProperty(vanGogh, "Ears", "1", humanEars.Id);

            PropertyAnswer answer = new Reasoner(builder.KnowledgeBase).GetProperty(dutch.Id, "Ears");

            Assert.Equal("1", answer.Value);
            Assert.Contains((StepKind.Supplies, vanGoghEars.Id.Value), Steps(answer.Derivation));
            Assert.Contains((StepKind.Overridden, humanEars.Id.Value), Steps(answer.Derivation));
        }

        [Fact]
        public void Override_chains_are_reported_in_full()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph a = builder.AddGraph("A");
            Graph b = builder.AddGraph("B");
            Graph c = builder.AddGraph("C");
            builder.AddInheritance(b, a);
            builder.AddInheritance(c, b);
            Connection sizeOfA = builder.AddProperty(a, "Size", "large");
            Connection sizeOfB = builder.AddProperty(b, "Size", "medium", sizeOfA.Id);
            Connection sizeOfC = builder.AddProperty(c, "Size", "small", sizeOfB.Id);

            PropertyAnswer answer = new Reasoner(builder.KnowledgeBase).GetProperty(c.Id, "Size");

            Assert.Equal("small", answer.Value);
            Assert.Equal(
                new[] { (StepKind.Supplies, sizeOfC.Id.Value), (StepKind.Overridden, sizeOfB.Id.Value), (StepKind.Overridden, sizeOfA.Id.Value) },
                Steps(answer.Derivation));
        }

        [Fact]
        public void An_override_may_rename_its_target()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph human = builder.AddGraph("Human");
            Graph vanGogh = builder.AddGraph("Van Gogh");
            builder.AddInheritance(vanGogh, human);
            Connection ears = builder.AddProperty(human, "Ears", "2");
            Connection ear = builder.AddProperty(vanGogh, "Ear", "1", ears.Id);

            PropertyAnswer answer = new Reasoner(builder.KnowledgeBase).GetProperty(vanGogh.Id, "Ears");

            Assert.Equal("1", answer.Value);
            Assert.Equal(ear.Id, answer.Derivation[0].ConnectionId);
        }

        [Fact]
        public void Two_suppliers_at_the_same_level_are_ambiguous()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph g = builder.AddGraph("G");
            builder.AddProperty(g, "Colour", "red");
            builder.AddProperty(g, "Colour", "blue");

            PropertyAnswer answer = new Reasoner(builder.KnowledgeBase).GetProperty(g.Id, "Colour");

            Assert.Equal(AnswerStatus.Ambiguous, answer.Status);
            Assert.Null(answer.ValueNode);
            Assert.Equal(2, answer.Derivation.Count(step => step.Kind == StepKind.Supplies));
        }

        [Fact]
        public void Nearest_level_shadows_an_ancestor_even_without_an_override()
        {
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph human = builder.AddGraph("Human");
            Graph vanGogh = builder.AddGraph("Van Gogh");
            builder.AddInheritance(vanGogh, human);
            builder.AddProperty(human, "Eyes", "2");
            builder.AddProperty(vanGogh, "Eyes", "2 (blue)");

            PropertyAnswer answer = new Reasoner(builder.KnowledgeBase).GetProperty(vanGogh.Id, "Eyes");

            Assert.Equal("2 (blue)", answer.Value);
        }

        [Fact]
        public void Answers_are_deterministic_across_runs()
        {
            HumanVanGogh first = HumanVanGogh.Build();
            HumanVanGogh second = HumanVanGogh.Build();

            PropertyAnswer a = new Reasoner(first.KnowledgeBase).GetProperty(first.VanGogh.Id, "Legs");
            PropertyAnswer b = new Reasoner(second.KnowledgeBase).GetProperty(second.VanGogh.Id, "Legs");

            Assert.Equal(Steps(a.Derivation), Steps(b.Derivation));
            Assert.Equal(a.Derivation.Select(step => step.Explanation), b.Derivation.Select(step => step.Explanation));
        }

        /// <summary>Reduces a derivation to (kind, connection id) pairs, which is what the tests pin down.</summary>
        private static List<(StepKind Kind, int ConnectionId)> Steps(IEnumerable<DerivationStep> derivation)
        {
            return derivation.Select(step => (step.Kind, step.ConnectionId.Value)).ToList();
        }
    }
}
