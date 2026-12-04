using System;
using System.IO;
using Ac.Evaluation.Answering;
using Ac.Evaluation.Documents;
using Ac.Evaluation.Loading;
using Ac.Evaluation.Scoring;
using Ac.Knowledge.Aggregates;

namespace Ac.Cli.Commands
{
    /// <summary>
    /// "ac bench [folder]": runs a benchmark version (default evals/benchmark/v0) through the reference reasoner and
    /// prints the score per category. Later experiments add conditions that answer the same questions.
    /// </summary>
    public sealed class BenchCommand : ICommand
    {
        private const string DefaultFolder = "evals/benchmark/v0";

        private readonly TextWriter _output;

        public BenchCommand(TextWriter output)
        {
            _output = output;
        }

        public int Execute(string argument)
        {
            string folder = argument.Length == 0 ? DefaultFolder : argument;
            if (!File.Exists(Path.Combine(folder, BenchmarkFiles.QuestionsFileName)))
            {
                Console.Error.WriteLine("ac: no benchmark in '" + Path.GetFullPath(folder) + "'. Run from the repository root, or name the folder.");
                return ExitCodes.UsageError;
            }

            WorldDocument world = BenchmarkFiles.ReadWorld(folder);
            QuestionSetDocument questions = BenchmarkFiles.ReadQuestions(folder);
            KnowledgeBase knowledgeBase = WorldBuilder.Build(world);
            BenchmarkResult result = BenchmarkRunner.Run(questions.Questions, new ReferenceAnswerer(knowledgeBase));

            _output.WriteLine(
                "Benchmark " + questions.Version + ": " + result.Results.Count + " questions over " + knowledgeBase.Graphs.Count
                + " invented graphs and " + knowledgeBase.Connections.Count + " connections. Answered by: the reference reasoner.");
            foreach (CategoryScore score in result.Categories)
            {
                WriteScore(score);
            }

            _output.WriteLine();
            WriteScore(result.Determinate);
            WriteScore(result.Undetermined);
            WriteScore(new CategoryScore("total", result.Correct, result.Results.Count));

            foreach (QuestionResult wrong in result.Results)
            {
                if (!wrong.Correct)
                {
                    _output.WriteLine("  WRONG " + wrong.Question.Id + " " + wrong.Question.Text + " expected '" + wrong.Question.Answer + "', got '" + wrong.Given + "'");
                }
            }

            return ExitCodes.Success;
        }

        private void WriteScore(CategoryScore score)
        {
            _output.WriteLine("  " + score.Category.PadRight(16) + (score.Correct + "/" + score.Total).PadLeft(6));
        }
    }
}
