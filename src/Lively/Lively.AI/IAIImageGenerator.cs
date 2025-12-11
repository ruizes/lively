using Lively.Models;
using System;
using System.Threading.Tasks;

namespace Lively.AI
{
    public interface IAIImageGenerator
    {
        /// <summary>
        /// Generate wallpaper using AI from text prompt.
        /// </summary>
        /// <param name="prompt">Text description of desired wallpaper</param>
        /// <param name="options">Generation options</param>
        /// <returns>Generated wallpaper data</returns>
        Task<GeneratedWallpaperResult> GenerateWallpaperAsync(string prompt, GenerationOptions options);
        
        /// <summary>
        /// Check if AI generator is available and configured.
        /// </summary>
        /// <returns>True if ready to generate</returns>
        bool IsGeneratorAvailable();
        
        /// <summary>
        /// Get current generator configuration.
        /// </summary>
        /// <returns>Configuration</returns>
        GeneratorConfig GetConfiguration();
        
        /// <summary>
        /// Update generator configuration.
        /// </summary>
        /// <param name="config">New configuration</param>
        void UpdateConfiguration(GeneratorConfig config);
    }
    
    public class GenerationOptions
    {
        /// <summary>
        /// Width of generated wallpaper
        /// </summary>
        public int Width { get; set; } = 3840;
        
        /// <summary>
        /// Height of generated wallpaper
        /// </summary>
        public int Height { get; set; } = 2160;
        
        /// <summary>
        /// Number of inference steps
        /// </summary>
        public int Steps { get; set; } = 25;
        
        /// <summary>
        /// Guidance scale
        /// </summary>
        public float CfgScale { get; set; } = 7.5f;
        
        /// <summary>
        /// Seed for generation (0 for random)
        /// </summary>
        public int Seed { get; set; } = 0;
        
        /// <summary>
        /// Negative prompt describing what to exclude
        /// </summary>
        public string NegativePrompt { get; set; } = "blurry, low quality, ugly, distorted";
        
        /// <summary>
        /// Wallpaper style/type
        /// </summary>
        public WallpaperStyle Style { get; set; } = WallpaperStyle.Anime;
        
        /// <summary>
        /// Make wallpaper animated
        /// </summary>
        public bool IsAnimated { get; set; } = true;
        
        /// <summary>
        /// Animation duration in seconds (for animated wallpapers)
        /// </summary>
        public int AnimationDuration { get; set; } = 10;
    }
    
    public enum WallpaperStyle
    {
        Anime,
        Realistic,
        Abstract,
        Fantasy,
        Cyberpunk,
        Landscape,
        Minimalist,
        PixelArt,
        OilPainting,
        Watercolor
    }
    
    public class GeneratedWallpaperResult
    {
        /// <summary>
        /// Generated wallpaper file path
        /// </summary>
        public string FilePath { get; set; }
        
        /// <summary>
        /// Wallpaper thumbnail path
        /// </summary>
        public string ThumbnailPath { get; set; }
        
        /// <summary>
        /// Generated wallpaper metadata
        /// </summary>
        public LibraryModel LibraryItem { get; set; }
        
        /// <summary>
        /// Generation seed used
        /// </summary>
        public int Seed { get; set; }
        
        /// <summary>
        /// Whether generation was successful
        /// </summary>
        public bool IsSuccessful { get; set; }
        
        /// <summary>
        /// Error message if failed
        /// </summary>
        public string ErrorMessage { get; set; }
    }
    
    public class GeneratorConfig
    {
        /// <summary>
        /// Stable Diffusion API endpoint
        /// </summary>
        public string ApiEndpoint { get; set; } = "http://localhost:7860";
        
        /// <summary>
        /// API key for authenticated services
        /// </summary>
        public string ApiKey { get; set; }
        
        /// <summary>
        /// Use local Stable Diffusion instance
        /// </summary>
        public bool UseLocalInstance { get; set; } = true;
        
        /// <summary>
        /// Model name to use for generation
        /// </summary>
        public string ModelName { get; set; } = "sdxl-base-1.0";
    }
}