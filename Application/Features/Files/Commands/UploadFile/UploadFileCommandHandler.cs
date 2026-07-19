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
    public class UploadFileCommandHandler: IRequestHandler<UploadFileCommand, int>
    {
        private readonly IApplicationDbContext _context;
        private readonly IStorageService _storageService;

        public UploadFileCommandHandler(IApplicationDbContext context, IStorageService storageService)
        {
            _context = context;
            _storageService = storageService;
        }

        public async Task<int> Handle(UploadFileCommand request, CancellationToken cancellationToken)
        {
            // 1. DYNAMIC CONFIG LOOKUP: Fetch the active storage configuration for this company
            var storageConfig = await _context.StorageConfigs
                .FirstOrDefaultAsync(x => x.Company_Id == request.Company_Id && x.Status == "Active", cancellationToken);

            // 2. FALLBACK: Use the database provider if found; otherwise, default to "Local"
            string targetProvider = storageConfig?.Provider ?? "Local";

            // 3. DYNAMIC UPLOAD: Pass the dynamic provider name to your storage service
            string storagePath = await _storageService.UploadFileAsync(request.File_Stream, request.File_Name, targetProvider);

            var fileEntity = new FileEntity
            {
                File_Name = request.File_Name,
                Original_Name = request.File_Name,
                Extension = Path.GetExtension(request.File_Name),
                Mime_Type = request.Content_Type,
                File_Size = request.Size,
                Path = storagePath,
                Storage_Type = targetProvider, // <-- DYNAMIC: Saves "AWS", "Azure", or "Local" based on database config
                Status = "Active",
                Company_Id = request.Company_Id,
                Folder_Id = request.Folder_Id,
                Created_By = request.Created_By,
                Created_Date = DateTime.UtcNow
            };

            _context.Files.Add(fileEntity);
            await _context.SaveChangesAsync(cancellationToken);

            return fileEntity.Id;
        }
    }
}
