using System.Threading;
using System.Threading.Tasks;
using Ac.Desktop.ViewModels.Tests.Support;
using Ac.Desktop.ViewModels.Workspace;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Exceptions;
using Ac.Knowledge.Samples;
using Ac.Reasoning.Rules;
using Xunit;

namespace Ac.Desktop.ViewModels.Tests
{
    /// <summary>The screens show only what the database holds: a change is kept only once it is saved.</summary>
    public class WorkspaceTests
    {
        [Fact]
        public async Task A_saved_change_becomes_current_and_raises_Changed()
        {
            TestApp app = new TestApp();
            int changes = 0;
            app.Workspace.Changed += (sender, e) => changes++;

            await app.Workspace.ChangeAsync(kb => kb.AddGraph("Painter", null, isAbstract: false), CancellationToken.None);

            Assert.NotNull(app.Workspace.Current.FindGraph("Painter"));
            Assert.NotNull(app.Repository.Stored.FindGraph("Painter"));
            Assert.Equal(1, changes);
        }

        [Fact]
        public async Task A_change_the_kernel_refuses_saves_nothing()
        {
            TestApp app = new TestApp();
            KnowledgeBase before = app.Workspace.Current;

            DomainException refused = await Assert.ThrowsAsync<DomainException>(() =>
                app.Workspace.ChangeAsync(kb => kb.AddGraph("Human", null, isAbstract: false), CancellationToken.None));

            Assert.Equal(DomainError.DuplicateName, refused.Error);
            Assert.Same(before, app.Workspace.Current);
            Assert.Equal(0, app.Repository.SaveCount);
        }

        [Fact]
        public async Task A_failed_save_leaves_the_screen_as_the_database_is()
        {
            TestApp app = new TestApp();
            app.Repository.FailSaves = true;

            await Assert.ThrowsAsync<PersistenceFailedException>(() =>
                app.Workspace.ChangeAsync(kb => kb.AddGraph("Painter", null, isAbstract: false), CancellationToken.None));

            Assert.Null(app.Workspace.Current.FindGraph("Painter"));
        }

        [Fact]
        public async Task A_database_that_cannot_be_read_is_reported_as_a_persistence_failure()
        {
            InMemoryRepository repository = new InMemoryRepository(HumanVanGogh.Build().KnowledgeBase) { FailLoads = true };
            KnowledgeWorkspace workspace = new KnowledgeWorkspace(repository, new RuleChecker());

            PersistenceFailedException failure = await Assert.ThrowsAsync<PersistenceFailedException>(() => workspace.LoadAsync(CancellationToken.None));

            Assert.Contains("Server not found", failure.Message, System.StringComparison.Ordinal);
            Assert.False(workspace.IsLoaded);
        }
    }
}
