using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.AI;

namespace Ac.Agents.Running
{
    /// <summary>The full record of one run of the <see cref="AgentLoop"/>: how it ended, and everything on the way.</summary>
    public sealed class AgentRun
    {
        public AgentRun(
            AgentOutcome outcome,
            string? answer,
            string? error,
            IReadOnlyList<ChatMessage> transcript,
            IReadOnlyList<AgentStep> steps,
            TokenUsage usage)
        {
            Outcome = outcome;
            Answer = answer;
            Error = error;
            Transcript = transcript;
            Steps = steps;
            Usage = usage;
        }

        public AgentOutcome Outcome { get; }

        /// <summary>The model's final text. Set only when <see cref="Outcome"/> is <see cref="AgentOutcome.Answered"/>.</summary>
        public string? Answer { get; }

        /// <summary>Why the model call failed. Set only when <see cref="Outcome"/> is <see cref="AgentOutcome.ModelFailed"/>.</summary>
        public string? Error { get; }

        /// <summary>The messages the run started with, followed by every model reply and tool result.</summary>
        public IReadOnlyList<ChatMessage> Transcript { get; }

        /// <summary>One entry per model call, in order.</summary>
        public IReadOnlyList<AgentStep> Steps { get; }

        /// <summary>Tokens spent by every model call of the run.</summary>
        public TokenUsage Usage { get; }

        /// <summary>Every tool call of the run, in the order the loop handled them.</summary>
        public IReadOnlyList<ToolInvocation> ToolInvocations
        {
            get { return Steps.SelectMany(step => step.ToolInvocations).ToList(); }
        }
    }
}
