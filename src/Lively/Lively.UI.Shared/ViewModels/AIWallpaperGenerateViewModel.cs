using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lively.Common.Services;
using Lively.ML.AI;
using Lively.Models;
using Lively.Models.Enums;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace Lively.UI.Shared.ViewModels
{
    public partial class AIWallpaperGenerateViewModel : ObservableObject
    {
        private readonly IResourceService i18n;
        private readonly IAIGenerateService aiGenerateService;

        [ObservableProperty]
        private string prompt = "";

        [ObservableProperty]
        private string resolution = "1920x1080";

        public ObservableCollection<string> Resolutions { get; set; } = new ObservableCollection<string>
        {
            "1920x1080",
            "2560x1440",
            "3840x2160"
        };

        [ObservableProperty]
        private int duration = 10;

        [ObservableProperty]
        private bool isGenerating = false;

        [ObservableProperty]
        private string status = "";

        [ObservableProperty]
        private string generatedWallpaperPath;

        [RelayCommand]
        private async Task SetWallpaperAsync()
        {
            if (string.IsNullOrEmpty(GeneratedWallpaperPath))
            {
                Status = i18n.GetString("NoWallpaperGenerated/Content");
                return;
            }

            try
            {
                Status = i18n.GetString("SettingWallpaper/Content");
                await wallpaperService.SetWallpaperAsync(GeneratedWallpaperPath);
                Status = i18n.GetString("WallpaperSet/Content");
            }
            catch (Exception ex)
            {
                Status = $"{i18n.GetString("ErrorSettingWallpaper/Content")}: {ex.Message}";
            }
        }
        public AIWallpaperGenerateViewModel(IResourceService i18n, IAIGenerateService aiGenerateService)
        {
            this.i18n = i18n;
            this.aiGenerateService = aiGenerateService;
        }

        [RelayCommand]
        private async Task GenerateWallpaperAsync()
        {
            if (string.IsNullOrEmpty(Prompt))
            {
                Status = i18n.GetString("ErrorPromptRequired/Content");
                return;
            }

            IsGenerating = true;
            Status = i18n.GetString("GeneratingWallpaper/Content");

            try
            {
                // 调用AI生成服务
                var path = await aiGenerateService.GenerateWallpaperAsync(Prompt, Resolution, Duration);
                GeneratedWallpaperPath = path;
                Status = i18n.GetString("WallpaperGenerated/Content");
            // 将生成的壁纸添加到壁纸库
            var wallpaper = new WallpaperModel
            {
                Id = Guid.NewGuid(),
                Title = "AI生成壁纸",
                Description = Prompt,
                Path = path,
                Type = WallpaperType.Image,
                Duration = Duration,
                IsFavorite = false,
                IsActive = false,
                Created = DateTime.Now
            };
            
            // 这里可以添加将壁纸保存到数据库或壁纸库的逻辑
            }
            catch (Exception ex)
            {
                Status = $"{i18n.GetString("ErrorGeneratingWallpaper/Content")}: {ex.Message}";
            }
            finally
            {
                IsGenerating = false;
            }
        }
    }
}
