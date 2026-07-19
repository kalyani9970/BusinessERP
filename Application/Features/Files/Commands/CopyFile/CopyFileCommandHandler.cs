using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.CopyFile
{
    public class CopyFileCommandHandler: IRequestHandler<CopyFileCommand, int>
    {
        private readonly IApplicationDbContext _context;

        public CopyFileCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<int> Handle(CopyFileCommand request, CancellationToken cancellationToken)
        {
            var sourceFile = await _context.Files
                .FirstOrDefaultAsync(f => f.Id == request.File_Id && f.Company_Id == request.Company_Id && f.Status == "Active", cancellationToken);

            if (sourceFile == null)
            {
                throw new KeyNotFoundException("Source file data not found.");
            }

            // Handle name adjustment to prevent colliding files within the identical target level
            string extension = Path.GetExtension(sourceFile.File_Name);
            string baseName = Path.GetFileNameWithoutExtension(sourceFile.File_Name);
            string copiedName = $"{baseName} - Copy{extension}";

            var copiedFileEntity = new FileEntity
            {
                Company_Id = request.Company_Id,
                Folder_Id = request.Target_Folder_Id ?? sourceFile.Folder_Id, // Default to same folder if null
                File_Name = copiedName,
                Original_Name = sourceFile.Original_Name,
                Extension = sourceFile.Extension,
                Mime_Type = sourceFile.Mime_Type,
                File_Size = sourceFile.File_Size,
                Path = sourceFile.Path, // Links to original storage file reference safely
                Storage_Type = sourceFile.Storage_Type,
                Status = "Active",
                Created_By = request.Created_By,
                Created_Date = DateTime.UtcNow
            };

            _context.Files.Add(copiedFileEntity);
            await _context.SaveChangesAsync(cancellationToken);

            return copiedFileEntity.Id;
        }
    }
}
