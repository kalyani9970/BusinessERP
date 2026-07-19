using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.UploadChunk
{
    public class UploadChunkCommandHandler: IRequestHandler<UploadChunkCommand, int?>
    {
        private readonly IApplicationDbContext _context;
        private readonly IStorageService _storageService;

        public UploadChunkCommandHandler(IApplicationDbContext context, IStorageService storageService)
        {
            _context = context;
            _storageService = storageService;
        }

        public async Task<int?> Handle(UploadChunkCommand request, CancellationToken cancellationToken)
        {
            // 1. Create a safe temporary staging folder unique to this upload pipeline session
            string tempDir = Path.Combine(Path.GetTempPath(), "ERP_ChunkUploads", request.UploadGuid);
            if (!Directory.Exists(tempDir))
            {
                Directory.CreateDirectory(tempDir);
            }

            // Save this specific block part to disk (e.g., /tempDir/3.part)
            string chunkFilePath = Path.Combine(tempDir, $"{request.ChunkNumber}.part");
            using (var fileStream = new FileStream(chunkFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await request.ChunkStream.CopyToAsync(fileStream, cancellationToken);
            }

            // 2. Check if all parts have arrived successfully
            string[] writtenChunks = Directory.GetFiles(tempDir, "*.part");
            if (writtenChunks.Length < request.TotalChunks)
            {
                // Not done yet! Return null to signal to the controller to acknowledge this block receipt
                return null;
            }

            // 3. FINAL MERGE ENGINE: All pieces are here! 
            string finalAssemblyPath = Path.Combine(tempDir, request.FileName);
            using (var finalStream = new FileStream(finalAssemblyPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                for (int i = 1; i <= request.TotalChunks; i++)
                {
                    string partialChunkFile = Path.Combine(tempDir, $"{i}.part");
                    if (!File.Exists(partialChunkFile))
                    {
                        throw new FileNotFoundException($"Missing sequential file slice sequence: Part {i}");
                    }

                    using (var partialStream = new FileStream(partialChunkFile, FileMode.Open, FileAccess.Read))
                    {
                        await partialStream.CopyToAsync(finalStream, cancellationToken);
                    }
                }
            }

            // 4. ROUTE COMPLETED FILE: Feed the stitched stream right back into your existing storage router
            int fileId;
            using (var uploadReadStream = new FileStream(finalAssemblyPath, FileMode.Open, FileAccess.Read))
            {
                var storageConfig = await _context.StorageConfigs
                    .FirstOrDefaultAsync(x => x.Company_Id == request.Company_Id && x.Status == "Active", cancellationToken);

                string targetProvider = storageConfig?.Provider ?? "Local";
                string physicalStoragePath = await _storageService.UploadFileAsync(uploadReadStream, request.FileName, targetProvider);

                var fileEntity = new FileEntity
                {
                    File_Name = request.FileName,
                    Original_Name = request.FileName,
                    Extension = Path.GetExtension(request.FileName),
                    Mime_Type = request.ContentType,
                    File_Size = request.TotalFileSize,
                    Path = physicalStoragePath,
                    Storage_Type = targetProvider,
                    Status = "Active",
                    Company_Id = request.Company_Id,
                    Folder_Id = request.Folder_Id == 0 ? null : request.Folder_Id,
                    Created_By = request.Created_By,
                    Created_Date = DateTime.UtcNow
                };

                _context.Files.Add(fileEntity);
                await _context.SaveChangesAsync(cancellationToken);
                fileId = fileEntity.Id;
            }

            // 5. CLEAN UP: Wipe the staging temporary files from the webserver workspace entirely
            try
            {
                Directory.Delete(tempDir, recursive: true);
            }
            catch { /* Log non-blocking cleanup telemetry failures if needed */ }

            return fileId;
        }
    }
}
