using System.Linq;
using System.Threading.Tasks;
using Ac.Desktop.ViewModels.Editors.Connections;
using Ac.Desktop.ViewModels.Tests.Support;
using Ac.Knowledge.Entities;
using Xunit;

namespace Ac.Desktop.ViewModels.Tests
{
    public class ConnectionsScreenTests
    {
        [Fact]
        public void Connections_read_as_sentences()
        {
            TestApp app = new TestApp();
            ConnectionsViewModel connections = new ConnectionsViewModel(app.Workspace, app.Messages);

            connections.Refresh();

            Assert.Contains(connections.Items, item => item.Name == "Van Gogh IS A Human" && item.Detail == "#6");
        }

        [Fact]
        public void An_override_shows_what_it_overrides()
        {
            TestApp app = new TestApp();
            ConnectionsViewModel connections = new ConnectionsViewModel(app.Workspace, app.Messages);
            connections.Refresh();

            connections.SelectedItem = connections.Items.Single(item => item.Detail == "#7");

            Assert.Equal("#2 Human Have A Ears", connections.SelectedOverride?.Label);
            Assert.Equal("Van Gogh", connections.SelectedGraph?.Label);
            Assert.DoesNotContain(connections.OverrideChoices, choice => choice.Id == 7);
        }

        [Fact]
        public async Task A_new_connection_starts_one_way_and_is_saved()
        {
            TestApp app = new TestApp();
            ConnectionsViewModel connections = new ConnectionsViewModel(app.Workspace, app.Messages);
            connections.Refresh();

            connections.NewCommand.Execute(null);
            Assert.Equal("None", connections.SelectedTypeBToA?.Label);
            Assert.Equal(100m, connections.WeightAToB);
            Assert.Equal(0m, connections.WeightBToA);

            connections.SelectedGraph = connections.GraphChoices.Single(choice => choice.Label == "Van Gogh");
            connections.SelectedNodeA = connections.NodeChoices.Single(choice => choice.Label == "Van Gogh (Van Gogh)");
            connections.SelectedNodeB = connections.NodeChoices.Single(choice => choice.Label == "Ears (Van Gogh)");
            connections.SelectedTypeAToB = connections.TypeChoices.Single(choice => choice.Label == "Can");
            connections.WeightAToB = 40m;
            await connections.SaveCommand.ExecuteAsync();

            Assert.Empty(app.Messages.Errors);
            Connection saved = app.Repository.Stored.Connections.Last();
            Assert.Equal(40m, saved.AToB.Weight.Value);
            Assert.Equal("Van Gogh", app.Repository.Stored.GetGraph(saved.GraphId!.Value).Name);
            Assert.Equal("Van Gogh Can Ears", connections.SelectedItem?.Name);
        }

        [Fact]
        public async Task A_link_to_an_inner_node_of_another_graph_is_refused_with_the_kernel_rule()
        {
            TestApp app = new TestApp();
            ConnectionsViewModel connections = new ConnectionsViewModel(app.Workspace, app.Messages);
            connections.Refresh();

            connections.NewCommand.Execute(null);
            connections.SelectedNodeA = connections.NodeChoices.Single(choice => choice.Label == "Van Gogh (Van Gogh)");
            connections.SelectedNodeB = connections.NodeChoices.Single(choice => choice.Label == "Speak (Human)");
            connections.SelectedTypeAToB = connections.TypeChoices.Single(choice => choice.Label == "Can");
            await connections.SaveCommand.ExecuteAsync();

            string error = Assert.Single(app.Messages.Errors);
            Assert.StartsWith("Node 'Speak' is neither in the connection's graph", error, System.StringComparison.Ordinal);
            Assert.True(connections.IsNew);
            Assert.Equal(0, app.Repository.SaveCount);
        }

        [Fact]
        public async Task A_connection_that_breaks_its_type_rule_is_refused_with_the_rule_reason()
        {
            TestApp app = new TestApp();
            ConnectionsViewModel connections = new ConnectionsViewModel(app.Workspace, app.Messages);
            connections.Refresh();

            connections.NewCommand.Execute(null);
            connections.SelectedNodeA = connections.NodeChoices.Single(choice => choice.Label == "Van Gogh (Van Gogh)");
            connections.SelectedNodeB = connections.NodeChoices.Single(choice => choice.Label == "Human (Human)");
            connections.SelectedTypeAToB = connections.TypeChoices.Single(choice => choice.Label == "Is Brother");
            await connections.SaveCommand.ExecuteAsync();

            string error = Assert.Single(app.Messages.Errors);
            Assert.StartsWith("Refused Van Gogh --Is Brother--> Human by the rule of 'Is Brother'", error, System.StringComparison.Ordinal);
            Assert.Contains("Van Gogh has no 'Mother' connection", error, System.StringComparison.Ordinal);
            Assert.Equal(0, app.Repository.SaveCount);
        }

        [Fact]
        public async Task A_weight_above_100_is_refused_by_the_kernel()
        {
            TestApp app = new TestApp();
            ConnectionsViewModel connections = new ConnectionsViewModel(app.Workspace, app.Messages);
            connections.Refresh();

            connections.WeightAToB = 1000m;
            await connections.SaveCommand.ExecuteAsync();

            Assert.Equal(new[] { "Weight 1000 is outside 0-100." }, app.Messages.Errors);
            Assert.Equal(0, app.Repository.SaveCount);
        }

        [Fact]
        public async Task A_connection_without_nodes_is_not_sent_to_the_kernel()
        {
            TestApp app = new TestApp();
            ConnectionsViewModel connections = new ConnectionsViewModel(app.Workspace, app.Messages);
            connections.Refresh();
            connections.NewCommand.Execute(null);

            await connections.SaveCommand.ExecuteAsync();

            Assert.Equal(new[] { "Choose node A and node B." }, app.Messages.Errors);
        }

        [Fact]
        public async Task An_overridden_connection_is_not_deleted()
        {
            TestApp app = new TestApp();
            ConnectionsViewModel connections = new ConnectionsViewModel(app.Workspace, app.Messages);
            connections.Refresh();
            connections.SelectedItem = connections.Items.Single(item => item.Detail == "#2");

            await connections.DeleteCommand.ExecuteAsync();

            string error = Assert.Single(app.Messages.Errors);
            Assert.Contains("overridden", error, System.StringComparison.Ordinal);
            Assert.Equal(8, app.Workspace.Current.Connections.Count);
        }
    }
}
