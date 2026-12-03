using System;
using System.Collections.Generic;
using Ac.Desktop.ViewModels.Editors;
using Ac.Desktop.ViewModels.Services;

namespace Ac.Desktop.ViewModels.Tests.Support
{
    public sealed class RecordingDialogs : IDialogService
    {
        public List<Type> Shown { get; } = new List<Type>();

        public void ShowEditor<TEditor>()
            where TEditor : EditorViewModel
        {
            Shown.Add(typeof(TEditor));
        }
    }
}
