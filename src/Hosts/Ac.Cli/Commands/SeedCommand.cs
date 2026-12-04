using System;
using System.Data.Common;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Persistence;
using Ac.Knowledge.Persistence.Repositories;
using Ac.Knowledge.Samples;
using Ac.Reasoning.Rules;

namespace Ac.Cli.Commands
{
    /// <summary>
    /// "ac seed": adds the thesis Human / Van Gogh example to the database, next to whatever is already there.
    /// The database is loaded first and saved back with the additions, so existing data is kept. If a graph named
    /// Human or Van Gogh already exists, nothing changes, so running seed twice is harmless.
    /// </summary>
    public sealed class SeedCommand : ICommand
    {
        private readonly string _connectionString;
        private readonly TextWriter _output;

        public SeedCommand(string connectionString, TextWriter output)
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
            knowledgeBase.UseRuleChecker(new RuleChecker());

            if (knowledgeBase.FindGraph("Human") != null || knowledgeBase.FindGraph("Van Gogh") != null)
            {
                _output.WriteLine("The example is already in the database (a graph named Human or Van Gogh exists). Nothing changed.");
                return ExitCodes.Success;
            }

            int graphsBefore = knowledgeBase.Graphs.Count;
            int nodesBefore = knowledgeBase.Nodes.Count;
            int connectionsBefore = knowledgeBase.Connections.Count;

            HumanVanGogh.AddTo(knowledgeBase);
            await repository.SaveAsync(knowledgeBase, cancellationToken);

            _output.WriteLine(
                "Added the thesis example: " + (knowledgeBase.Graphs.Count - graphsBefore) + " graphs, "
                + (knowledgeBase.Nodes.Count - nodesBefore) + " nodes, "
                + (knowledgeBase.Connections.Count - connectionsBefore) + " connections. Existing data kept: "
                + graphsBefore + " graphs, " + nodesBefore + " nodes, " + connectionsBefore + " connections.");
            return ExitCodes.Success;
        }
    }
}
