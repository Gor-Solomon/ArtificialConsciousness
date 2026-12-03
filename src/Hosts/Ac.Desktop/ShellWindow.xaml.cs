using Ac.Desktop.ViewModels.Shell;
using MahApps.Metro.Controls;

namespace Ac.Desktop
{
    /// <summary>The main window. All behaviour is in <see cref="ShellViewModel"/>.</summary>
    public partial class ShellWindow : MetroWindow
    {
        public ShellWindow(ShellViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}
