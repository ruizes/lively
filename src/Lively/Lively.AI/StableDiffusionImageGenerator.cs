using Lively.Models;
using Lively.Models.Enums;
using Lively.Common.Services;
using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;

namespace Lively.AI
{
    public class StableDiffusionImageGenerator : IAIImageGenerator
    {
        private readonly IHttpDownloadService downloadService;
        private readonly HttpClient httpClient;
        private GeneratorConfig config;

        public StableDiffusionImageGenerator(IHttpDownloadService downloadService)
        {
            this.downloadService = downloadService;
            this.httpClient = new HttpClient();
            this.config = new GeneratorConfig();
        }

        public bool IsGeneratorAvailable()
        {
            try
            {
                var response = httpClient.GetAsync($"{config.ApiEndpoint}/sdapi/v1/model").Result;
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public GeneratorConfig GetConfiguration()
        {
            return config;
        }

        public void UpdateConfiguration(GeneratorConfig config)
        {
            this.config = config;
            if (!string.IsNullOrEmpty(config.ApiEndpoint) && !config.ApiEndpoint.EndsWith("/"))
            {
                this.config.ApiEndpoint += "/";
            }
        }

        public async Task<GeneratedWallpaperResult> GenerateWallpaperAsync(string prompt, GenerationOptions options)
        {
            var result = new GeneratedWallpaperResult();
            
            try
            {
                if (options.Seed == 0)
                {
                    options.Seed = new Random().Next(int.MaxValue);
                }
                result.Seed = options.Seed;

                var stylePrompt = GetStylePrompt(options.Style);
                var fullPrompt = $"{prompt}, {stylePrompt}, 4k, high resolution, wallpaper, detailed";

                if (options.IsAnimated)
                {
                    return await GenerateAnimatedWallpaperAsync(fullPrompt, options, result);
                }
                else
                {
                    return await GenerateStaticWallpaperAsync(fullPrompt, options, result);
                }
            }
            catch (Exception ex)
            {
                result.IsSuccessful = false;
                result.ErrorMessage = ex.Message;
                return result;
            }
        }

        private async Task<GeneratedWallpaperResult> GenerateStaticWallpaperAsync(string prompt, GenerationOptions options, GeneratedWallpaperResult result)
        {
            var payload = new
            {
                prompt = prompt,
                negative_prompt = options.NegativePrompt,
                width = options.Width,
                height = options.Height,
                steps = options.Steps,
                cfg_scale = options.CfgScale,
                seed = options.Seed,
                sampler_name = "DPM++ 2M Karras",
                restore_faces = true,
                batch_size = 1
            };

            var json = JsonConvert.SerializeObject(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync($"{config.ApiEndpoint}sdapi/v1/txt2img", content);
            response.EnsureSuccessStatusCode();

            var responseData = await response.Content.ReadAsStringAsync();
            var generationResponse = JsonConvert.DeserializeObject<GenerationResponse>(responseData);

            return await ProcessGenerationResult(generationResponse, options, result);
        }

        private async Task<GeneratedWallpaperResult> GenerateAnimatedWallpaperAsync(string prompt, GenerationOptions options, GeneratedWallpaperResult result)
        {
            // Generate multiple frames for animation
            var framesDir = Path.Combine(Path.GetTempPath(), "LivelyAI", $"anim_{Guid.NewGuid()}");
            Directory.CreateDirectory(framesDir);

            try
            {
                var frameCount = options.AnimationDuration * 10; // 10 FPS
                for (int i = 0; i < frameCount; i++)
                {
                    var framePrompt = $"{prompt}, frame {i} of {frameCount}, subtle movement";
                    var payload = new
                    {
                        prompt = framePrompt,
                        negative_prompt = options.NegativePrompt,
                        width = options.Width,
                        height = options.Height,
                        steps = options.Steps / 2, // Faster generation for animation
                        cfg_scale = options.CfgScale,
                        seed = options.Seed + i,
                        sampler_name = "DPM++ 2M Karras"
                    };

                    var json = JsonConvert.SerializeObject(payload);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    var response = await httpClient.PostAsync($"{config.ApiEndpoint}sdapi/v1/txt2img", content);
                    var responseData = await response.Content.ReadAsStringAsync();
                    var generationResponse = JsonConvert.DeserializeObject<GenerationResponse>(responseData);

                    var frameData = Convert.FromBase64String(generationResponse.images[0].Split(',')[1]);
                    var framePath = Path.Combine(framesDir, $"frame_{i:D4}.png");
                    await File.WriteAllBytesAsync(framePath, frameData);
                }

                // Create animated GIF
                var outputPath = Path.Combine(Path.GetTempPath(), "LivelyAI", $"wallpaper_{Guid.NewGuid()}.gif");
                CreateGifFromFrames(framesDir, outputPath, 10);

                result.FilePath = outputPath;
                result.IsSuccessful = true;
                
                await CreateThumbnail(result);
                await CreateLibraryItem(result, prompt, WallpaperType.gif);
                
                return result;
            }
            finally
            {
                if (Directory.Exists(framesDir))
                {
                    Directory.Delete(framesDir, true);
                }
            }
        }

        private async Task<GeneratedWallpaperResult> ProcessGenerationResult(GenerationResponse response, GenerationOptions options, GeneratedWallpaperResult result)
        {
            var imageData = Convert.FromBase64String(response.images[0].Split(',')[1]);
            
            var outputDir = Path.Combine(Path.GetTempPath(), "LivelyAI");
            Directory.CreateDirectory(outputDir);
            
            var ext = options.IsAnimated ? ".gif" : ".png";
            var outputPath = Path.Combine(outputDir, $"wallpaper_{Guid.NewGuid()}{ext}");
            await File.WriteAllBytesAsync(outputPath, imageData);
            
            result.FilePath = outputPath;
            result.IsSuccessful = true;
            
            await CreateThumbnail(result);
            await CreateLibraryItem(result, response.parameters.prompt, options.IsAnimated ? WallpaperType.gif : WallpaperType.video);
            
            return result;
        }

        private async Task CreateThumbnail(GeneratedWallpaperResult result)
        {
            try
            {
                using (var image = Image.FromFile(result.FilePath))
                {
                    var thumbnailPath = Path.Combine(Path.GetDirectoryName(result.FilePath), 
                        $"thumbnail_{Path.GetFileNameWithoutExtension(result.FilePath)}.png");
                    
                    using (var thumbnail = image.GetThumbnailImage(256, 144, null, IntPtr.Zero))
                    {
                        thumbnail.Save(thumbnailPath, ImageFormat.Png);
                    }
                    result.ThumbnailPath = thumbnailPath;
                }
            }
            catch { }
        }

        private async Task CreateLibraryItem(GeneratedWallpaperResult result, string prompt, WallpaperType type)
        {
            var libraryItem = new LibraryModel
            {
                Title = "AI Generated Wallpaper",
                Desc = prompt,
                Author = "Lively AI",
                FilePath = result.FilePath,
                ImagePath = result.ThumbnailPath ?? result.FilePath,
                ThumbnailPath = result.ThumbnailPath ?? result.FilePath,
                LivelyInfo = new LivelyInfoModel
                {
                    Title = "AI Generated Wallpaper",
                    Desc = prompt,
                    Author = "Lively AI",
                    Type = type,
                    FileName = Path.GetFileName(result.FilePath),
                    IsAbsolutePath = true,
                    Tags = { "ai", "generated" }
                }
            };
            
            result.LibraryItem = libraryItem;
        }

        private string GetStylePrompt(WallpaperStyle style)
        {
            return style switch
            {
                WallpaperStyle.Anime => "anime style, vibrant colors, beautiful lighting",
                WallpaperStyle.Realistic => "photorealistic, ultra detailed, 8k",
                WallpaperStyle.Abstract => "abstract art, minimalist, geometric patterns",
                WallpaperStyle.Fantasy => "fantasy art, magical, ethereal",
                WallpaperStyle.Cyberpunk => "cyberpunk, neon lights, futuristic",
                WallpaperStyle.Landscape => "landscape photography, nature, scenic",
                WallpaperStyle.Minimalist => "minimalist, clean, simple design",
                WallpaperStyle.PixelArt => "pixel art, retro game style",
                WallpaperStyle.OilPainting => "oil painting, impressionist style",
                WallpaperStyle.Watercolor => "watercolor painting, soft colors",
                _ => "",
            };
        }

        private void CreateGifFromFrames(string framesDir, string outputPath, int fps)
        {
            var frameFiles = Directory.GetFiles(framesDir, "*.png").OrderBy(f => f).ToArray();
            if (frameFiles.Length == 0) return;

            using (var firstFrame = Image.FromFile(frameFiles[0]))
            {
                var gifEncoder = GetEncoder(ImageFormat.Gif);
                var encoderParams = new EncoderParameters(1);
                encoderParams.Param[0] = new EncoderParameter(Encoder.SaveFlag, (long)EncoderValue.MultiFrame);

                firstFrame.Save(outputPath, gifEncoder, encoderParams);

                encoderParams.Param[0] = new EncoderParameter(Encoder.SaveFlag, (long)EncoderValue.FrameDimensionTime);
                var delay = 100 / fps;
                encoderParams.Param[0] = new EncoderParameter(Encoder.Delay, delay);

                for (int i = 1; i < frameFiles.Length; i++)
                {
                    using (var frame = Image.FromFile(frameFiles[i]))
                    {
                        firstFrame.SaveAdd(frame, encoderParams);
                    }
                }

                encoderParams.Param[0] = new EncoderParameter(Encoder.SaveFlag, (long)EncoderValue.Flush);
                firstFrame.SaveAdd(encoderParams);
            }
        }

        private ImageCodecInfo GetEncoder(ImageFormat format)
        {
            return ImageCodecInfo.GetImageDecoders()
                .FirstOrDefault(c => c.FormatID == format.Guid);
        }
    }

    internal class GenerationResponse
    {
        public string[] images { get; set; }
        public GenerationParameters parameters { get; set; }
    }

    internal class GenerationParameters
    {
        public string prompt { get; set; }
        public string negative_prompt { get; set; }
        public int width { get; set; }
        public int height { get; set; }
    }
}