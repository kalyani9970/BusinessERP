using Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Features.Files.Commands.PermanentlyDeleteFiles
{
    public class PermanentlyDeleteFilesCommandHandler : IRequestHandler<PermanentlyDeleteFilesCommand, List<PermanentDeleteResult>>
    {
        private readonly IApplicationDbContext _context;
        private readonly IFileAuditService _auditService;
        private readonly Func<string, IStorageService> _storageFactory;
        private readonly ILogger<PermanentlyDeleteFilesCommandHandler> _logger;

        public PermanentlyDeleteFilesCommandHandler(
            IApplicationDbContext context,
            IFileAuditService auditService,
            Func<string, IStorageService> storageFactory,
            ILogger<PermanentlyDeleteFilesCommandHandler> logger)
        {
            _context = context;
            _auditService = auditService;
            _storageFactory = storageFactory;
            _logger = logger;
        }

        public async Task<List<PermanentDeleteResult>> Handle(
            PermanentlyDeleteFilesCommand request,
            CancellationToken cancellationToken)
        {
            var results = new List<PermanentDeleteResult>();

            // 1. Only files already in trash AND belonging to this company are eligible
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

            // 3. Report IDs that were not found / not in trash
            foreach (var requestedId in request.File_Ids.Where(id => !foundIds.Contains(id)))
            {
                results.Add(new PermanentDeleteResult(
                    requestedId,
                    Success: false,
                    Error: "File not found in trash or does not belong to this company."));
            }

            if (files.Count == 0)
                return results;

            // 4. Delete physical storage assets BEFORE DB rows (mirrors FileCleanupWorker)
            //    A storage error is non-fatal: log it, continue — orphaned physical files
            //    are the lesser evil compared to leaving a DB record that can never be cleaned.
            foreach (var file in files)
            {
                if (!string.IsNullOrWhiteSpace(file.Path))
                {
                    try
                    {
                        var storage = _storageFactory(file.Storage_Type?.ToUpper() ?? "LOCAL");
                        await storage.DeleteFileAsync(file.Path);
                    }
                    catch (Exception ex)
                    {
                        // Log but do not rethrow — DB cleanup must still proceed
                        _logger.LogWarning(ex,
                            "Could not delete physical asset for FileId={FileId} at Path={Path}. " +
                            "The DB record will still be removed.",
                            file.Id, file.Path);
                    }
                }
            }

            // 5. Stage DB removals — tracker rows first, then file rows
            foreach (var file in files)
            {
                if (trashByFileId.TryGetValue(file.Id, out var trashRow))
                    _context.DeleteFiles.Remove(trashRow);

                _context.Files.Remove(file);

                results.Add(new PermanentDeleteResult(file.Id, Success: true, Error: null));
            }

            // 6. Commit in a single transaction
            await _context.SaveChangesAsync(cancellationToken);

            // 7. Audit via IFileAuditService AFTER main save
            //    We use the in-memory file data captured before removal for the log message
            foreach (var file in files)
            {
                await _auditService.LogActionAsync(
                    companyId: request.Company_Id,
                    fileId: null,   // File row is gone — null avoids a broken FK in FileLogs
                    actionType: "PERMANENT_DELETE",
                    details: $"File '{file.File_Name}' (ID: {file.Id}, Path: {file.Path}) permanently deleted by {request.Performed_By}.",
                    performedBy: request.Performed_By
                );
            }

            return results;
        }
    }
}
