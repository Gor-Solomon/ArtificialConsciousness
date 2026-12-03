using System;
using System.Collections.Generic;

namespace Ac.Cli
{
    /// <summary>The parsed command line: a command name, its free-text argument and the --json switch.</summary>
    public sealed class CommandLineOptions
    {
        private CommandLineOptions(string commandName, string argument, bool json, bool showHelp)
        {
            CommandName = commandName;
            Argument = argument;
            Json = json;
            ShowHelp = showHelp;
        }

        public string CommandName { get; }

        public string Argument { get; }

        public bool Json { get; }

        public bool ShowHelp { get; }

        /// <summary>False when a command that needs an argument was given none.</summary>
        public bool IsValid
        {
            get
            {
                bool needsArgument = CommandName == "ask" || CommandName == "show";
                return !needsArgument || Argument.Length > 0;
            }
        }

        public static CommandLineOptions Parse(string[] args)
        {
            ArgumentNullException.ThrowIfNull(args);

            bool json = false;
            List<string> words = new List<string>();
            foreach (string arg in args)
            {
                if (arg == "--json")
                {
                    json = true;
                }
                else
                {
                    words.Add(arg);
                }
            }

            if (words.Count == 0 || words[0] == "-h" || words[0] == "--help")
            {
                return new CommandLineOptions(string.Empty, string.Empty, json, showHelp: true);
            }

            string argument = string.Join(" ", words.GetRange(1, words.Count - 1)).Trim();
            return new CommandLineOptions(words[0], argument, json, showHelp: false);
        }
    }
}
