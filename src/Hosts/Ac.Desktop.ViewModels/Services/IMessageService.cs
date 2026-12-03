using System.Threading.Tasks;

namespace Ac.Desktop.ViewModels.Services
{
    /// <summary>Tells the user something or asks a yes/no question. The WPF host shows message boxes; tests record calls.</summary>
    public interface IMessageService
    {
        Task ShowErrorAsync(string title, string message);

        Task<bool> ConfirmAsync(string title, string question);
    }
}
