using Lively.UI.Shared.ViewModels;
using Microsoft.UI.Xaml.Controls;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace Lively.UI.WinUI.Views.Pages
{
    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class AddWallpaperCreateView : Page
    {
        public AddWallpaperCreateView(AddWallpaperCreateViewModel vm)
        {
            this.InitializeComponent();
            this.DataContext = vm;
        }

        private void ListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedItem = (AddWallpaperCreateModel)e.AddedItems[0];
            if (selectedItem.CreateType == WallpaperCreateType.ai)
            {
                // 导航到AI壁纸生成页面
                ((Frame)Parent).Navigate(typeof(AIWallpaperGenerateView));
            }
        }
    }
}
