using System;
using System.Threading;
using System.Windows;
using Ac.Desktop.ViewModels.Workspace;
using Ac.Knowledge.Exceptions;
using Ac.Knowledge.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Ac.Desktop
{
    /// <summary>
    /// Entry point of the desktop app. Loads the whole knowledge base from ACDatabase (or the database named by
    /// AC_CONNECTION_STRING) before the main window opens; if that fails, says why and exits.
    /// </summary>
    public static class Program
    {
        private const int Success = 0;
        private const int DatabaseError = 1;
        private const int InvalidData = 2;

        [STAThread]
        public static int Main()
        {
            string connectionString = AcDatabase.ResolveConnectionString();
            using ServiceProvider services = CompositionRoot.Build(connectionString);

            App app = new App();
            app.InitializeComponent();

            string database = DatabaseLabel.From(connectionString);
            KnowledgeWorkspace workspace = services.GetRequiredService<KnowledgeWorkspace>();
            try
            {
                // No UI exists yet, so there is no synchronisation context to deadlock on.
                workspace.LoadAsync(CancellationToken.None).GetAwaiter().GetResult();
            }
            catch (PersistenceFailedException exception)
            {
                ShowStartupError(
                    "Cannot open " + database + "." + Environment.NewLine + Environment.NewLine
                    + exception.Message + Environment.NewLine + Environment.NewLine
                    + "Is SQL Server running? Set " + AcDatabase.ConnectionStringVariable + " to use another database.");
                return DatabaseError;
            }
            catch (DomainException exception)
            {
                ShowStartupError(
                    database + " holds data the kernel refuses, so nothing was loaded." + Environment.NewLine + Environment.NewLine
                    + exception.Error + ": " + exception.Message);
                return InvalidData;
            }

            ShellWindow window = services.GetRequiredService<ShellWindow>();
            window.Title = "Artificial Consciousness — " + database;
            app.Run(window);
            return Success;
        }

        private static void ShowStartupError(string message)
        {
            MessageBox.Show(message, "Artificial Consciousness", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
