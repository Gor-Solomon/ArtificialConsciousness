using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.AI;

namespace Ac.Agents.Tests.Support
{
    /// <summary>Builds the replies a <see cref="ScriptedChatClient"/> gives.</summary>
    public static class Reply
    {
        public static ChatResponse Text(string text)
        {
            return Text(text, 0);
        }

        public static ChatResponse Text(string text, long totalTokens)
        {
            ChatResponse response = new ChatResponse(new ChatMessage(ChatRole.Assistant, text));
            response.Usage = Usage(totalTokens);
            return response;
        }

        public static ChatResponse ToolCall(string callId, string toolName, params (string Name, object? Value)[] arguments)
        {
            return ToolCalls(0, new FunctionCallContent(callId, toolName, Arguments(arguments)));
        }

        public static ChatResponse ToolCalls(long totalTokens, params FunctionCallContent[] calls)
        {
            ChatMessage message = new ChatMessage(ChatRole.Assistant, calls.Cast<AIContent>().ToList());
            ChatResponse response = new ChatResponse(message);
            response.Usage = Usage(totalTokens);
            return response;
        }

        public static ChatResponse Empty()
        {
            return new ChatResponse(new ChatMessage(ChatRole.Assistant, new List<AIContent>()));
        }

        public static Dictionary<string, object?> Arguments(params (string Name, object? Value)[] arguments)
        {
            return arguments.ToDictionary(argument => argument.Name, argument => argument.Value);
        }

        private static UsageDetails Usage(long totalTokens)
        {
            UsageDetails usage = new UsageDetails();
            usage.InputTokenCount = totalTokens / 2;
            usage.OutputTokenCount = totalTokens - (totalTokens / 2);
            usage.TotalTokenCount = totalTokens;
            return usage;
        }
    }
}
