namespace Ac.Cli.Commands
{
    /// <summary>One verb of the "ac" tool.</summary>
    public interface ICommand
    {
        /// <summary>Runs the command and returns the process exit code.</summary>
        int Execute(string argument);
    }
}
