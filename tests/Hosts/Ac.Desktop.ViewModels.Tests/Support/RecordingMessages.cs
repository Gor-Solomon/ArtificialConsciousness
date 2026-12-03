using System.Collections.Generic;
using System.Threading.Tasks;
using Ac.Desktop.ViewModels.Services;

namespace Ac.Desktop.ViewModels.Tests.Support
{
    /// <summary>Records what the screens tell the user, and answers yes/no questions with <see cref="ConfirmAnswer"/>.</summary>
    public sealed class RecordingMessages : IMessageService
    {
        public List<string> Errors { get; } = new List<string>();

        public List<string> Questions { get; } = new List<string>();

        public bool ConfirmAnswer { get; set; } = true;

        public Task ShowErrorAsync(string title, string message)
        {
            Errors.Add(message);
            return Task.CompletedTask;
        }

        public Task<bool> ConfirmAsync(string title, string question)
        {
            Questions.Add(question);
            return Task.FromResult(ConfirmAnswer);
        }
    }
}
