using System.Linq;
using System.Threading.Tasks;
using Ac.Desktop.ViewModels.Editors;
using Ac.Desktop.ViewModels.Editors.Graphs;
using Ac.Desktop.ViewModels.Tests.Support;
using Ac.Knowledge.Entities;
using Xunit;

namespace Ac.Desktop.ViewModels.Tests
{
    public class GraphsScreenTests
    {
        [Fact]
        public async Task A_new_graph_is_saved_and_selected()
        {
            TestApp app = new TestApp();
            GraphsViewModel graphs = new GraphsViewModel(app.Workspace, app.Messages);
            graphs.Refresh();

            graphs.NewCommand.Execute(null);
            graphs.Name = " Painter ";
            graphs.Description = "Someone who paints";
            graphs.IsAbstract = true;
            await graphs.SaveCommand.ExecuteAsync();

            Graph saved = app.Repository.Stored.FindGraph("Painter")!;
            Assert.Equal("Someone who paints", saved.Description);
            Assert.True(saved.IsAbstract);
            Assert.Equal("Painter", graphs.SelectedItem?.Name);
            Assert.False(graphs.IsNew);
            Assert.Empty(app.Messages.Errors);
        }

        [Fact]
        public void A_graph_shows_its_nodes_connections_and_entry_node()
        {
            TestApp app = new TestApp();
            GraphsViewModel graphs = new GraphsViewModel(app.Workspace, app.Messages);
            graphs.Refresh();

            TestApp.Select(graphs, "Van Gogh");

            Assert.Equal("Van Gogh", graphs.SelectedEntryNode?.Label);
            Assert.DoesNotContain(graphs.EntryNodeChoices, choice => choice.Id == null);
            Assert.Equal(new[] { "Van Gogh", "Ears", "Profession" }, graphs.Nodes.Select(node => node.Name));
            ConnectionSummary isA = graphs.Connections[0];
            Assert.Equal("Van Gogh (Van Gogh)", isA.NodeA);
            Assert.Equal("IS A 100", isA.AToB);
            Assert.Equal("None 0", isA.BToA);
            Assert.Equal("Human (Human)", isA.NodeB);
            Assert.Equal(3, graphs.Connections.Count);
        }

        [Fact]
        public async Task The_entry_node_can_be_chosen_once_the_graph_has_nodes()
        {
            TestApp app = new TestApp();
            Graph painter = await app.Workspace.ChangeAsync(kb => kb.AddGraph("Painter", null, isAbstract: false), default);
            await app.Workspace.ChangeAsync(kb => kb.AddNode(painter.Id, "Painter", null), default);
            GraphsViewModel graphs = new GraphsViewModel(app.Workspace, app.Messages);
            graphs.Refresh();
            TestApp.Select(graphs, "Painter");
            Assert.Equal(Choice.NoneLabel, graphs.EntryNodeChoices[0].Label);

            graphs.SelectedEntryNode = graphs.EntryNodeChoices.Single(choice => choice.Label == "Painter");
            await graphs.SaveCommand.ExecuteAsync();

            Assert.NotNull(app.Repository.Stored.GetGraph(painter.Id).EntryNodeId);
            Assert.Empty(app.Messages.Errors);
        }

        [Fact]
        public async Task A_graph_with_nodes_is_not_deleted_and_the_kernel_says_why()
        {
            TestApp app = new TestApp();
            GraphsViewModel graphs = new GraphsViewModel(app.Workspace, app.Messages);
            graphs.Refresh();

            await graphs.DeleteCommand.ExecuteAsync();

            Assert.Equal(new[] { "Graph 'Human' still has nodes or connections." }, app.Messages.Errors);
            Assert.NotNull(app.Workspace.Current.FindGraph("Human"));
            Assert.Equal(0, app.Repository.SaveCount);
        }

        [Fact]
        public async Task An_empty_graph_is_deleted()
        {
            TestApp app = new TestApp();
            await app.Workspace.ChangeAsync(kb => kb.AddGraph("Painter", null, isAbstract: false), default);
            GraphsViewModel graphs = new GraphsViewModel(app.Workspace, app.Messages);
            graphs.Refresh();
            TestApp.Select(graphs, "Painter");

            await graphs.DeleteCommand.ExecuteAsync();

            Assert.Null(app.Repository.Stored.FindGraph("Painter"));
            Assert.DoesNotContain(graphs.Items, item => item.Name == "Painter");
        }
    }
}
