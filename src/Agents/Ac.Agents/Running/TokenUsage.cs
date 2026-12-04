using Microsoft.Extensions.AI;

namespace Ac.Agents.Running
{
    /// <summary>Tokens spent by one model call, or by a whole run.</summary>
    public readonly record struct TokenUsage
    {
        public TokenUsage(long inputTokens, long outputTokens, long totalTokens)
        {
            InputTokens = inputTokens;
            OutputTokens = outputTokens;
            TotalTokens = totalTokens;
        }

        public static TokenUsage Zero
        {
            get { return new TokenUsage(0, 0, 0); }
        }

        public long InputTokens { get; }

        public long OutputTokens { get; }

        /// <summary>The provider's total when it reports one, otherwise input plus output.</summary>
        public long TotalTokens { get; }

        /// <summary>Reads the usage a provider reported. A provider that reports nothing counts as zero.</summary>
        public static TokenUsage From(UsageDetails? details)
        {
            if (details is null)
            {
                return Zero;
            }

            long input = details.InputTokenCount ?? 0;
            long output = details.OutputTokenCount ?? 0;
            long total = details.TotalTokenCount ?? input + output;
            return new TokenUsage(input, output, total);
        }

        public TokenUsage Add(TokenUsage other)
        {
            return new TokenUsage(
                InputTokens + other.InputTokens,
                OutputTokens + other.OutputTokens,
                TotalTokens + other.TotalTokens);
        }
    }
}
