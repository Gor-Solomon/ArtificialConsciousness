using Ac.Desktop.ViewModels.Editors;

namespace Ac.Desktop.ViewModels.Services
{
    /// <summary>Opens an editor screen as a modal window, as the 2019 app did, and returns when the user closes it.</summary>
    public interface IDialogService
    {
        void ShowEditor<TEditor>()
            where TEditor : EditorViewModel;
    }
}
