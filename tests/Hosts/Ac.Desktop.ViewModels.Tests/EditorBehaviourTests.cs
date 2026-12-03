using System.Linq;
using System.Threading.Tasks;
using Ac.Desktop.ViewModels.Editors;
using Ac.Desktop.ViewModels.Editors.Graphs;
using Ac.Desktop.ViewModels.Tests.Support;
using Ac.Knowledge.Aggregates;
using Xunit;

namespace Ac.Desktop.ViewModels.Tests
{
    /// <summary>The side list, New, Save and Delete, shared by all five screens. Shown here on the Graphs screen.</summary>
    public class EditorBehaviourTests
    {
        [Fact]
        public void Opening_a_screen_lists_the_saved_items_and_selects_the_first()
        {
            TestApp app = new TestApp();
            GraphsViewModel graphs = new GraphsViewModel(app.Workspace, app.Messages);

            graphs.Refresh();

            Assert.Equal(new[] { "Human", "Van Gogh" }, graphs.Items.Select(item => item.Name));
            Assert.Equal("Human", graphs.SelectedItem?.Name);
            Assert.Equal("Human", graphs.Name);
        }

        [Fact]
        public void New_adds_one_unsaved_row_at_the_top_and_cannot_add_a_second()
        {
            TestApp app = new TestApp();
            GraphsViewModel graphs = new GraphsViewModel(app.Workspace, app.Messages);
            graphs.Refresh();

            graphs.NewCommand.Execute(null);

            Assert.True(graphs.IsNew);
            Assert.True(graphs.Items[0].IsNew);
            Assert.Equal(string.Empty, graphs.Name);
            Assert.False(graphs.NewCommand.CanExecute(null));
        }

        [Fact]
        public async Task Deleting_an_unsaved_row_only_removes_it_from_the_list()
        {
            TestApp app = new TestApp();
            GraphsViewModel graphs = new GraphsViewModel(app.Workspace, app.Messages);
            graphs.Refresh();
            graphs.NewCommand.Execute(null);

            await graphs.DeleteCommand.ExecuteAsync();

            Assert.DoesNotContain(graphs.Items, item => item.IsNew);
            Assert.Empty(app.Messages.Questions);
            Assert.Equal(0, app.Repository.SaveCount);
            Assert.True(graphs.NewCommand.CanExecute(null));
        }

        [Fact]
        public void Filtering_keeps_the_unsaved_edits_of_the_selected_item()
        {
            TestApp app = new TestApp();
            GraphsViewModel graphs = new GraphsViewModel(app.Workspace, app.Messages);
            graphs.Refresh();
            TestApp.Select(graphs, "Van Gogh");
            graphs.Description = "edited, not saved";

            graphs.FilterText = "gogh";

            Assert.Equal(new[] { "Van Gogh" }, graphs.Items.Select(item => item.Name));
            Assert.Equal("Van Gogh", graphs.SelectedItem?.Name);
            Assert.Equal("edited, not saved", graphs.Description);
        }

        [Fact]
        public void Filtering_out_the_selected_item_clears_the_form()
        {
            TestApp app = new TestApp();
            GraphsViewModel graphs = new GraphsViewModel(app.Workspace, app.Messages);
            graphs.Refresh();

            graphs.FilterText = "gogh";

            Assert.Null(graphs.SelectedItem);
            Assert.False(graphs.HasSelection);
            Assert.False(graphs.SaveCommand.CanExecute(null));
        }

        [Fact]
        public async Task A_blank_name_is_reported_and_nothing_is_saved()
        {
            TestApp app = new TestApp();
            GraphsViewModel graphs = new GraphsViewModel(app.Workspace, app.Messages);
            graphs.Refresh();
            graphs.NewCommand.Execute(null);
            graphs.Name = "   ";

            await graphs.SaveCommand.ExecuteAsync();

            Assert.Equal(new[] { "The graph needs a name." }, app.Messages.Errors);
            Assert.Equal(0, app.Repository.SaveCount);
            Assert.True(graphs.IsNew);
        }

        [Fact]
        public async Task A_database_failure_is_shown_and_the_unsaved_row_stays()
        {
            TestApp app = new TestApp();
            GraphsViewModel graphs = new GraphsViewModel(app.Workspace, app.Messages);
            graphs.Refresh();
            graphs.NewCommand.Execute(null);
            graphs.Name = "Painter";
            app.Repository.FailSaves = true;

            await graphs.SaveCommand.ExecuteAsync();

            string error = Assert.Single(app.Messages.Errors);
            Assert.Contains("Connection lost", error, System.StringComparison.Ordinal);
            Assert.True(graphs.IsNew);
            Assert.Equal("Painter", graphs.Name);
            Assert.Null(app.Workspace.Current.FindGraph("Painter"));
        }

        [Fact]
        public async Task Delete_asks_first_and_a_no_changes_nothing()
        {
            TestApp app = new TestApp();
            GraphsViewModel graphs = new GraphsViewModel(app.Workspace, app.Messages);
            graphs.Refresh();
            graphs.NewCommand.Execute(null);
            graphs.Name = "Painter";
            await graphs.SaveCommand.ExecuteAsync();
            app.Messages.ConfirmAnswer = false;

            await graphs.DeleteCommand.ExecuteAsync();

            Assert.Single(app.Messages.Questions);
            Assert.NotNull(app.Workspace.Current.FindGraph("Painter"));
            Assert.Equal("Painter", graphs.SelectedItem?.Name);
        }

        [Fact]
        public void An_empty_database_opens_with_an_empty_form()
        {
            TestApp app = new TestApp(KnowledgeBase.CreateWithBuiltInAttributes());
            GraphsViewModel graphs = new GraphsViewModel(app.Workspace, app.Messages);

            graphs.Refresh();

            Assert.Empty(graphs.Items);
            Assert.False(graphs.HasSelection);
            Assert.True(graphs.NewCommand.CanExecute(null));
            Assert.False(graphs.DeleteCommand.CanExecute(null));
        }

        [Fact]
        public void Items_show_their_detail()
        {
            ListItem item = new ListItem(3, "Ears", "Human");

            Assert.Equal("Ears (Human)", item.ToString());
            Assert.False(item.IsNew);
        }
    }
}
