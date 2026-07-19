using Application.Interfaces;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.DeleteFile
{
    public class DeleteFileCommandHandler: IRequestHandler<DeleteFileCommand, bool>
    {
        private readonly IApplicationDbContext _context;

        public DeleteFileCommandHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<bool> Handle(DeleteFileCommand request, CancellationToken cancellationToken)
        {
            try
            {
                // 1. Locate the active file
                var fileRecord = await _context.Files
    .FirstOrDefaultAsync(f => f.Id == request.File_Id,
                           cancellationToken);

                if (fileRecord == null) return false;

                // 2. Soft-delete the file entry
                fileRecord.Status = "Deleted";
                fileRecord.Updated_By = request.Performed_By;
                fileRecord.Updated_Date = DateTime.UtcNow;

                // 3. Register inside the recycle bin tracking collection (DeleteFile entity)
                var trashTracker = new DeleteFiles
                {
                    File_Id = request.File_Id,
                    Company_Id = request.Company_Id, // Inherited from BaseEntity
                    Created_By = request.Performed_By, // Inherited from BaseEntity
                    Created_Date = DateTime.UtcNow   // Inherited from BaseEntity
                };
                // Make sure your IApplicationDbContext interface has a DbSet<DeleteFile> named DeleteFiles or DeleteFile
                await _context.DeleteFiles.AddAsync(trashTracker, cancellationToken);

                // 4. Log to Audit DB tracking metrics (FileLog entity matches your exact schema)
                var auditTrailRow = new FileLog
                {
                    Company_Id = request.Company_Id,
                    File_Id = request.File_Id,
                    Action_Type = "DELETE",
                    Details = $"File '{fileRecord.File_Name}' soft-deleted successfully.",
                    Performed_By = request.Performed_By,
                    Performed_Date = DateTime.UtcNow
                };
                await _context.FileLogs.AddAsync(auditTrailRow, cancellationToken);

                // Commit everything to the database
                int alteredRows = await _context.SaveChangesAsync(cancellationToken);
                return alteredRows > 0;
            }
            catch (Exception ex)
            {
                throw;
            }
        }
    }
}
