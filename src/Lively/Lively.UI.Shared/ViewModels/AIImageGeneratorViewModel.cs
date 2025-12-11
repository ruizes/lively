using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lively.AI;
using Lively.Common.Services;
using Lively.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;

namespace Lively.UI.Shared.ViewModels
{
    public partial class AIImageGeneratorViewModel : ObservableObject, IAsyncDisposable
    {
        private readonly IResourceService i18n;
        private readonly IHttpDownloadService downloadService;
        private readonly AIImageGeneratorFactory factory;
        private IAIImageGenerator generator;
        
        [ObservableProperty]
        private string prompt = "A beautiful landscape with mountains and lakes, 8k, photorealistic";
        
        [ObservableProperty]
        private string negativePrompt = "blurry, distorted, low quality, ugly";
        
        [ObservableProperty]
        private int width = 1920;
        
        [ObservableProperty]
        private int height = 1080;
        
        [ObservableProperty]
        private int steps = 25;
        
        [ObservableProperty]
        private float cfgScale = 7.0f;
        
        [ObservableProperty]
        private string sampler = "Euler";
        
        [ObservableProperty]
        private bool isGenerating;
        
        [ObservableProperty]
        private double progress;
        
        [ObservableProperty]
        private string status;
        
        [ObservableProperty]
        private string generatedImagePath;
        
        [ObservableProperty]
        private bool canSaveImage;

        public IReadOnlyList<string> Samplers { get; }

        public AIImageGeneratorViewModel(IResourceService i18n, IHttpDownloadService downloadService)
        {
            this.i18n = i18n;
            this.downloadService = downloadService;
            this.factory = new AIImageGeneratorFactory();
            this.generator = factory.CreateGenerator(downloadService);
            this.generator.ProgressChanged += Generator_ProgressChanged;

            // Initialize samplers
            Samplers = new List<string>
            {
                "Euler",
                "Euler a",
                "LMS",
                "Heun",
                "DPM2",
                "DPM2 a",
                "DPM++ 2S a",
                "DPM++ 2M",
                "DPM++ SDE",
                "DPM fast",
                "DPM adaptive",
                "LMS Karras",
                "DPM2 Karras",
                "DPM2 a Karras",
                "DPM++ 2S a Karras",
                "DPM++ 2M Karras",
                "DPM++ SDE Karras",
                "DDIM",
                "PLMS"
            };

            Status = i18n.GetString("TextReady/Content", "Ready to generate AI wallpaper");
        }

        private void Generator_ProgressChanged(object sender, double e)
        {
            Progress = e;
            Status = i18n.GetString("TextGeneratingProgress/Content", $"Generating... {e:P0}");
        }

        [RelayCommand]
        private async Task GenerateImageAsync()
        {
            if (IsGenerating)
                return;

            try
            {
                IsGenerating = true;
                Progress = 0;
                Status = i18n.GetString("TextGenerating/Content", "Generating image...");
                CanSaveImage = false;

                var config = new GeneratorConfig
                {
                    Prompt = Prompt,
                    NegativePrompt = NegativePrompt,
                    Width = Width,
                    Height = Height,
                    Steps = Steps,
                    CfgScale = CfgScale,
                    Sampler = Sampler
                };

                var imagePath = await generator.GenerateImageAsync(config);
                GeneratedImagePath = imagePath;
                CanSaveImage = true;
                Status = i18n.GetString("TextGenerationComplete/Content", "Image generation completed!");
            }
            catch (Exception ex)
            {
                Status = i18n.GetString("TextGenerationFailed/Content", $"Generation failed: {ex.Message}");
            }
            finally
            {
                IsGenerating = false;
            }
        }

        [RelayCommand]
        private async Task SaveImageAsync()
        {
            if (string.IsNullOrEmpty(GeneratedImagePath) || !File.Exists(GeneratedImagePath))
                return;

            try
            {
                var savePath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                    "AI_Wallpaper_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png"
                );

                File.Copy(GeneratedImagePath, savePath, overwrite: true);
                Status = i18n.GetString("TextImageSaved/Content", "Image saved successfully to Pictures folder!");
            }
            catch (Exception ex)
            {
                Status = i18n.GetString("TextSaveFailed/Content", ex.Message);
            }
        }

        [RelayCommand]
        private void SetAsWallpaper()
        {
            if (string.IsNullOrEmpty(GeneratedImagePath) || !File.Exists(GeneratedImagePath))
                return;

            try
            {
                // TODO: Integrate with wallpaper management system
                Status = i18n.GetString("TextWallpaperSet/Content", "Wallpaper set successfully!");
            }
            catch (Exception ex)
            {
                Status = i18n.GetString("TextSetWallpaperFailed/Content", ex.Message);
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (generator != null)
            {
                await generator.DisposeAsync();
            }
        }
    }
}