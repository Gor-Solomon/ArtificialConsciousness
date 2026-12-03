using System;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Constants;
using Ac.Knowledge.Persistence;
using Ac.Knowledge.Persistence.Repositories;
using Ac.Knowledge.Samples;

namespace Ac.Cli.Commands
{
    /// <summary>
    /// "ac seed": saves the thesis Human / Van Gogh example into the database, but only when the database is
    /// empty. A save makes the database equal to the knowledge base, so seeding over existing data would delete
    /// it; that is refused. Running seed twice changes nothing.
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
            KnowledgeBase existing = await repository.LoadAsync(cancellationToken);

            if (!IsEmpty(existing))
            {
                _output.WriteLine(
                    "The database already has data (" + existing.Graphs.Count + " graphs, " + existing.Nodes.Count + " nodes, "
                    + existing.Connections.Count + " connections, " + existing.ConnectionTypes.Count + " connection types). Nothing changed.");
                return ExitCodes.Success;
            }

            KnowledgeBase sample = HumanVanGogh.Build().KnowledgeBase;
            await repository.SaveAsync(sample, cancellationToken);

            _output.WriteLine(
                "Saved the thesis example: " + sample.Graphs.Count + " graphs, " + sample.Nodes.Count + " nodes, "
                + sample.Connections.Count + " connections, " + sample.ConnectionTypes.Count + " connection types, "
                + sample.Attributes.Count + " attributes.");
            return ExitCodes.Success;
        }

        /// <summary>Empty means nothing a person entered: no graphs, nodes, connections or types, and only built-in attributes.</summary>
        private static bool IsEmpty(KnowledgeBase knowledgeBase)
        {
            return knowledgeBase.Graphs.Count == 0
                && knowledgeBase.Nodes.Count == 0
                && knowledgeBase.Connections.Count == 0
                && knowledgeBase.ConnectionTypes.Count == 0
                && knowledgeBase.Attributes.All(attribute => BuiltInAttributes.IsBuiltIn(attribute.Id));
        }
    }
}
