using System.Threading.Tasks;
using Ac.Desktop.ViewModels.Editors.Attributes;
using Ac.Desktop.ViewModels.Editors.Connections;
using Ac.Desktop.ViewModels.Editors.ConnectionTypes;
using Ac.Desktop.ViewModels.Editors.Graphs;
using Ac.Desktop.ViewModels.Editors.Nodes;
using Ac.Desktop.ViewModels.Shell;
using Ac.Desktop.ViewModels.Tests.Support;
using Xunit;

namespace Ac.Desktop.ViewModels.Tests
{
    public class ShellTests
    {
        [Fact]
        public void Each_button_opens_its_screen()
        {
            TestApp app = new TestApp();
            RecordingDialogs dialogs = new RecordingDialogs();
            ShellViewModel shell = new ShellViewModel(app.Workspace, dialogs);

            shell.OpenGraphsCommand.Execute(null);
            shell.OpenNodesCommand.Execute(null);
            shell.OpenConnectionsCommand.Execute(null);
            shell.OpenConnectionTypesCommand.Execute(null);
            shell.OpenAttributesCommand.Execute(null);

            Assert.Equal(
                new[] { typeof(GraphsViewModel), typeof(NodesViewModel), typeof(ConnectionsViewModel), typeof(ConnectionTypesViewModel), typeof(AttributesViewModel) },
                dialogs.Shown);
        }

        [Fact]
        public async Task The_status_bar_counts_follow_saved_changes()
        {
            TestApp app = new TestApp();
            ShellViewModel shell = new ShellViewModel(app.Workspace, new RecordingDialogs());
            Assert.StartsWith("2 graphs · 9 nodes · 8 connections · 5 connection types · 6 attributes", shell.Summary, System.StringComparison.Ordinal);

            await app.Workspace.ChangeAsync(kb => kb.AddGraph("Painter", null, isAbstract: false), default);

            Assert.StartsWith("3 graphs", shell.Summary, System.StringComparison.Ordinal);
        }

        [Fact]
        public void Start_new_session_clears_the_user_box_and_greets()
        {
            TestApp app = new TestApp();
            ShellViewModel shell = new ShellViewModel(app.Workspace, new RecordingDialogs());
            shell.UserText = "hello";

            shell.StartSessionCommand.Execute(null);

            Assert.Equal(string.Empty, shell.UserText);
            Assert.StartsWith("Session started at ", shell.AgentText, System.StringComparison.Ordinal);
        }
    }
}
