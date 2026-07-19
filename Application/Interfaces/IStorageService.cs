namespace Application.Interfaces
{
    public interface IStorageService
    {
        Task<string> UploadFileAsync(Stream fileStream, string fileName, string storageType);
        Task<Stream> DownloadFileAsync(string storagePath, string provider);
        Task DeleteFileAsync(string path);
    }
}
