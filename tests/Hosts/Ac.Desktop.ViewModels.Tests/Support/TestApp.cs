using System.Linq;
using System.Threading;
using Ac.Desktop.ViewModels.Editors;
using Ac.Desktop.ViewModels.Workspace;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Samples;
using Ac.Reasoning.Rules;

namespace Ac.Desktop.ViewModels.Tests.Support
{
    /// <summary>The thesis example loaded into a workspace over an in-memory repository, as the app starts.</summary>
    public sealed class TestApp
    {
        public TestApp()
            : this(HumanVanGogh.Build().KnowledgeBase)
        {
        }

        public TestApp(KnowledgeBase stored)
        {
            Repository = new InMemoryRepository(stored);
            Messages = new RecordingMessages();
            Workspace = new KnowledgeWorkspace(Repository, new RuleChecker());
            Workspace.LoadAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        public InMemoryRepository Repository { get; }

        public RecordingMessages Messages { get; }

        public KnowledgeWorkspace Workspace { get; }

        /// <summary>Selects the side-list row with this name, as a click would.</summary>
        public static void Select(EditorViewModel editor, string name)
        {
            editor.SelectedItem = editor.Items.Single(item => item.Name == name);
        }

        /// <summary>Selects the row with this name and detail, for names that repeat (a node name in two graphs).</summary>
        public static void Select(EditorViewModel editor, string name, string detail)
        {
            editor.SelectedItem = editor.Items.Single(item => item.Name == name && item.Detail == detail);
        }
    }
}
