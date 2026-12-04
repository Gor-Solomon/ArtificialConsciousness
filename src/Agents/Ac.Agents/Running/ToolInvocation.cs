using System.Collections.Generic;

namespace Ac.Agents.Running
{
    /// <summary>One tool call the model asked for, and what the loop did with it.</summary>
    public sealed class ToolInvocation
    {
        public ToolInvocation(
            string callId,
            string toolName,
            IReadOnlyDictionary<string, object?> arguments,
            ToolCallStatus status,
            object? result,
            string? error)
        {
            CallId = callId;
            ToolName = toolName;
            Arguments = arguments;
            Status = status;
            Result = result;
            Error = error;
        }

        /// <summary>The id the model gave the call; the result sent back carries the same id.</summary>
        public string CallId { get; }

        public string ToolName { get; }

        public IReadOnlyDictionary<string, object?> Arguments { get; }

        public ToolCallStatus Status { get; }

        /// <summary>What the tool returned. Null unless <see cref="Status"/> is <see cref="ToolCallStatus.Succeeded"/>.</summary>
        public object? Result { get; }

        /// <summary>The message sent back to the model instead of a result. Null when the call succeeded.</summary>
        public string? Error { get; }
    }
}
