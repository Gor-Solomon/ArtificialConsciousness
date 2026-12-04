using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ac.Agents.Running;
using Ac.Agents.Tests.Support;
using Microsoft.Extensions.AI;
using Xunit;

namespace Ac.Agents.Tests
{
    /// <summary>
    /// Milestone task 6.1: the tool loop, against a scripted fake model. Each case must end in a defined
    /// <see cref="AgentRun"/>, never in an unhandled exception.
    /// </summary>
    public class AgentLoopTests
    {
        private static readonly ChatMessage[] Question =
        {
            new ChatMessage(ChatRole.System, "Answer using the tools."),
            new ChatMessage(ChatRole.User, "What is 2 + 3 + 4 + 5?"),
        };

        private readonly List<string> _toolLog = new List<string>();

        [Fact]
        public async Task A_reply_without_tool_calls_is_the_answer()
        {
            ScriptedChatClient model = new ScriptedChatClient().Then(Reply.Text("  Fourteen.  "));

            AgentRun run = await Loop(model).RunAsync(Question, CancellationToken.None);

            Assert.Equal(AgentOutcome.Answered, run.Outcome);
            Assert.Equal("Fourteen.", run.Answer);
            Assert.Null(run.Error);
            Assert.Single(run.Steps);
            Assert.Empty(run.ToolInvocations);
            Assert.Single(model.Requests);
            Assert.Equal(Question.Length + 1, run.Transcript.Count);
        }

        [Fact]
        public async Task One_tool_call_runs_the_tool_and_sends_its_result_back()
        {
            ScriptedChatClient model = new ScriptedChatClient()
                .Then(Reply.ToolCall("c1", "add", ("a", 2), ("b", 3)))
                .Then(Reply.Text("5"));

            AgentRun run = await Loop(model).RunAsync(Question, CancellationToken.None);

            Assert.Equal(AgentOutcome.Answered, run.Outcome);
            Assert.Equal("5", run.Answer);
            Assert.Equal(new[] { "add(2, 3)" }, _toolLog);

            ToolInvocation invocation = Assert.Single(run.ToolInvocations);
            Assert.Equal(ToolCallStatus.Succeeded, invocation.Status);
            Assert.Equal("c1", invocation.CallId);
            Assert.Equal("5", Text(invocation.Result));

            FunctionResultContent sent = Assert.Single(ResultsSentOn(model, 2));
            Assert.Equal("c1", sent.CallId);
            Assert.Equal("5", Text(sent.Result));
        }

        [Fact]
        public async Task Three_chained_tool_calls_each_see_the_results_before_them()
        {
            ScriptedChatClient model = new ScriptedChatClient()
                .Then(Reply.ToolCall("c1", "add", ("a", 2), ("b", 3)))
                .Then(Reply.ToolCall("c2", "add", ("a", 5), ("b", 4)))
                .Then(Reply.ToolCall("c3", "add", ("a", 9), ("b", 5)))
                .Then(Reply.Text("14"));

            AgentRun run = await Loop(model).RunAsync(Question, CancellationToken.None);

            Assert.Equal(AgentOutcome.Answered, run.Outcome);
            Assert.Equal("14", run.Answer);
            Assert.Equal(new[] { "add(2, 3)", "add(5, 4)", "add(9, 5)" }, _toolLog);
            Assert.Equal(new[] { 1, 2, 3, 4 }, run.Steps.Select(step => step.Number));
            Assert.Equal(4, model.Requests.Count);

            // The last call sees all three results, in order, each paired with its call.
            List<FunctionResultContent> seen = ResultsSentOn(model, 4);
            Assert.Equal(new[] { "c1", "c2", "c3" }, seen.Select(result => result.CallId));
            Assert.Equal(new[] { "5", "9", "14" }, seen.Select(result => Text(result.Result)));
        }

        [Fact]
        public async Task An_unknown_tool_is_reported_to_the_model_and_the_run_goes_on()
        {
            ScriptedChatClient model = new ScriptedChatClient()
                .Then(Reply.ToolCall("c1", "multiply", ("a", 2), ("b", 3)))
                .Then(Reply.Text("I cannot multiply."));

            AgentRun run = await Loop(model).RunAsync(Question, CancellationToken.None);

            Assert.Equal(AgentOutcome.Answered, run.Outcome);
            ToolInvocation invocation = Assert.Single(run.ToolInvocations);
            Assert.Equal(ToolCallStatus.UnknownTool, invocation.Status);
            Assert.Null(invocation.Result);
            Assert.Equal("Unknown tool 'multiply'. Available tools: add, explode, lookup.", invocation.Error);
            Assert.Equal(invocation.Error, Text(Assert.Single(ResultsSentOn(model, 2)).Result));
            Assert.Empty(_toolLog);
        }

        [Fact]
        public async Task A_tool_that_throws_is_reported_to_the_model_and_the_run_goes_on()
        {
            ScriptedChatClient model = new ScriptedChatClient()
                .Then(Reply.ToolCall("c1", "explode"))
                .Then(Reply.Text("The graph is offline."));

            AgentRun run = await Loop(model).RunAsync(Question, CancellationToken.None);

            Assert.Equal(AgentOutcome.Answered, run.Outcome);
            ToolInvocation invocation = Assert.Single(run.ToolInvocations);
            Assert.Equal(ToolCallStatus.Failed, invocation.Status);
            Assert.Equal("Tool 'explode' failed: the graph is offline", invocation.Error);
            Assert.Equal(invocation.Error, Text(Assert.Single(ResultsSentOn(model, 2)).Result));
        }

        [Fact]
        public async Task Arguments_the_tool_cannot_take_are_reported_as_a_failed_call()
        {
            ScriptedChatClient model = new ScriptedChatClient()
                .Then(Reply.ToolCall("c1", "add", ("a", "two"), ("b", 3)))
                .Then(Reply.Text("Sorry."));

            AgentRun run = await Loop(model).RunAsync(Question, CancellationToken.None);

            Assert.Equal(AgentOutcome.Answered, run.Outcome);
            ToolInvocation invocation = Assert.Single(run.ToolInvocations);
            Assert.Equal(ToolCallStatus.Failed, invocation.Status);
            Assert.StartsWith("Tool 'add' failed: ", invocation.Error, StringComparison.Ordinal);
            Assert.Empty(_toolLog);
        }

        [Fact]
        public async Task Arguments_the_provider_could_not_parse_are_reported_as_a_failed_call()
        {
            FunctionCallContent call = new FunctionCallContent("c1", "add", null);
            call.Exception = new FormatException("Unexpected end of JSON.");
            ScriptedChatClient model = new ScriptedChatClient()
                .Then(Reply.ToolCalls(0, call))
                .Then(Reply.Text("Sorry."));

            AgentRun run = await Loop(model).RunAsync(Question, CancellationToken.None);

            ToolInvocation invocation = Assert.Single(run.ToolInvocations);
            Assert.Equal(ToolCallStatus.Failed, invocation.Status);
            Assert.Equal("The arguments for tool 'add' could not be read: Unexpected end of JSON.", invocation.Error);
            Assert.Empty(invocation.Arguments);
            Assert.Empty(_toolLog);
        }

        [Fact]
        public async Task The_step_limit_stops_a_model_that_never_stops_calling_tools()
        {
            ScriptedChatClient model = new ScriptedChatClient()
                .ThenRepeat(10, call => Reply.ToolCall("c" + call, "lookup", ("key", "Van Gogh")));

            AgentRun run = await Loop(model, maxSteps: 3).RunAsync(Question, CancellationToken.None);

            Assert.Equal(AgentOutcome.StepLimitReached, run.Outcome);
            Assert.Null(run.Answer);
            Assert.Equal(3, model.Requests.Count);
            Assert.Equal(3, run.Steps.Count);
            Assert.Equal(3, run.ToolInvocations.Count);

            // Even the last call got its result, so the transcript can be continued as it is.
            Assert.Equal(ChatRole.Tool, run.Transcript[run.Transcript.Count - 1].Role);
        }

        [Fact]
        public async Task The_token_limit_stops_the_run_once_the_budget_is_spent()
        {
            ScriptedChatClient model = new ScriptedChatClient()
                .ThenRepeat(10, call => Reply.ToolCalls(400, Call("c" + call, "lookup", ("key", "Human"))));

            AgentRun run = await Loop(model, maxTokens: 1000).RunAsync(Question, CancellationToken.None);

            Assert.Equal(AgentOutcome.TokenLimitReached, run.Outcome);
            Assert.Equal(3, model.Requests.Count);
            Assert.Equal(1200, run.Usage.TotalTokens);
            Assert.Equal(new long[] { 400, 400, 400 }, run.Steps.Select(step => step.Usage.TotalTokens));
        }

        [Fact]
        public async Task A_final_answer_is_kept_even_when_it_crosses_the_token_limit()
        {
            ScriptedChatClient model = new ScriptedChatClient()
                .Then(Reply.ToolCalls(600, Call("c1", "lookup", ("key", "Human"))))
                .Then(Reply.Text("Two ears.", 600));

            AgentRun run = await Loop(model, maxTokens: 1000).RunAsync(Question, CancellationToken.None);

            Assert.Equal(AgentOutcome.Answered, run.Outcome);
            Assert.Equal("Two ears.", run.Answer);
            Assert.Equal(1200, run.Usage.TotalTokens);
        }

        [Fact]
        public async Task A_model_call_that_throws_ends_the_run_as_model_failed()
        {
            ScriptedChatClient model = new ScriptedChatClient()
                .Then(Reply.ToolCall("c1", "add", ("a", 2), ("b", 3)))
                .ThenThrow(new InvalidOperationException("connection refused"));

            AgentRun run = await Loop(model).RunAsync(Question, CancellationToken.None);

            Assert.Equal(AgentOutcome.ModelFailed, run.Outcome);
            Assert.Equal("connection refused", run.Error);
            Assert.Null(run.Answer);
            Assert.Single(run.Steps);
            Assert.Single(run.ToolInvocations);
        }

        [Fact]
        public async Task A_reply_with_neither_text_nor_tool_calls_ends_the_run_as_empty()
        {
            ScriptedChatClient model = new ScriptedChatClient().Then(Reply.Empty());

            AgentRun run = await Loop(model).RunAsync(Question, CancellationToken.None);

            Assert.Equal(AgentOutcome.EmptyResponse, run.Outcome);
            Assert.Null(run.Answer);
            Assert.Single(run.Steps);
        }

        [Fact]
        public async Task Several_calls_in_one_reply_are_all_answered_in_one_tool_message()
        {
            ScriptedChatClient model = new ScriptedChatClient()
                .Then(Reply.ToolCalls(
                    0,
                    Call("c1", "lookup", ("key", "Human")),
                    Call("c2", "nope"),
                    Call("c3", "add", ("a", 1), ("b", 1))))
                .Then(Reply.Text("Done."));

            AgentRun run = await Loop(model).RunAsync(Question, CancellationToken.None);

            Assert.Equal(AgentOutcome.Answered, run.Outcome);
            Assert.Equal(
                new[] { ToolCallStatus.Succeeded, ToolCallStatus.UnknownTool, ToolCallStatus.Succeeded },
                run.ToolInvocations.Select(invocation => invocation.Status));

            ChatMessage toolMessage = model.Requests[1][model.Requests[1].Count - 1];
            Assert.Equal(ChatRole.Tool, toolMessage.Role);
            Assert.Equal(
                new[] { "c1", "c2", "c3" },
                toolMessage.Contents.OfType<FunctionResultContent>().Select(result => result.CallId));
        }

        [Fact]
        public async Task Every_call_carries_the_tools_and_the_callers_settings_without_changing_them()
        {
            ChatOptions settings = new ChatOptions();
            settings.ModelId = "qwen3.5:4b";
            settings.Temperature = 0f;
            ScriptedChatClient model = new ScriptedChatClient()
                .Then(Reply.ToolCall("c1", "lookup", ("key", "Human")))
                .Then(Reply.Text("Two."));
            AgentLoop loop = new AgentLoop(model, Tools(), new AgentLoopOptions(8, 20_000, settings));

            await loop.RunAsync(Question, CancellationToken.None);

            Assert.Equal(2, model.Options.Count);
            foreach (ChatOptions? sent in model.Options)
            {
                Assert.NotNull(sent);
                Assert.Equal("qwen3.5:4b", sent.ModelId);
                Assert.Equal(0f, sent.Temperature);
                Assert.Equal(new[] { "add", "explode", "lookup" }, sent.Tools!.Select(tool => tool.Name).Order());
                Assert.Equal(ChatToolMode.Auto, sent.ToolMode);
            }

            Assert.Null(settings.Tools);
            Assert.Null(settings.ToolMode);
        }

        [Fact]
        public async Task The_callers_messages_are_not_changed()
        {
            List<ChatMessage> messages = new List<ChatMessage>(Question);
            ScriptedChatClient model = new ScriptedChatClient()
                .Then(Reply.ToolCall("c1", "lookup", ("key", "Human")))
                .Then(Reply.Text("Two."));

            AgentRun run = await Loop(model).RunAsync(messages, CancellationToken.None);

            Assert.Equal(Question, messages);
            Assert.Equal(Question.Length + 3, run.Transcript.Count);
        }

        [Fact]
        public async Task Cancellation_the_caller_asked_for_is_not_swallowed()
        {
            using CancellationTokenSource cancellation = new CancellationTokenSource();
            cancellation.Cancel();
            ScriptedChatClient model = new ScriptedChatClient().Then(Reply.Text("never sent"));

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => Loop(model).RunAsync(Question, cancellation.Token));
        }

        [Fact]
        public void Two_tools_with_the_same_name_are_refused()
        {
            AIFunction first = AIFunctionFactory.Create(() => 1, "same");
            AIFunction second = AIFunctionFactory.Create(() => 2, "same");

            ArgumentException error = Assert.Throws<ArgumentException>(
                () => new AgentLoop(new ScriptedChatClient(), new[] { first, second }, AgentLoopOptions.Default));

            Assert.Contains("'same'", error.Message, StringComparison.Ordinal);
        }

        [Fact]
        public void Limits_below_one_are_refused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new AgentLoopOptions(0, 1000, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AgentLoopOptions(1, 0, null));
        }

        private static FunctionCallContent Call(string callId, string toolName, params (string Name, object? Value)[] arguments)
        {
            return new FunctionCallContent(callId, toolName, Reply.Arguments(arguments));
        }

        /// <summary>The tool results the loop had sent by model call number <paramref name="call"/> (1-based).</summary>
        private static List<FunctionResultContent> ResultsSentOn(ScriptedChatClient model, int call)
        {
            return model.Requests[call - 1]
                .Where(message => message.Role == ChatRole.Tool)
                .SelectMany(message => message.Contents)
                .OfType<FunctionResultContent>()
                .ToList();
        }

        private static string? Text(object? value)
        {
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private AgentLoop Loop(ScriptedChatClient model, int maxSteps = 8, long maxTokens = 20_000)
        {
            return new AgentLoop(model, Tools(), new AgentLoopOptions(maxSteps, maxTokens, null));
        }

        private List<AIFunction> Tools()
        {
            Dictionary<string, string> facts = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "Human", "ears = 2" },
                { "Van Gogh", "ears = 1" },
            };

            return new List<AIFunction>
            {
                AIFunctionFactory.Create(
                    (int a, int b) =>
                    {
                        _toolLog.Add("add(" + a + ", " + b + ")");
                        return a + b;
                    },
                    "add",
                    "Adds two whole numbers."),
                AIFunctionFactory.Create(
                    (string key) => facts.TryGetValue(key, out string? fact) ? fact : "nothing known",
                    "lookup",
                    "Looks up what is known about a graph."),
                AIFunctionFactory.Create(
                    new Func<int>(() => throw new InvalidOperationException("the graph is offline")),
                    "explode",
                    "Always fails."),
            };
        }
    }
}
