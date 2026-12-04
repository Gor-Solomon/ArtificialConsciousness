using Ac.Desktop.Services;
using Ac.Desktop.ViewModels.Editors.Attributes;
using Ac.Desktop.ViewModels.Editors.Connections;
using Ac.Desktop.ViewModels.Editors.ConnectionTypes;
using Ac.Desktop.ViewModels.Editors.Graphs;
using Ac.Desktop.ViewModels.Editors.Nodes;
using Ac.Desktop.ViewModels.Services;
using Ac.Desktop.ViewModels.Shell;
using Ac.Desktop.ViewModels.Workspace;
using Ac.Knowledge.Persistence;
using Ac.Knowledge.Persistence.Repositories;
using Ac.Knowledge.Services;
using Ac.Reasoning.Rules;
using Microsoft.Extensions.DependencyInjection;

namespace Ac.Desktop
{
    /// <summary>Wires the app together (Microsoft.Extensions.DependencyInjection replaces the 2019 Unity container).</summary>
    public static class CompositionRoot
    {
        public static ServiceProvider Build(string connectionString)
        {
            ServiceCollection services = new ServiceCollection();

            services.AddSingleton<IKnowledgeBaseRepository>(new KnowledgeBaseRepository(AcDatabase.CreateFactory(connectionString)));
            services.AddSingleton<IConnectionRuleChecker, RuleChecker>();
            services.AddSingleton<KnowledgeWorkspace>();
            services.AddSingleton<IMessageService, MessageService>();
            services.AddSingleton<IDialogService, DialogService>();

            services.AddSingleton<ShellViewModel>();
            services.AddSingleton<ShellWindow>();

            // A fresh editor each time a screen opens, so it always starts from the saved data.
            services.AddTransient<GraphsViewModel>();
            services.AddTransient<NodesViewModel>();
            services.AddTransient<ConnectionsViewModel>();
            services.AddTransient<ConnectionTypesViewModel>();
            services.AddTransient<AttributesViewModel>();

            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        }
    }
}
