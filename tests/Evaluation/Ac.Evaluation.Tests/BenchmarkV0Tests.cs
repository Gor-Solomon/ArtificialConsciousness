using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ac.Evaluation.Answering;
using Ac.Evaluation.Documents;
using Ac.Evaluation.Loading;
using Ac.Evaluation.Scoring;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Exceptions;
using Xunit;

namespace Ac.Evaluation.Tests
{
    /// <summary>
    /// Milestone task 5.3: benchmark v0 is the answer key for every later experiment. The deterministic reasoner must
    /// answer every determinate question correctly and say "undetermined" for the rest.
    /// </summary>
    public class BenchmarkV0Tests
    {
        private static readonly string[] RequiredCategories =
        {
            "lookup", "inherited", "overridden", "transitive", "symmetric", "rule-gated", "undetermined",
        };

        private readonly WorldDocument _world;
        private readonly QuestionSetDocument _questions;

        public BenchmarkV0Tests()
        {
            string folder = Path.Combine(RepositoryRoot(), "evals", "benchmark", "v0");
            _world = BenchmarkFiles.ReadWorld(folder);
            _questions = BenchmarkFiles.ReadQuestions(folder);
        }

        [Fact]
        public void The_reference_reasoner_answers_every_question_as_the_key_says()
        {
            KnowledgeBase knowledgeBase = WorldBuilder.Build(_world);

            BenchmarkResult result = BenchmarkRunner.Run(_questions.Questions, new ReferenceAnswerer(knowledgeBase));

            IEnumerable<string> wrong = result.Results
                .Where(r => !r.Correct)
                .Select(r => r.Question.Id + " " + r.Question.Text + " expected '" + r.Question.Answer + "', got '" + r.Given + "'");
            Assert.True(result.Correct == result.Results.Count, string.Join(Environment.NewLine, wrong));
            Assert.Equal(result.Determinate.Total, result.Determinate.Correct);
            Assert.Equal(result.Undetermined.Total, result.Undetermined.Correct);
        }

        [Fact]
        public void There_are_at_least_40_questions_covering_every_required_category()
        {
            Assert.True(_questions.Questions.Count >= 40, _questions.Questions.Count + " questions");
            foreach (string category in RequiredCategories)
            {
                Assert.Contains(_questions.Questions, q => q.Category == category);
            }

            Assert.Equal(_questions.Questions.Count, _questions.Questions.Select(q => q.Id).Distinct().Count());
            Assert.All(_questions.Questions, q => Assert.False(string.IsNullOrWhiteSpace(q.Text), q.Id));
        }

        [Fact]
        public void Some_questions_must_be_answered_undetermined()
        {
            int undetermined = _questions.Questions.Count(q => q.Answer == AnswerWords.Undetermined);

            Assert.InRange(undetermined, 10, _questions.Questions.Count / 2);
        }

        [Fact]
        public void A_world_with_a_sibling_link_the_rule_refuses_does_not_load()
        {
            List<RelationEntry> relations = _world.Relations.ToList();
            relations.Add(new RelationEntry { From = "Pim", Type = "Is Sibling", To = "Kai" });
            WorldDocument broken = new WorldDocument
            {
                ConnectionTypes = _world.ConnectionTypes,
                Graphs = _world.Graphs,
                Properties = _world.Properties,
                Relations = relations,
            };

            DomainException exception = Assert.Throws<DomainException>(() => WorldBuilder.Build(broken));

            Assert.Equal(DomainError.RuleViolated, exception.Error);
        }

        private static string RepositoryRoot()
        {
            DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ArtificialConsciousness.sln")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
        }
    }
}
