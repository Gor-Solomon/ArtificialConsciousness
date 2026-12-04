namespace Ac.Agents.Running
{
    /// <summary>How a run of the <see cref="AgentLoop"/> ended. Every run ends in exactly one of these.</summary>
    public enum AgentOutcome
    {
        /// <summary>The model replied with text and asked for no tool.</summary>
        Answered = 0,

        /// <summary>The model replied with neither text nor a tool call.</summary>
        EmptyResponse = 1,

        /// <summary>The model was still asking for tools when the step limit was reached.</summary>
        StepLimitReached = 2,

        /// <summary>The model was still asking for tools when the token limit was reached or passed.</summary>
        TokenLimitReached = 3,

        /// <summary>The call to the model threw. <see cref="AgentRun.Error"/> holds the message.</summary>
        ModelFailed = 4,
    }
}
