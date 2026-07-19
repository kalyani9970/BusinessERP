using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Hosting;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;

namespace Application.Services
{
    public class PreviewService
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<PreviewService> _logger;
        private static readonly string[] ImageExtensions = { "jpg", "jpeg", "png", "gif", "webp" };

        public PreviewService(IWebHostEnvironment env, ILogger<PreviewService> logger)
        {
            _env = env;
            _logger = logger;
        }

        public async Task<string?> GenerateThumbnailAsync(string sourceFilePath, int fileId, string extension)
        {
            if (!ImageExtensions.Contains(extension.ToLower().TrimStart('.'))) return null;

            var thumbDir = Path.Combine(_env.WebRootPath, "thumbs");
            Directory.CreateDirectory(thumbDir);
            var thumbPath = Path.Combine(thumbDir, $"{fileId}.jpg");

            try
            {
                using var image = await SixLabors.ImageSharp.Image.LoadAsync(sourceFilePath);
                image.Mutate(x => x.Resize(new ResizeOptions { Size = new Size(300, 300), Mode = ResizeMode.Max }));
                await image.SaveAsJpegAsync(thumbPath);
                return thumbPath;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Thumbnail compilation error for asset ID {Id}", fileId);
                return null;
            }
        }
    }
}
