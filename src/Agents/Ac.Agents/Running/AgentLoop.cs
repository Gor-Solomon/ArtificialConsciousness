using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.AI;

namespace Ac.Agents.Running
{
    /// <summary>
    /// The hand-written tool loop (milestone task 6.1). It sends the conversation and the tool definitions to the
    /// model; while the model asks for tools, it runs them and appends their results; it stops on a final answer, the
    /// step limit or the token limit.
    /// </summary>
    /// <remarks>
    /// Every run ends in an <see cref="AgentRun"/>, never in an exception: an unknown tool, a tool that throws and a
    /// model call that throws are all recorded. The one exception that escapes is cancellation the caller asked for.
    /// The <see cref="IChatClient"/> given here must not invoke tools itself (do not wrap it in
    /// <c>FunctionInvokingChatClient</c>), or the loop would never see the calls.
    /// </remarks>
    public sealed class AgentLoop
    {
        private readonly IChatClient _chatClient;
        private readonly Dictionary<string, AIFunction> _tools;
        private readonly AgentLoopOptions _options;

        public AgentLoop(IChatClient chatClient, IEnumerable<AIFunction> tools, AgentLoopOptions options)
        {
            ArgumentNullException.ThrowIfNull(chatClient);
            ArgumentNullException.ThrowIfNull(tools);
            ArgumentNullException.ThrowIfNull(options);
            _chatClient = chatClient;
            _options = options;
            _tools = new Dictionary<string, AIFunction>(StringComparer.Ordinal);

            foreach (AIFunction tool in tools)
            {
                if (tool is null)
                {
                    throw new ArgumentException("The tool list contains null.", nameof(tools));
                }

                if (!_tools.TryAdd(tool.Name, tool))
                {
                    throw new ArgumentException("Two tools are named '" + tool.Name + "'.", nameof(tools));
                }
            }
        }

        /// <summary>The names of the tools the model may call, in ordinal order.</summary>
        public IReadOnlyList<string> ToolNames
        {
            get { return _tools.Keys.OrderBy(name => name, StringComparer.Ordinal).ToList(); }
        }

        /// <summary>
        /// Runs the loop on a copy of <paramref name="messages"/>; the caller's list is not changed.
        /// </summary>
        /// <exception cref="OperationCanceledException">Only when <paramref name="cancellationToken"/> is cancelled.</exception>
        public async Task<AgentRun> RunAsync(IEnumerable<ChatMessage> messages, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(messages);
            List<ChatMessage> transcript = new List<ChatMessage>(messages);
            List<AgentStep> steps = new List<AgentStep>();
            TokenUsage usage = TokenUsage.Zero;
            ChatOptions chatOptions = CreateChatOptions();

            for (int number = 1; number <= _options.MaxSteps; number++)
            {
                ChatResponse response;
                try
                {
                    response = await _chatClient
                        .GetResponseAsync(transcript, chatOptions, cancellationToken)
                        .ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
#pragma warning disable CA1031 // A failing model call is an outcome of the run, whatever the provider throws.
                catch (Exception exception)
#pragma warning restore CA1031
                {
                    return new AgentRun(AgentOutcome.ModelFailed, null, exception.Message, transcript, steps, usage);
                }

                TokenUsage stepUsage = TokenUsage.From(response.Usage);
                usage = usage.Add(stepUsage);
                transcript.AddRange(response.Messages);

                List<FunctionCallContent> calls = response.Messages
                    .SelectMany(message => message.Contents)
                    .OfType<FunctionCallContent>()
                    .ToList();

                if (calls.Count == 0)
                {
                    steps.Add(new AgentStep(number, stepUsage, Array.Empty<ToolInvocation>()));
                    string text = response.Text.Trim();
                    return text.Length == 0
                        ? new AgentRun(AgentOutcome.EmptyResponse, null, null, transcript, steps, usage)
                        : new AgentRun(AgentOutcome.Answered, text, null, transcript, steps, usage);
                }

                // The calls are answered even when a limit stops the run right after, so that the transcript never
                // ends on a call without its result and can be continued or replayed as it is.
                List<ToolInvocation> invocations = new List<ToolInvocation>();
                List<AIContent> results = new List<AIContent>();
                foreach (FunctionCallContent call in calls)
                {
                    ToolInvocation invocation = await InvokeAsync(call, cancellationToken).ConfigureAwait(false);
                    invocations.Add(invocation);
                    results.Add(new FunctionResultContent(call.CallId, invocation.Error ?? invocation.Result));
                }

                transcript.Add(new ChatMessage(ChatRole.Tool, results));
                steps.Add(new AgentStep(number, stepUsage, invocations));

                if (usage.TotalTokens >= _options.MaxTokens)
                {
                    return new AgentRun(AgentOutcome.TokenLimitReached, null, null, transcript, steps, usage);
                }
            }

            return new AgentRun(AgentOutcome.StepLimitReached, null, null, transcript, steps, usage);
        }

        private ChatOptions CreateChatOptions()
        {
            ChatOptions chatOptions = _options.ChatOptions?.Clone() ?? new ChatOptions();
            chatOptions.Tools = _tools.Values.Cast<AITool>().ToList();
            chatOptions.ToolMode = _tools.Count == 0 ? ChatToolMode.None : ChatToolMode.Auto;
            return chatOptions;
        }

        private async Task<ToolInvocation> InvokeAsync(FunctionCallContent call, CancellationToken cancellationToken)
        {
            Dictionary<string, object?> arguments = call.Arguments is null
                ? new Dictionary<string, object?>(StringComparer.Ordinal)
                : new Dictionary<string, object?>(call.Arguments, StringComparer.Ordinal);

            if (!_tools.TryGetValue(call.Name, out AIFunction? tool))
            {
                string unknown = "Unknown tool '" + call.Name + "'. Available tools: "
                    + (_tools.Count == 0 ? "none" : string.Join(", ", ToolNames)) + ".";
                return new ToolInvocation(call.CallId, call.Name, arguments, ToolCallStatus.UnknownTool, null, unknown);
            }

            if (call.Exception is not null)
            {
                string unreadable = "The arguments for tool '" + call.Name + "' could not be read: "
                    + call.Exception.Message;
                return new ToolInvocation(call.CallId, call.Name, arguments, ToolCallStatus.Failed, null, unreadable);
            }

            try
            {
                object? result = await tool
                    .InvokeAsync(new AIFunctionArguments(arguments), cancellationToken)
                    .ConfigureAwait(false);
                return new ToolInvocation(call.CallId, call.Name, arguments, ToolCallStatus.Succeeded, result, null);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
#pragma warning disable CA1031 // A failing tool is reported back to the model, whatever it throws.
            catch (Exception exception)
#pragma warning restore CA1031
            {
                string failed = "Tool '" + call.Name + "' failed: " + exception.Message;
                return new ToolInvocation(call.CallId, call.Name, arguments, ToolCallStatus.Failed, null, failed);
            }
        }
    }
}
