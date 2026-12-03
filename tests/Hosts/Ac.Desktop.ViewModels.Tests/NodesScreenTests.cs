using System.Linq;
using System.Threading.Tasks;
using Ac.Desktop.ViewModels.Editors;
using Ac.Desktop.ViewModels.Editors.Nodes;
using Ac.Desktop.ViewModels.Tests.Support;
using Ac.Knowledge.Constants;
using Ac.Knowledge.Entities;
using Xunit;

namespace Ac.Desktop.ViewModels.Tests
{
    public class NodesScreenTests
    {
        [Fact]
        public void Node_names_that_repeat_are_told_apart_by_their_graph()
        {
            TestApp app = new TestApp();
            NodesViewModel nodes = new NodesViewModel(app.Workspace, app.Messages);

            nodes.Refresh();

            Assert.Equal(new[] { "Human", "Van Gogh" }, nodes.Items.Where(item => item.Name == "Ears").Select(item => item.Detail));
        }

        [Fact]
        public async Task A_new_node_keeps_Armenian_data_and_its_attributes()
        {
            TestApp app = new TestApp();
            NodesViewModel nodes = new NodesViewModel(app.Workspace, app.Messages);
            nodes.Refresh();

            nodes.NewCommand.Execute(null);
            nodes.Name = "Name";
            nodes.Data = "Վինսենթ";
            nodes.SelectedGraph = nodes.GraphChoices.Single(choice => choice.Label == "Van Gogh");
            nodes.Attributes.Single(choice => choice.Id == BuiltInAttributes.Instance.Value).IsSelected = true;
            await nodes.SaveCommand.ExecuteAsync();

            Node saved = app.Repository.Stored.Nodes.Single(node => node.Name == "Name");
            Assert.Equal("Վինսենթ", saved.Data);
            Assert.Equal(new[] { BuiltInAttributes.Instance }, saved.AttributeIds);
            Assert.Equal("Van Gogh", app.Repository.Stored.GetGraph(saved.GraphId).Name);
            Assert.Empty(app.Messages.Errors);
        }

        [Fact]
        public async Task An_existing_node_is_edited_in_place_and_keeps_its_graph()
        {
            TestApp app = new TestApp();
            NodesViewModel nodes = new NodesViewModel(app.Workspace, app.Messages);
            nodes.Refresh();
            TestApp.Select(nodes, "Ears", "Van Gogh");
            Assert.False(nodes.IsNew);

            nodes.Data = "one";
            await nodes.SaveCommand.ExecuteAsync();

            Node saved = app.Repository.Stored.Nodes.Single(node => node.Name == "Ears" && node.Data == "one");
            Assert.Equal("Van Gogh", app.Repository.Stored.GetGraph(saved.GraphId).Name);
            Assert.Equal("Ears", nodes.SelectedItem?.Name);
        }

        [Fact]
        public void A_node_lists_its_connections_in_both_directions()
        {
            TestApp app = new TestApp();
            NodesViewModel nodes = new NodesViewModel(app.Workspace, app.Messages);
            nodes.Refresh();

            TestApp.Select(nodes, "Human", "Human");

            Assert.Equal(
                new[] { "Body (Human)", "Ears (Human)", "Legs (Human)", "Profession (Human)", "Speak (Human)" },
                nodes.ConnectionsFrom.Select(edge => edge.OtherNode));
            EdgeSummary fromVanGogh = Assert.Single(nodes.ConnectionsTo);
            Assert.Equal("Van Gogh (Van Gogh)", fromVanGogh.OtherNode);
            Assert.Equal("IS A", fromVanGogh.Type);
            Assert.Equal(100m, fromVanGogh.Weight);
        }

        [Fact]
        public async Task A_node_with_connections_is_not_deleted()
        {
            TestApp app = new TestApp();
            NodesViewModel nodes = new NodesViewModel(app.Workspace, app.Messages);
            nodes.Refresh();
            TestApp.Select(nodes, "Speak");

            await nodes.DeleteCommand.ExecuteAsync();

            Assert.Equal(new[] { "Node 'Speak' still has connections." }, app.Messages.Errors);
            Assert.Contains(app.Workspace.Current.Nodes, node => node.Name == "Speak");
        }
    }
}
