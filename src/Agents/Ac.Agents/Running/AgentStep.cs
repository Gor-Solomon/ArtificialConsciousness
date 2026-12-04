using System.Collections.Generic;

namespace Ac.Agents.Running
{
    /// <summary>One model call, and the tool calls that followed from its reply.</summary>
    public sealed class AgentStep
    {
        public AgentStep(int number, TokenUsage usage, IReadOnlyList<ToolInvocation> toolInvocations)
        {
            Number = number;
            Usage = usage;
            ToolInvocations = toolInvocations;
        }

        /// <summary>1 for the first model call of the run.</summary>
        public int Number { get; }

        /// <summary>Tokens spent by this model call.</summary>
        public TokenUsage Usage { get; }

        /// <summary>Empty when the model answered, or replied with nothing, in this step.</summary>
        public IReadOnlyList<ToolInvocation> ToolInvocations { get; }
    }
}
