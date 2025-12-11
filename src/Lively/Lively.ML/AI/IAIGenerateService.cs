using System;
using System.Threading.Tasks;

namespace Lively.ML.AI
{
    public interface IAIGenerateService
    {
        Task<string> GenerateWallpaperAsync(string prompt, string resolution, int duration);
    }
}
