namespace Ac.Agents.Running
{
    /// <summary>What happened to one tool call the model asked for.</summary>
    public enum ToolCallStatus
    {
        /// <summary>The tool ran and returned a result.</summary>
        Succeeded = 0,

        /// <summary>The model named a tool the agent does not have.</summary>
        UnknownTool = 1,

        /// <summary>The arguments could not be read, or the tool threw.</summary>
        Failed = 2,
    }
}
