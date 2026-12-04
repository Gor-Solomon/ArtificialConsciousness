using System;
using Microsoft.Extensions.AI;

namespace Ac.Agents.Running
{
    /// <summary>Limits and model settings for the <see cref="AgentLoop"/>.</summary>
    public sealed class AgentLoopOptions
    {
        public const int DefaultMaxSteps = 8;
        public const long DefaultMaxTokens = 20_000;

        public AgentLoopOptions(int maxSteps, long maxTokens, ChatOptions? chatOptions)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(maxSteps, 1);
            ArgumentOutOfRangeException.ThrowIfLessThan(maxTokens, 1);
            MaxSteps = maxSteps;
            MaxTokens = maxTokens;
            ChatOptions = chatOptions;
        }

        public static AgentLoopOptions Default
        {
            get { return new AgentLoopOptions(DefaultMaxSteps, DefaultMaxTokens, null); }
        }

        /// <summary>The most model calls one run may make.</summary>
        public int MaxSteps { get; }

        /// <summary>
        /// The token budget of one run, counted over every model call. The run stops once the total reaches it, unless
        /// the reply that reached it is already the final answer.
        /// </summary>
        public long MaxTokens { get; }

        /// <summary>
        /// Model settings sent with every call, such as the model id or temperature. The loop works on a copy and sets
        /// its tools on the copy, so this object is never changed.
        /// </summary>
        public ChatOptions? ChatOptions { get; }
    }
}
