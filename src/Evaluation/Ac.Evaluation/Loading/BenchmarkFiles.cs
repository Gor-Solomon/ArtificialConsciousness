using System;
using System.IO;
using System.Text.Json;
using Ac.Evaluation.Documents;

namespace Ac.Evaluation.Loading
{
    /// <summary>Reads a benchmark version: world.json and questions.json in one folder, such as evals/benchmark/v0.</summary>
    public static class BenchmarkFiles
    {
        public const string WorldFileName = "world.json";

        public const string QuestionsFileName = "questions.json";

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };

        public static WorldDocument ReadWorld(string folder)
        {
            return Read<WorldDocument>(Path.Combine(folder, WorldFileName));
        }

        public static QuestionSetDocument ReadQuestions(string folder)
        {
            return Read<QuestionSetDocument>(Path.Combine(folder, QuestionsFileName));
        }

        private static T Read<T>(string path)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(path);
            string json = File.ReadAllText(path);
            try
            {
                return JsonSerializer.Deserialize<T>(json, Options)
                    ?? throw new InvalidDataException(path + " is empty.");
            }
            catch (JsonException exception)
            {
                throw new InvalidDataException(path + " is not valid: " + exception.Message, exception);
            }
        }
    }
}
