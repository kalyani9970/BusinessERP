using Application.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services
{
    public class LocalStorageService:IStorageService
    {
        private readonly string _storageFolder = Path.Combine(Directory.GetCurrentDirectory(), "UploadedFiles");

        public LocalStorageService()
        {
            // Automatically create the physical folder on your hard drive if it doesn't exist
            if (!Directory.Exists(_storageFolder))
            {
                Directory.CreateDirectory(_storageFolder);
            }
        }

        public async Task<string> UploadFileAsync(Stream fileStream, string fileName, string storageType)
        {
            // Generate a unique file path locally
            var uniqueFileName = $"{Guid.NewGuid()}_{fileName}";
            var fullPath = Path.Combine(_storageFolder, uniqueFileName);

            using var targetStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write);
            await fileStream.CopyToAsync(targetStream);

            return fullPath; // Returns the full physical path to save in your SQL database
        }

        public async Task<Stream> DownloadFileAsync(string storagePath, string provider)
        {
            // DEV MODE OPTIMIZATION: If the file physically exists locally, stream it 
            // even if the DB says "AWS" or "Azure" (since real cloud services aren't built yet)
            if (File.Exists(storagePath))
            {
                return new FileStream(storagePath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
            }

            // If it's a true cloud deployment and the local file isn't there, throw the exception
            if (provider != "Local")
            {
                throw new NotImplementedException($"Download from live cloud provider '{provider}' is not configured yet.");
            }

            throw new FileNotFoundException("The requested physical file was not found on the server disk.");
        }

        public Task DeleteFileAsync(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            return Task.CompletedTask;
        }
    }
}
