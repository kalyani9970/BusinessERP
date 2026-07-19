using Application.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services
{
    public class FileValidationService:IFileValidationService
    {
        // 10 MB Max Limit for standard uploads
        private const long MaxFileSizeBytes = 10 * 1024 * 1024;

        // White-listed safe extensions
        private readonly string[] _allowedExtensions = { ".jpg", ".jpeg", ".png", ".pdf", ".docx", ".xlsx", ".txt", ".zip" };

        public (bool IsValid, string ErrorMessage) ValidateFile(Stream fileStream, string fileName, long fileSize)
        {
            // Check 1: Size validation
            if (fileSize > MaxFileSizeBytes)
            {
                return (false, $"File exceeds the maximum allowed size of {MaxFileSizeBytes / 1024 / 1024}MB.");
            }

            // Check 2: Extension validation
            var extension = Path.GetExtension(fileName)?.ToLower();
            if (string.IsNullOrEmpty(extension) || !_allowedExtensions.Contains(extension))
            {
                return (false, $"The file extension '{extension}' is not allowed. Safe files only.");
            }

            return (true, string.Empty);
        }
    }
}
