using System;
using Ac.Cli.Commands;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Exceptions;
using Ac.Knowledge.Persistence;
using Ac.Knowledge.Samples;
using Ac.Reasoning.Rules;
using Ac.Reasoning.Services;

namespace Ac.Cli
{
    /// <summary>
    /// Entry point of the "ac" tool. Until persistence lands (milestone 2.2), the knowledge base is the
    /// thesis example built in memory on every run.
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            CommandLineOptions options = CommandLineOptions.Parse(args);

            if (options.ShowHelp)
            {
                Usage.Write(Console.Out);
                return ExitCodes.Success;
            }

            if (!options.IsValid)
            {
                Usage.Write(Console.Error);
                return ExitCodes.UsageError;
            }

            KnowledgeBase knowledgeBase = HumanVanGogh.Build().KnowledgeBase;
            knowledgeBase.UseRuleChecker(new RuleChecker());
            IReasoner reasoner = new Reasoner(knowledgeBase);

            ICommand? command = CreateCommand(options, knowledgeBase, reasoner);
            if (command == null)
            {
                Console.Error.WriteLine("ac: unknown command '" + options.CommandName + "'.");
                return ExitCodes.UsageError;
            }

            try
            {
                return command.Execute(options.Argument);
            }
            catch (DomainException exception)
            {
                Console.Error.WriteLine("ac: " + exception.Message);
                return ExitCodes.DomainError;
            }
        }

        private static ICommand? CreateCommand(CommandLineOptions options, KnowledgeBase knowledgeBase, IReasoner reasoner)
        {
            switch (options.CommandName)
            {
                case "ask":
                    return new AskCommand(knowledgeBase, reasoner, Console.Out, options.Json);
                case "show":
                    return new ShowCommand(knowledgeBase, Console.Out);
                case "graphs":
                    return new GraphsCommand(knowledgeBase, Console.Out);
                case "bench":
                    return new BenchCommand(Console.Out);
                case "check":
                    return new CheckCommand(AcDatabase.ResolveConnectionString(), Console.Out);
                case "seed":
                    return new SeedCommand(AcDatabase.ResolveConnectionString(), Console.Out);
                default:
                    return null;
            }
        }
    }
}
