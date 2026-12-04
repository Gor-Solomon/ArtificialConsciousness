using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ac.Desktop.ViewModels.Editors.Graphs;
using Ac.Desktop.ViewModels.Editors.Nodes;
using Ac.Desktop.ViewModels.Tests.Support;
using Ac.Desktop.ViewModels.Workspace;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Persistence.Repositories;
using Ac.Knowledge.Samples;
using Ac.Reasoning.Rules;
using Xunit;

namespace Ac.Desktop.ViewModels.Tests
{
    /// <summary>The screens over a real SQL Server database: a throw-away LocalDB database, never ACDatabase.</summary>
    public class SqlServerRoundTripTests
    {
        [SqlServerFact]
        public async Task What_a_screen_saves_is_in_the_database_after_a_restart()
        {
            using TestDatabase database = new TestDatabase();
            KnowledgeBaseRepository repository = new KnowledgeBaseRepository(database.Factory);
            await repository.SaveAsync(HumanVanGogh.Build().KnowledgeBase, CancellationToken.None);

            KnowledgeWorkspace workspace = new KnowledgeWorkspace(repository, new RuleChecker());
            await workspace.LoadAsync(CancellationToken.None);
            RecordingMessages messages = new RecordingMessages();

            GraphsViewModel graphs = new GraphsViewModel(workspace, messages);
            graphs.Refresh();
            graphs.NewCommand.Execute(null);
            graphs.Name = "Painter";
            await graphs.SaveCommand.ExecuteAsync();

            NodesViewModel nodes = new NodesViewModel(workspace, messages);
            nodes.Refresh();
            nodes.NewCommand.Execute(null);
            nodes.Name = "Painter";
            nodes.Data = "Նկարիչ";
            nodes.SelectedGraph = nodes.GraphChoices.Single(choice => choice.Label == "Painter");
            await nodes.SaveCommand.ExecuteAsync();

            graphs.Refresh();
            TestApp.Select(graphs, "Painter");
            graphs.SelectedEntryNode = graphs.EntryNodeChoices.Single(choice => choice.Label == "Painter");
            await graphs.SaveCommand.ExecuteAsync();

            Assert.Empty(messages.Errors);

            // A new start of the app: load from the database again.
            KnowledgeBase reloaded = await new KnowledgeBaseRepository(database.Factory).LoadAsync(CancellationToken.None);
            Graph painter = reloaded.FindGraph("Painter")!;
            Node entry = reloaded.GetNode(painter.EntryNodeId!.Value);
            Assert.Equal("Նկարիչ", entry.Data);
            Assert.Equal(3, reloaded.Graphs.Count);
        }
    }
}
