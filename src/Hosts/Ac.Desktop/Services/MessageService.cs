using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Ac.Desktop.ViewModels.Services;

namespace Ac.Desktop.Services
{
    /// <summary>Shows errors and questions as message boxes over the window the user is working in.</summary>
    public sealed class MessageService : IMessageService
    {
        public Task ShowErrorAsync(string title, string message)
        {
            MessageBox.Show(ActiveWindow(), message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return Task.CompletedTask;
        }

        public Task<bool> ConfirmAsync(string title, string question)
        {
            MessageBoxResult answer = MessageBox.Show(ActiveWindow(), question, title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
            return Task.FromResult(answer == MessageBoxResult.Yes);
        }

        private static Window ActiveWindow()
        {
            return Application.Current.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive) ?? Application.Current.MainWindow;
        }
    }
}
