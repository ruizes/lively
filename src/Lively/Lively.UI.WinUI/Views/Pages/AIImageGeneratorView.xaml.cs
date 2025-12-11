using Lively.UI.Shared.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace Lively.UI.WinUI.Views.Pages
{
    public sealed partial class AIImageGeneratorView : Page
    {
        public AIImageGeneratorViewModel ViewModel { get; }

        public AIImageGeneratorView()
        {
            this.InitializeComponent();
            ViewModel = App.GetService<AIImageGeneratorViewModel>();
        }
    }
}