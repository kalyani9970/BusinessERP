using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.UploadFile
{
    public class UploadMultipleFilesCommandHandler:IRequestHandler<UploadMultipleFilesCommand, List<int>>
    {
        private readonly IApplicationDbContext _context;
        private readonly IStorageService _storageService;

        public UploadMultipleFilesCommandHandler(IApplicationDbContext context, IStorageService storageService)
        {
            _context = context;
            _storageService = storageService;
        }

        public async Task<List<int>> Handle(UploadMultipleFilesCommand request, CancellationToken cancellationToken)
        {
            // 1. OPTIMIZATION: Look up storage config ONCE for all files
            var storageConfig = await _context.StorageConfigs.FirstOrDefaultAsync(x => x.Company_Id == request.Company_Id && x.Status == "Active", cancellationToken);

            string targetProvider = storageConfig?.Provider ?? "Local";
            var uploadedFileIds = new List<int>();
            var entitiesToSave = new List<FileEntity>();

            // 2. Process each file upload one by one safely
            foreach (var file in request.Files)
            {
                // Upload physically to Local, AWS, or Azure
                string storagePath = await _storageService.UploadFileAsync(file.File_Stream, file.File_Name, targetProvider);

                // Map meta data into entity collection
                var fileEntity = new FileEntity
                {
                    File_Name = file.File_Name,
                    Original_Name = file.File_Name,
                    Extension = Path.GetExtension(file.File_Name),
                    Mime_Type = file.Content_Type,
                    File_Size = file.Size,
                    Path = storagePath,
                    Storage_Type = targetProvider,
                    Status = "Active",
                    Company_Id = request.Company_Id,
                    Folder_Id = request.Folder_Id,
                    Created_By = request.Created_By,
                    Created_Date = DateTime.UtcNow
                };

                entitiesToSave.Add(fileEntity);
            }

            // 3. ATOMIC DB WRITE: Queue all metadata alterations together
            foreach (var entity in entitiesToSave)
            {
                _context.Files.Add(entity);
            }

            // Fire a single trip to SQL Server
            await _context.SaveChangesAsync(cancellationToken);

            // Collect all newly database-generated IDs
            foreach (var entity in entitiesToSave)
            {
                uploadedFileIds.Add(entity.Id);
            }

            return uploadedFileIds;
        }
    }
}
