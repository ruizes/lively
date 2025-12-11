using Lively.Common.Services;
using System;

namespace Lively.AI
{
    public static class AIImageGeneratorFactory
    {
        public static IAIImageGenerator CreateGenerator(IHttpDownloadService downloadService)
        {
            return new StableDiffusionImageGenerator(downloadService);
        }

        public static IAIImageGenerator CreateGenerator(IHttpDownloadService downloadService, GeneratorConfig config)
        {
            var generator = new StableDiffusionImageGenerator(downloadService);
            generator.UpdateConfiguration(config);
            return generator;
        }
    }
}