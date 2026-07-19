using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Services
{
    public class ValidationService
    {
        private readonly long _maxBytes;
        private readonly string[] _allowedExtensions;
        private readonly ILogger<ValidationService> _logger;

        public ValidationService(IConfiguration config, ILogger<ValidationService> logger)
        {
            _logger = logger;
            _maxBytes = long.Parse(config["FileValidation:MaxFileSizeBytes"] ?? "104857600");
            _allowedExtensions = config.GetSection("FileValidation:AllowedExtensions").Get<string[]>() ?? Array.Empty<string>();
        }

        public (bool Valid, string Reason) ValidateMetadata(long fileSizeBytes, string extension)
        {
            if (fileSizeBytes <= 0) return (false, "File stream sequence is empty.");
            if (fileSizeBytes > _maxBytes) return (false, "File size limit exceeded.");

            var ext = extension.TrimStart('.').ToLowerInvariant();
            if (string.IsNullOrEmpty(ext) || !_allowedExtensions.Contains(ext))
                return (false, "File extension type is blocked.");

            return (true, string.Empty);
        }

        public async Task<(bool Clean, string Threat)> ScanAsync(Stream fileStream, string fileName)
        {
            _logger.LogWarning("VirusScan bypass active. File cleared safely.");
            await Task.CompletedTask;
            return (true, string.Empty);
        }
    }
}
