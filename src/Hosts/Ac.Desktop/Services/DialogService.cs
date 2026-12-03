using System;
using System.Windows;
using Ac.Desktop.ViewModels.Editors;
using Ac.Desktop.ViewModels.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Ac.Desktop.Services
{
    /// <summary>Opens each editor screen as a modal window over the main window, 900 by 600 as in 2019.</summary>
    public sealed class DialogService : IDialogService
    {
        private readonly IServiceProvider _services;

        public DialogService(IServiceProvider services)
        {
            _services = services;
        }

        public void ShowEditor<TEditor>()
            where TEditor : EditorViewModel
        {
            TEditor editor = _services.GetRequiredService<TEditor>();
            editor.Refresh();

            EditorWindow window = new EditorWindow
            {
                DataContext = editor,
                Owner = Application.Current.MainWindow,
            };
            window.ShowDialog();
        }
    }
}
