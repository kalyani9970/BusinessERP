using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.RestoreFiles
{
    public class RestoreFilesCommandHandler : IRequestHandler<RestoreFilesCommand, List<RestoreFileResult>>
    {
        private readonly IApplicationDbContext _context;
        private readonly IFileAuditService _auditService;

        public RestoreFilesCommandHandler(
            IApplicationDbContext context,
            IFileAuditService auditService)
        {
            _context = context;
            _auditService = auditService;
        }

        public async Task<List<RestoreFileResult>> Handle(
            RestoreFilesCommand request,
            CancellationToken cancellationToken)
        {
            var results = new List<RestoreFileResult>();

            // 1. Bulk-fetch all matching trashed files for this company
            var files = await _context.Files
                .Where(f => request.File_Ids.Contains(f.Id)
                         && f.Company_Id == request.Company_Id
                         && f.Status == "Deleted")
                .ToListAsync(cancellationToken);

            // 2. Bulk-fetch associated trash tracker rows
            var trashRecords = await _context.DeleteFiles
                .Where(d => request.File_Ids.Contains(d.File_Id)
                         && d.Company_Id == request.Company_Id)
                .ToListAsync(cancellationToken);

            var trashByFileId = trashRecords.ToDictionary(d => d.File_Id);
            var foundIds = files.Select(f => f.Id).ToHashSet();

            // 3. Report IDs that are not in trash / not found
            foreach (var requestedId in request.File_Ids.Where(id => !foundIds.Contains(id)))
            {
                results.Add(new RestoreFileResult(
                    requestedId,
                    Success: false,
                    Error: "File not found in trash or does not belong to this company."));
            }

            if (files.Count == 0)
                return results;

            var now = DateTime.UtcNow;

            // 4. Apply state changes and remove tracker rows
            foreach (var file in files)
            {
                file.Status = "Active";
                file.Updated_By = request.Restored_By;
                file.Updated_Date = now;

                if (trashByFileId.TryGetValue(file.Id, out var trashRow))
                    _context.DeleteFiles.Remove(trashRow);

                results.Add(new RestoreFileResult(file.Id, Success: true, Error: null));
            }

            // 5. Persist all state changes in one transaction
            await _context.SaveChangesAsync(cancellationToken);

            // 6. Write audit logs via IFileAuditService AFTER main save
            //    (FileAuditService calls its own SaveChangesAsync internally)
            foreach (var file in files)
            {
                await _auditService.LogActionAsync(
                    companyId: request.Company_Id,
                    fileId: file.Id,
                    actionType: "RESTORE",
                    details: $"File '{file.File_Name}' restored from trash by {request.Restored_By}.",
                    performedBy: request.Restored_By
                );
            }

            return results;
        }
    }
}
