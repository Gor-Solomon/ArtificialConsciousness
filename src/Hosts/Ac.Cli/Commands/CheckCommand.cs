using System;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Persistence;
using Ac.Knowledge.Persistence.Repositories;
using Ac.Reasoning.Rules;

namespace Ac.Cli.Commands
{
    /// <summary>
    /// "ac check": reads the database and reports every connection rule that does not parse and every stored
    /// connection that breaks its type's rule (ADR 0004). Read-only. Exits non-zero when anything is reported.
    /// </summary>
    public sealed class CheckCommand : ICommand
    {
        private readonly string _connectionString;
        private readonly TextWriter _output;

        public CheckCommand(string connectionString, TextWriter output)
        {
            _connectionString = connectionString;
            _output = output;
        }

        public int Execute(string argument)
        {
            try
            {
                return ExecuteAsync(CancellationToken.None).GetAwaiter().GetResult();
            }
            catch (DbException exception)
            {
                Console.Error.WriteLine("ac: cannot use the database: " + exception.Message);
                Console.Error.WriteLine("    Is SQL Server running? (net start MSSQLSERVER, as admin)");
                return ExitCodes.DatabaseError;
            }
        }

        private async Task<int> ExecuteAsync(CancellationToken cancellationToken)
        {
            KnowledgeBaseRepository repository = new KnowledgeBaseRepository(AcDatabase.CreateFactory(_connectionString));
            KnowledgeBase knowledgeBase = await repository.LoadAsync(cancellationToken);
            return Report(knowledgeBase, _output);
        }

        /// <summary>Writes the audit of <paramref name="knowledgeBase"/> and returns the exit code.</summary>
        public static int Report(KnowledgeBase knowledgeBase, TextWriter output)
        {
            ArgumentNullException.ThrowIfNull(knowledgeBase);
            ArgumentNullException.ThrowIfNull(output);

            IReadOnlyList<RuleProblem> problems = RuleAudit.Run(knowledgeBase);
            int rules = knowledgeBase.ConnectionTypes.Count(type => !string.IsNullOrWhiteSpace(type.Rule));
            foreach (RuleProblem problem in problems)
            {
                output.WriteLine(problem.Description);
            }

            output.WriteLine(
                (problems.Count == 0 ? "No problems" : problems.Count + (problems.Count == 1 ? " problem" : " problems"))
                + ": " + rules + (rules == 1 ? " rule" : " rules") + " checked against "
                + knowledgeBase.Connections.Count + " connections.");
            return problems.Count == 0 ? ExitCodes.Success : ExitCodes.CheckFailed;
        }
    }
}
